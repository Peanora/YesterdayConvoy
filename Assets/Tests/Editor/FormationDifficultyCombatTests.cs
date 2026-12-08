using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationDifficultyCombatTests
    {
        const BindingFlags InstanceMethod = BindingFlags.Instance | BindingFlags.NonPublic;
        const float Step = .025f;

        static readonly MethodInfo Finish = typeof(FormationDifficultyProgress).GetMethod("Finish", InstanceMethod);
        static readonly MethodInfo FutureHealth = typeof(FormationBattleModel).GetMethod("GuardFutureHealth", InstanceMethod);
        static readonly PropertyInfo BossPhase = typeof(FormationDefender).GetProperty("BossHealthPhase", InstanceMethod);
        static readonly PropertyInfo BossPhases = typeof(FormationDefender).GetProperty("BossHealthPhaseCount", InstanceMethod);
        static readonly MethodInfo Damage = typeof(FormationBattleModel).GetMethod("CombatDamage", InstanceMethod, null,
            new[] { typeof(FormationActor), typeof(FormationActor), typeof(float), typeof(int), typeof(bool), typeof(bool), typeof(bool) }, null);
        static readonly MethodInfo Heal = typeof(FormationBattleModel).GetMethod("CombatHeal", InstanceMethod);

        [Test]
        public void FormalDifficultyScalesEachGuardAndEachEncounterBossStageOnTopOfTheEncounterTier()
        {
            const int seed = 71;
            const int encounterTier = 3;
            var baseline = Prepare("3-5", 1, seed, out var baselineRun, encounterTier);
            var challenge = Prepare("3-5", 20, seed, out var challengeRun, encounterTier);

            Assert.That(challengeRun.CurrentEncounterTier, Is.EqualTo(baselineRun.CurrentEncounterTier));
            Assert.That(challenge.LimitSeconds, Is.EqualTo(baseline.LimitSeconds));
            Assert.That(challenge.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.SkillCell)),
                Is.EqualTo(baseline.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.SkillCell))));
            Assert.That(challenge.Defenders.Any(guard => !guard.IsMakotoBoss && !guard.IsSupernovaBoss), Is.True);
            for (int slot = 0; slot < baseline.Defenders.Count; slot++)
            {
                var original = baseline.Defenders[slot];
                var scaled = challenge.Defenders[slot];
                Assert.That(scaled.MaxHealth, Is.EqualTo(original.MaxHealth * 1.75f).Within(1), original.ArtId);
                Assert.That(scaled.Attack, Is.EqualTo(original.Attack * 1.30f).Within(1), original.ArtId);
                float originalFuture = (float)FutureHealth.Invoke(baseline, new object[] { original });
                float scaledFuture = (float)FutureHealth.Invoke(challenge, new object[] { scaled });
                Assert.That(scaledFuture, Is.EqualTo(originalFuture * 1.75f).Within(2), original.ArtId);
            }

            foreach (var model in new[] { baseline, challenge })
                Assert.That(model.StartBattle(), Is.True);
            var originalMakoto = baseline.Defenders.Single(guard => guard.IsMakotoBoss);
            var scaledMakoto = challenge.Defenders.Single(guard => guard.IsMakotoBoss);
            for (int stage = 2; stage <= 3; stage++)
            {
                BreakBossStage(baseline, originalMakoto, () => originalMakoto.MakotoBossPhase, stage);
                BreakBossStage(challenge, scaledMakoto, () => scaledMakoto.MakotoBossPhase, stage);
                Assert.That(scaledMakoto.MaxHealth, Is.EqualTo(originalMakoto.MaxHealth * 1.75f).Within(1), $"stage {stage}");
                Assert.That(scaledMakoto.Health, Is.EqualTo(scaledMakoto.MaxHealth), $"stage {stage} refill");
            }
        }

        [TestCase("1-9", 13339)]
        [TestCase("2-7", 76372)]
        [TestCase("3-7", 398952)]
        public void FormalSoloBossPreservesAllScaledBarsUntilTheActualFinalDefeat(string node, int baseHealth)
        {
            const int seed = 71;
            var normal = Prepare(node, 1, seed, out _, useSavedTerrain: true);
            var ranked = Prepare(node, 20, seed, out _, useSavedTerrain: true);
            var original = normal.Defenders.Single();
            var scaled = ranked.Defenders.Single();
            Assert.That((scaled.ArtId, scaled.Position), Is.EqualTo((original.ArtId, original.Position)));
            Assert.That(normal.BossAlive && ranked.BossAlive, Is.True);
            Assert.That(scaled.Attack, Is.EqualTo(original.Attack * 1.30f).Within(1));
            Assert.That(ranked.StartBattle() && normal.StartBattle(), Is.True);

            int Phase(FormationDefender guard) => (int)BossPhase.GetValue(guard);
            int phases = (int)BossPhases.GetValue(original);
            Assert.That(phases, Is.InRange(2, 3));
            Assert.That(BossPhases.GetValue(scaled), Is.EqualTo(phases));
            float healthTotal = original.MaxHealth;
            float scaledTotal = scaled.MaxHealth;
            Assert.That(scaled.MaxHealth, Is.EqualTo(original.MaxHealth * 1.75f).Within(2));
            for (int phase = 2; phase <= phases; phase++)
            {
                BreakBossStage(normal, original, () => Phase(original), phase);
                BreakBossStage(ranked, scaled, () => Phase(scaled), phase);
                Assert.That(ranked.Phase, Is.EqualTo(FormationPhase.Fighting));
                Assert.That(ranked.BossAlive && ranked.RemainingDefenders == 1, Is.True);
                Assert.That(scaled.Health, Is.EqualTo(scaled.MaxHealth));
                Assert.That(scaled.MaxHealth, Is.EqualTo(original.MaxHealth * 1.75f).Within(2));
                healthTotal += original.MaxHealth;
                scaledTotal += scaled.MaxHealth;
            }
            Assert.That(healthTotal, Is.EqualTo(baseHealth).Within(.1f));
            Assert.That(scaledTotal, Is.EqualTo(baseHealth * 1.75f).Within(1));

            Hit(ranked, ranked.Units.Single(), scaled);
            Advance(ranked, Step);
            Assert.That(ranked.BossAlive, Is.False);
            Assert.That(ranked.RemainingDefenders, Is.Zero);
            Assert.That(ranked.Phase, Is.EqualTo(FormationPhase.Exiting));
            ranked.Units.Single().Position = new Vector2(FormationBattleModel.Width - 1, 4);
            Advance(ranked, Step);
            Assert.That(ranked.Phase, Is.EqualTo(FormationPhase.Won));
        }

        [Test]
        public void RewardBattleBypassesCoverAndScalingButTheNextRealBattleUsesTheSameTag()
        {
            int seed = FindSeed(FormationDifficultyTagId.TemporaryCover);
            var rewards = Prepare("1-1", 3, seed, out var rewardRun);
            var baseline = Prepare("1-1", 1, seed, out _);
            Assert.That(rewardRun.DifficultyTags.Single().Id, Is.EqualTo(FormationDifficultyTagId.TemporaryCover));
            Assert.That(rewards.Defenders.Select(guard => guard.Attack), Is.EqualTo(baseline.Defenders.Select(guard => guard.Attack)));
            Assert.That(rewards.StartBattle(), Is.True);
            Assert.That(rewards.Defenders.Select(guard => guard.MaxHealth), Is.EqualTo(baseline.Defenders.Select(guard => guard.MaxHealth)));
            Assert.That(rewards.Defenders.All(guard => guard.MaxHealth > 1 && guard.Health == guard.MaxHealth && guard.Shield == 0), Is.True);

            var combat = Prepare("1-3", 3, seed, out var combatRun);
            Assert.That(combatRun.DifficultyTags.Select(tag => tag.Id), Is.EqualTo(rewardRun.DifficultyTags.Select(tag => tag.Id)));
            Assert.That(combat.StartBattle(), Is.True);
            foreach (var guard in combat.Defenders)
                Assert.That(guard.Shield, Is.EqualTo(guard.MaxHealth * .02f).Within(.01f));
        }

        [Test]
        public void OpeningSuppressionReducesActualStartingChargeOnCombatButNotReward()
        {
            int seed = FindSeed(FormationDifficultyTagId.SuppressedOpening);
            var baseline = Prepare("1-3", 1, seed, out _);
            var challenge = Prepare("1-3", 3, seed, out _);
            var rewards = Prepare("1-1", 3, seed, out _);

            foreach (var model in new[] { baseline, challenge, rewards })
                Assert.That(model.StartBattle(), Is.True);

            float authoredCharge = FormationCampaignRules.Find("M29").InitialSP;
            Assert.That(baseline.Units.Single().SkillCharge, Is.GreaterThanOrEqualTo(authoredCharge));
            Assert.That(challenge.Units.Single().SkillCharge, Is.EqualTo(baseline.Units.Single().SkillCharge - 1));
            Assert.That(rewards.Units.Single().SkillCharge, Is.EqualTo(authoredCharge));
        }

        [Test]
        public void SlowerReturnDelaysAnActualDeathWithoutPreventingRegularRespawn()
        {
            int seed = FindSeed(FormationDifficultyTagId.SlowerReturn);
            var model = Prepare("1-3", 3, seed, out _);
            Assert.That(model.StartBattle(), Is.True);
            var victim = model.Units.Single();
            var guard = model.Defenders[0];
            for (int slot = 0; slot < model.Defenders.Count; slot++)
                model.Defenders[slot].Range = 0;

            Hit(model, guard, victim);
            Assert.That(victim.Alive, Is.False);
            Assert.That(victim.RespawnRemaining, Is.EqualTo(8.4f).Within(.001f));
            Advance(model, 8.1f);
            Assert.That(victim.Alive, Is.False);
            Advance(model, .4f);
            Assert.That(victim.Alive, Is.True);
            Assert.That(victim.Health, Is.EqualTo(victim.MaxHealth));
        }

        [Test]
        public void MedicalSuppressionReducesLiveHealingWithoutChangingSquadHealth()
        {
            int seed = FindSeed(FormationDifficultyTagId.MedicalSuppression);
            var model = Prepare("1-3", 3, seed, out var run);
            Assert.That(model.StartBattle(), Is.True);
            var fighter = model.Units.Single();
            fighter.Health = 1;
            Heal.Invoke(model, new object[] { fighter, fighter, 100f, false, false, true });

            Assert.That(fighter.Health, Is.EqualTo(96).Within(.001f));
            Assert.That(model.Hits.Single(hit => hit.Heal).Amount, Is.EqualTo(95).Within(.001f));
            Assert.That(run.SquadHP, Is.EqualTo(100));
        }

        [Test]
        public void CombinedGuardDamageTagsUseTheEighteenPercentCap()
        {
            int seed = Enumerable.Range(1, 1024).First(candidate =>
            {
                var tags = FormationDifficulty.Roll(20, candidate);
                return tags.Any(tag => tag.Id == FormationDifficultyTagId.IsolatedPressure) &&
                    tags.Any(tag => tag.Id == FormationDifficultyTagId.HalfHealthCounterattack);
            });
            var model = Prepare("1-3", 20, seed, out _);
            Assert.That(model.StartBattle(), Is.True);
            var fighter = model.Units.Single();
            var guard = model.Defenders[0];
            guard.Health = guard.MaxHealth * .4f;

            float amount = (float)Damage.Invoke(model, new object[] { guard, fighter, 100f, 2, false, false, false });

            Assert.That(amount, Is.EqualTo(118).Within(.001f));
        }

        static int FindSeed(FormationDifficultyTagId tag) =>
            Enumerable.Range(1, 1024).First(seed => FormationDifficulty.Roll(3, seed).Single().Id == tag);

        static FormationBattleModel Prepare(string node, int difficulty, int seed, out FormationCampaignRun run, int encounterTier = 1,
            bool useSavedTerrain = false)
        {
            var profile = new FormationDifficultyProgress();
            for (int level = 1; level < difficulty; level++)
                Finish.Invoke(profile, new object[] { level, true, 100, Array.Empty<FormationDifficultyTag>() });

            var shop = new ShopTrialModel(FormationCampaignRules.AllUnits.Select(unit => new ShopTrialModel.Role
            {
                Id = unit.CardId,
                Name = unit.Name,
                Cost = unit.Cost
            }), seed);
            shop.EnableFormationEconomy();
            shop.Preset(Array.Empty<ShopTrialModel.Piece>(), Array.Empty<string>(), 10, 0, 80);
            run = new FormationCampaignRun(shop, seed, profile, difficulty);
            while (run.HasBlockingChoice)
                Assert.That(run.Choose(0).Success, Is.True);
            FormationCampaignCombatTests.ReachNode(run, node, collectDrops: false);
            run.CurrentEncounterTier = encounterTier;

            const string fighterId = "M29";
            var spec = FormationCampaignRules.Find(fighterId);
            shop.Preset(new[] { new ShopTrialModel.Piece { Id = spec.CardId, Star = 1 } }, Array.Empty<string>(), 10, 0, 80);
            var terrain = useSavedTerrain ? FormationCampaignCombatTests.SavedTerrain(run.CurrentBoard) : null;
            var model = new FormationBattleModel(seed, terrain);
            Assert.That(model.ApplyRoster(new[] { new FormationRosterEntry
            {
                Instance = shop.Bench.Single().Instance, ArtId = spec.CardId, Spawn = Vector2.zero
            } }, 10), Is.True);
            model.BindCampaign(run);
            return model;
        }

        static void Hit(FormationBattleModel model, FormationActor source, FormationActor target) =>
            Damage.Invoke(model, new object[] { source, target, (target.MaxHealth + target.Shield) * 3, 2, false, false, false });

        static void BreakBossStage(FormationBattleModel model, FormationDefender guard, Func<int> phase, int next)
        {
            Assert.That(phase(), Is.EqualTo(next - 1));
            Hit(model, model.Units.Single(), guard);
            for (int tick = 0; phase() < next && tick < 320; tick++)
                model.Advance(Step);
            Assert.That(phase(), Is.EqualTo(next));
        }

        static void Advance(FormationBattleModel model, float seconds)
        {
            for (int tick = 0; tick < Mathf.CeilToInt(seconds / Step); tick++)
                model.Advance(Step);
        }
    }
}
