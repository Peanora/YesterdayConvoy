using System;
using System.Linq;
using BossDefinition = YesterdayConvoy.FormationCampaignRules.BossDefinition;
using NodeDefinition = YesterdayConvoy.FormationCampaignRules.NodeDefinition;

namespace YesterdayConvoy
{
    internal static class FormationPlaneBossPlan
    {
        const int BossSeedSalt = 0x536f6c6f;
        const decimal OrdinaryHealthShare = .90m;
        const int MeleeRole = 1;

        readonly struct AuthoredBoss
        {
            internal readonly BossDefinition Profile;
            internal readonly float FirstPhaseFraction;
            internal readonly decimal AttackShare;

            internal AuthoredBoss(BossDefinition profile, float firstPhaseFraction, decimal attackShare)
            {
                Profile = profile;
                FirstPhaseFraction = firstPhaseFraction;
                AttackShare = attackShare;
            }
        }

        static readonly AuthoredBoss[] Pool =
        {
            new AuthoredBoss(FormationCampaignRules.Bosses.Single(boss => boss.ArtId == "D27"), .5f, .56m),
            new AuthoredBoss(FormationCampaignRules.SupernovaBoss, .5f, .46m),
            new AuthoredBoss(FormationCampaignRules.MakotoBoss, MakotoFirstPhaseFraction, .52m),
        };

        static float MakotoFirstPhaseFraction => FormationCampaignRules.MakotoBoss.Health /
            (FormationCampaignRules.MakotoBoss.Health + FormationBattleModel.MakotoSecondHealth + FormationBattleModel.MakotoThirdHealth);

        internal static (BossDefinition Boss, int TotalHealth) Resolve(int runSeed, NodeDefinition node)
        {
            var (drawIndex, ordinaryId) = node?.Id switch
            {
                "1-9" => (0, "1-7"),
                "2-7" => (1, "2-5"),
                "3-7" => (2, "3-4"),
                _ => (-1, null),
            };
            if (drawIndex < 0) return (null, 0);

            var chosen = Draw(runSeed, drawIndex);
            var profile = chosen.Profile;
            var ordinary = FormationCampaignRules.Nodes.Single(entry => entry.Id == ordinaryId);
            // Anchor the whole boss fight to the late ordinary fight at encounter tier one.
            // The result already includes its balance profile. Player difficulty is applied by combat.
            decimal share = FormationBalanceV09.Active == FormationBalanceV09.Variant.Baseline ? OrdinaryHealthShare :
                drawIndex switch { 0 => 1.08m, 1 => 1.20m, _ => 1.05m };
            int totalHealth = (int)FormationCampaignRules.RoundedGuardStat(
                FormationRandomDefenseRules.HealthBudget(ordinaryId), FormationBalanceV09.BossReferenceHealth(ordinaryId), share);
            float ordinaryAttack = FormationCampaignRules.RoundedGuardStat(
                FormationCampaignRules.Defenders[MeleeRole].Attack, ordinary.AttackScale, 1m);
            // Each attack share accounts for the corresponding boss's damage multipliers and target count.
            float attack = FormationCampaignRules.RoundedGuardStat(
                ordinaryAttack, FormationBalanceV09.GuardAttack(ordinaryId), chosen.AttackShare);
            return (new BossDefinition
            {
                NodeId = node.Id,
                ArtId = profile.ArtId,
                Name = profile.Name,
                Effect = profile.Effect,
                Health = totalHealth * chosen.FirstPhaseFraction,
                Attack = attack,
                Armor = profile.Armor,
                MagicResistance = profile.MagicResistance,
                Interval = profile.Interval,
                Range = profile.Range,
                InitialSP = profile.InitialSP,
                RequiredSP = profile.RequiredSP,
                ActionSeconds = profile.ActionSeconds,
            }, totalHealth);
        }

        static AuthoredBoss Draw(int runSeed, int drawIndex)
        {
            var random = new Random(runSeed ^ BossSeedSalt);
            var bag = (AuthoredBoss[])Pool.Clone();
            int bagCount = drawIndex / bag.Length + 1;
            for (int drawBag = 0; drawBag < bagCount; drawBag++)
            {
                for (int i = bag.Length - 1; i > 0; i--)
                {
                    int j = random.Next(i + 1);
                    (bag[i], bag[j]) = (bag[j], bag[i]);
                }
            }
            return bag[drawIndex % bag.Length];
        }
    }
}
