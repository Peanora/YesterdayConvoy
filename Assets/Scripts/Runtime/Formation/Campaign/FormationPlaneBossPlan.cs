using System;
using System.Linq;
using BossDefinition = YesterdayConvoy.FormationCampaignRules.BossDefinition;
using NodeDefinition = YesterdayConvoy.FormationCampaignRules.NodeDefinition;

namespace YesterdayConvoy
{
    internal static class FormationPlaneBossPlan
    {
        const int BossSeedSalt = 0x536f6c6f;

        readonly struct AuthoredBoss
        {
            internal readonly BossDefinition Profile;
            internal readonly float FirstPhaseFraction;

            internal AuthoredBoss(BossDefinition profile, float firstPhaseFraction)
            {
                Profile = profile;
                FirstPhaseFraction = firstPhaseFraction;
            }
        }

        static readonly AuthoredBoss[] Pool =
        {
            new AuthoredBoss(FormationCampaignRules.Bosses.Single(boss => boss.ArtId == "D27"), .5f),
            new AuthoredBoss(FormationCampaignRules.SupernovaBoss, .5f),
            new AuthoredBoss(FormationCampaignRules.MakotoBoss, MakotoFirstPhaseFraction),
        };

        static float MakotoFirstPhaseFraction => FormationCampaignRules.MakotoBoss.Health /
            (FormationCampaignRules.MakotoBoss.Health + FormationBattleModel.MakotoSecondHealth + FormationBattleModel.MakotoThirdHealth);

        internal static (BossDefinition Boss, int TotalHealth) Resolve(int runSeed, NodeDefinition node)
        {
            var (drawIndex, totalHealth, attackScale) = node?.Id switch
            {
                "1-9" => (0, 32976, .55f),
                "2-7" => (1, 245300, .85f),
                "3-7" => (2, 1000000, 1f),
                _ => (-1, 0, 0f),
            };
            if (drawIndex < 0) return (null, 0);

            var chosen = Draw(runSeed, drawIndex);
            var profile = chosen.Profile;
            // The opening plane has smaller teams that can lose the entire blue-gate margin to repeated salvos.
            if (drawIndex == 0 && profile.ArtId == FormationCampaignRules.SupernovaBoss.ArtId) attackScale = .48f;
            return (new BossDefinition
            {
                NodeId = node.Id,
                ArtId = profile.ArtId,
                Name = profile.Name,
                Effect = profile.Effect,
                Health = FormationCampaignRules.RoundedGuardStat(totalHealth, chosen.FirstPhaseFraction, 1m),
                Attack = FormationCampaignRules.RoundedGuardStat(profile.Attack, attackScale, 1m),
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
