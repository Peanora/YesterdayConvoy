using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using YesterdayConvoy.Editor;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationSynergyTrialTests
    {
        const int Seed = 20261117;
        const int ExpectedRiftbeastTrialSeconds = 30;
        const BindingFlags SessionCommand = BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic;
        FormationBattleTerrainLayout terrain;

        static IEnumerable<string> TrialIds => FormationCampaignRules.AllFactions.Concat(FormationCampaignRules.AllStyles)
            .Select(rule => rule.Id);

        [OneTimeSetUp]
        public void ReadBoard()
        {
            var scene = EditorSceneManager.OpenPreviewScene(FormationBattleTools.ScenePath);
            try
            {
                var controller = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<FormationBattleController>(true)).Single();
                terrain = controller.terrain.BuildLayout();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void CatalogCoversEveryCurrentTraitOnce()
        {
            Assert.That(FormationSynergyTrial.All.Select(trial => trial.Trait.Id), Is.EquivalentTo(TrialIds));
        }

        [Test]
        public void RiftbeastComparisonKeepsTheSameBeastPlacementAndTarget()
        {
            var (linkedSession, linked) = Start("riftbeast-link");
            var (controlSession, control) = Start("riftbeast-control");
            var linkedRun = linkedSession.Run;
            var controlRun = controlSession.Run;
            var linkedBeast = linked.Units.Single(unit => unit.ArtId == "B22");
            var controlBeast = control.Units.Single(unit => unit.ArtId == "B22");

            Assert.That(linkedRun.CurrentNode, Is.SameAs(controlRun.CurrentNode));
            Assert.That(linked.LimitSeconds, Is.EqualTo(ExpectedRiftbeastTrialSeconds).And.EqualTo(control.LimitSeconds));
            Assert.That(linkedRun.HasBlockingChoice || controlRun.HasBlockingChoice, Is.False);
            Assert.That(linked.Units.Select(unit => unit.ArtId), Is.EquivalentTo(new[] { "B22", "B13", "M20", "B23", "M17", "B10" }));
            Assert.That(linked.Units.Where(unit => unit != linkedBeast).All(unit => unit.Enabled && unit.Star == 1), Is.True);
            Assert.That(control.Units.Single(), Is.SameAs(controlBeast));
            Assert.That((linkedBeast.Star, linkedBeast.Spawn), Is.EqualTo((4, controlBeast.Spawn)));
            Assert.That(linkedBeast.Star, Is.EqualTo(controlBeast.Star));
            var linkedGuard = linked.Defenders.Single();
            var controlGuard = control.Defenders.Single();
            Assert.That(terrain.CanPlaceDefender(linkedGuard.Position), Is.True);
            Assert.That((linkedGuard.ArtId, linkedGuard.MaxHealth, linkedGuard.Armor), Is.EqualTo(("D02", 250000f, 60f)));
            Assert.That((linkedGuard.ArtId, linkedGuard.Position, linkedGuard.MaxHealth, linkedGuard.Attack,
                linkedGuard.Armor, linkedGuard.MagicResistance, linkedGuard.Interval, linkedGuard.Range),
                Is.EqualTo((controlGuard.ArtId, controlGuard.Position, controlGuard.MaxHealth, controlGuard.Attack,
                    controlGuard.Armor, controlGuard.MagicResistance, controlGuard.Interval, controlGuard.Range)));

            Assert.That(linkedRun.MainCarryInstance, Is.EqualTo(linkedBeast.Instance));
            Assert.That(controlRun.MainCarryInstance, Is.EqualTo(controlBeast.Instance));
            Assert.That(linkedRun.ResonanceLeaderInstance, Is.EqualTo(linkedBeast.Instance));
            Assert.That(linkedRun.ResonancePartnerInstance,
                Is.EqualTo(linked.Units.Single(unit => unit.ArtId == "B13").Instance));
            Assert.That(linkedRun.AllEquipment.Single(item => item.Key == "徽章:同频").Owner, Is.EqualTo(linkedBeast.Instance));
            Assert.That(linkedRun.AllEquipment.Count(item => item.Key == "徽章:连击" && item.Owner > 0), Is.EqualTo(2));
            Assert.That(controlRun.AllEquipment, Is.Empty);
            Assert.That(RiftbeastGrowthLayers(linkedRun), Is.EqualTo(12));
            Assert.That(RiftbeastGrowthLayers(controlRun), Is.Zero);
            Assert.That(linkedBeast.Attack, Is.EqualTo(controlBeast.Attack * 1.96f).Within(.01f));
            Assert.That(linked.ActiveSynergies["连击"], Is.EqualTo(6));
            Assert.That(control.ActiveSynergies["连击"], Is.Zero);
            Assert.That(linked.ActiveSynergies["同频"], Is.EqualTo(2));
            Assert.That(control.ActiveSynergies["同频"], Is.Zero);
        }

        [Test]
        public void RiftbeastTrialMeasuresPersonalDamageAcrossTheSameThirtySeconds()
        {
            var (_, linked) = Start("riftbeast-link");
            var (_, control) = Start("riftbeast-control");
            Assert.That(linked.StartBattle(), Is.True);
            Assert.That(control.StartBattle(), Is.True);

            const float sampleInterval = .5f;
            float quickestLinkedAction = 1;
            float quickestControlAction = 1;
            for (var at = sampleInterval; at < ExpectedRiftbeastTrialSeconds; at += sampleInterval)
            {
                linked.Advance(sampleInterval);
                control.Advance(sampleInterval);
                quickestLinkedAction = Mathf.Min(quickestLinkedAction,
                    RiftbeastTrialValue<float>(RiftbeastTrialReadout(linked), "LastActionMultiplier"));
                quickestControlAction = Mathf.Min(quickestControlAction,
                    RiftbeastTrialValue<float>(RiftbeastTrialReadout(control), "LastActionMultiplier"));
            }
            Assert.That(linked.Phase, Is.EqualTo(FormationPhase.Fighting));
            Assert.That(control.Phase, Is.EqualTo(FormationPhase.Fighting));
            linked.Advance(sampleInterval);
            control.Advance(sampleInterval);

            var linkedReadout = RiftbeastTrialReadout(linked);
            var controlReadout = RiftbeastTrialReadout(control);
            int linkedCombos = RiftbeastTrialValue<int>(linkedReadout, "ComboTriggers");
            int linkedCasts = RiftbeastTrialValue<int>(linkedReadout, "SkillCasts");
            int linkedResonances = RiftbeastTrialValue<int>(linkedReadout, "ResonanceTriggers");
            int controlCasts = RiftbeastTrialValue<int>(controlReadout, "SkillCasts");
            var linkedBeast = linked.Units.Single(unit => unit.ArtId == "B22");
            var controlBeast = control.Units.Single();
            float linkedDamage = RiftbeastTrialValue<float>(linkedReadout, "PersonalDamage");
            float controlDamage = RiftbeastTrialValue<float>(controlReadout, "PersonalDamage");
            Assert.That(linked.Clock, Is.EqualTo(ExpectedRiftbeastTrialSeconds).Within(.001));
            Assert.That(control.Clock, Is.EqualTo(linked.Clock).Within(.001));
            Assert.That(linked.Phase, Is.EqualTo(FormationPhase.Lost));
            Assert.That(control.Phase, Is.EqualTo(FormationPhase.Lost));
            Assert.That(linkedCombos, Is.GreaterThan(0));
            Assert.That(RiftbeastTrialValue<int>(controlReadout, "ComboTriggers"), Is.Zero);
            Assert.That(RiftbeastTrialValue<int>(linkedReadout, "SkillBeats"),
                Is.GreaterThan(0).And.LessThanOrEqualTo(4 * linkedCasts));
            Assert.That(RiftbeastTrialValue<float>(linkedReadout, "ComboBeats"),
                Is.EqualTo(.5f * linkedCombos).Within(.001f));
            Assert.That(RiftbeastTrialValue<int>(controlReadout, "SkillBeats"), Is.Zero);
            Assert.That(RiftbeastTrialValue<float>(controlReadout, "ComboBeats"), Is.Zero);
            Assert.That(RiftbeastTrialValue<int>(controlReadout, "ResonanceTriggers"), Is.Zero);
            Assert.That(RiftbeastTrialValue<int>(linkedReadout, "HeavyStrikes"), Is.GreaterThan(0));
            Assert.That(RiftbeastTrialValue<int>(controlReadout, "HeavyStrikes"), Is.Zero);
            Assert.That(linkedResonances, Is.GreaterThan(0));
            Assert.That(linkedResonances, Is.EqualTo(linked.BattleEvents.Count(message =>
                message.EndsWith($":同频:{linked.Campaign.MainCarryInstance}", StringComparison.Ordinal))));
            Assert.That(quickestLinkedAction, Is.EqualTo(.85f).Within(.001f));
            Assert.That(quickestControlAction, Is.EqualTo(1f).Within(.001f));
            Assert.That(controlCasts, Is.EqualTo(control.SkillCasts.Count(cast => cast.UnitId == "B22")));
            Assert.That(linkedCasts, Is.EqualTo(linked.SkillCasts.Count(cast => cast.UnitId == "B22")));
            foreach (var (model, minimumGap) in new[] { (linked, 2.75), (control, 3.5) })
            {
                var times = model.SkillCasts.Where(cast => cast.UnitId == "B22").Select(cast => cast.At).ToArray();
                Assert.That(times.Length, Is.GreaterThan(1));
                var gaps = times.Skip(1).Zip(times, (later, earlier) => later - earlier);
                double shortestGap = gaps.Min();
                Assert.That(shortestGap, Is.GreaterThanOrEqualTo(minimumGap - .0001));
                if (model == linked) Assert.That(shortestGap, Is.LessThan(3.5));
            }
            Assert.That(RiftbeastGrowthGrade(linked), Is.EqualTo(3));
            Assert.That(RiftbeastGrowthGrade(control), Is.Zero);
            Assert.That(controlDamage, Is.EqualTo(controlBeast.DamageDone).Within(.01f).And.GreaterThan(0));
            Assert.That(linkedDamage, Is.GreaterThan(controlDamage * 2).And.LessThanOrEqualTo(linkedBeast.DamageDone));
            Assert.That(linkedDamage, Is.GreaterThan(linked.Units.Where(unit => unit != linkedBeast).Max(unit => unit.DamageDone)));
            Assert.That(controlDamage, Is.EqualTo(250000f - control.Defenders.Single().Health).Within(.1f));
            Assert.That(linked.Units.Sum(unit => unit.DamageDone),
                Is.EqualTo(250000f - linked.Defenders.Single().Health).Within(2f));
            TestContext.WriteLine($"At {linked.Clock:0.0}s: linked personal damage={linkedDamage:0.0}, " +
                $"control={controlDamage:0.0}, ratio={linkedDamage / controlDamage:0.00}; " +
                $"linked casts={linkedCasts}, control casts={controlCasts}");
        }

        static object RiftbeastTrialReadout(FormationBattleModel model) =>
            typeof(FormationBattleModel).GetMethod("RiftbeastTrialReadout", SessionCommand).Invoke(model, null);

        static T RiftbeastTrialValue<T>(object readout, string property) =>
            (T)readout.GetType().GetProperty(property).GetValue(readout);

        static int RiftbeastGrowthLayers(FormationCampaignRun run) => GrowthValue(run, "RiftbeastGrowthLayers");

        static int GrowthValue(FormationCampaignRun run, string property) =>
            (int)typeof(FormationCampaignRun).GetProperty(property, SessionCommand).GetValue(run);

        static int RiftbeastGrowthGrade(FormationBattleModel model) =>
            (int)typeof(FormationBattleModel).GetMethod("RiftbeastGrowthGrade", SessionCommand).Invoke(model, null);

        [Test]
        public void RiftbeastSettlementAwardsOnceAndHonorsEachTrainingCap()
        {
            var shop = new ShopTrialModel(FormationCampaignRules.AllUnits.Select(unit => new ShopTrialModel.Role
            {
                Id = unit.CardId, Name = unit.Name, Cost = unit.Cost
            }), Seed);
            shop.EnableFormationEconomy();
            shop.Preset(Array.Empty<ShopTrialModel.Piece>(), Array.Empty<string>(), 6, 0, 8);
            var run = new FormationCampaignRun(shop, Seed);
            var settle = typeof(FormationCampaignRun).GetMethod("SettleBattle", SessionCommand);
            var training = new[]
            {
                ("1-1", 3, 0), ("1-2", 3, 0), ("1-3", 1, 1), ("1-4", 1, 2), ("1-5", 3, 2),
                ("1-6", 1, 3), ("1-7", 1, 4), ("1-8", 3, 4), ("1-9", 1, 4),
                ("2-1", 2, 6), ("2-2", 2, 8), ("2-3", 3, 8), ("2-4", 2, 10),
                ("2-5", 2, 10), ("2-6", 3, 10), ("2-7", 3, 12), ("3-1", 3, 12)
            };

            foreach (var (nodeId, grade, expectedTotal) in training)
            {
                FormationCampaignRunTests.CollectDrops(run);
                var node = run.CurrentNode;
                Assert.That(node.Id, Is.EqualTo(nodeId));
                int before = RiftbeastGrowthLayers(run);
                bool won = nodeId != "1-3";
                var args = new object[] { won, won ? 1f : .25f, node.DefenderCount, won ? 0 : node.DefenderCount, false, grade };
                var receipt = settle.Invoke(run, args);
                Assert.That(receipt == null, Is.EqualTo(node.Kind == "补给"));
                Assert.That(RiftbeastGrowthLayers(run), Is.EqualTo(expectedTotal), nodeId);
                Assert.That(GrowthValue(run, "LastRiftbeastGrowthAward"), Is.EqualTo(expectedTotal - before), nodeId);
                Assert.That(settle.Invoke(run, args), Is.Null);
                Assert.That(RiftbeastGrowthLayers(run), Is.EqualTo(expectedTotal), "Duplicate settlement: " + nodeId);
                FormationCampaignRunTests.CollectDrops(run);
                Assert.That(run.AdvanceNode(), Is.True);
                Assert.That(RiftbeastGrowthLayers(run), Is.EqualTo(expectedTotal), "Node advance: " + nodeId);
                Assert.That(GrowthValue(run, "LastRiftbeastGrowthAward"), Is.Zero);
            }
        }

        [TestCaseSource(nameof(TrialIds))]
        public void PresetStartsAtHighestTierOnTheSavedBoard(string id)
        {
            var (session, model) = Start(id);
            var trial = session.Run.SynergyTrial;
            var tier = trial.Trait.Levels.Max();
            var run = session.Run;
            var bench = session.Shop.Bench.ToArray();
            var view = FormationTraitView.For(run, session.Shop, id);

            Assert.That(run.IsPractice && session.Shop.UnlimitedGold, Is.True);
            Assert.That(run.HasBlockingChoice, Is.False);
            Assert.That(run.CurrentNode, Is.SameAs(FormationCampaignRules.Nodes[trial.NodeIndex]));
            Assert.That(model.Defenders.Count, Is.EqualTo(run.CurrentNode.DefenderCount).And.GreaterThan(0));
            Assert.That(model.Defenders.All(guard => terrain.CanPlaceDefender(guard.Position)), Is.True);
            Assert.That(bench.Select(piece => piece.Id), Is.EquivalentTo(trial.Roster));
            Assert.That(model.Units.Select(unit => unit.Instance), Is.EquivalentTo(bench.Select(piece => piece.Instance)));
            Assert.That(model.EnabledCount, Is.LessThanOrEqualTo(session.Shop.PopulationCap));
            Assert.That(model.Units.All(unit => FormationDeployment.Fits(unit.DeploymentCells)), Is.True);
            var occupied = new HashSet<Vector2Int>();
            foreach (var unit in model.Units)
                foreach (var cell in unit.DeploymentCells.allPositionsWithin)
                    Assert.That(occupied.Add(cell), Is.True, "Overlapping deployment at " + cell);
            Assert.That(view.BadgeMembers.Select(member => member.CardId), Is.EquivalentTo(trial.BadgeWearers));
            Assert.That(view.ActiveLevel, Is.EqualTo(tier));
            Assert.DoesNotThrow(session.Shop.Validate);

            Assert.That(model.StartBattle(), Is.True);
            Assert.That(model.ActiveSynergies[id], Is.EqualTo(tier));
            model.Advance(28f);
            Assert.That(model.EncounterProgress, Is.GreaterThan(0), "The default formation reaches and damages the guards");
        }

        [TestCase("整合")]
        [TestCase("泥岩")]
        public void TrialProgressPaysOnceThenCarriesIntoTheNextAttempt(string id)
        {
            var (session, model) = Start(id);
            var run = session.Run;
            var positions = model.Units.Select(unit => (unit.Instance, unit.Spawn)).ToArray();
            var defenders = model.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.MaxHealth)).ToArray();
            int gold = session.Shop.Gold;

            Assert.That(model.StartBattle(), Is.True);
            if (id == "泥岩") Assert.That(model.Summons.Single(unit => unit.ArtId == "GOLEM").Name, Is.EqualTo("泥岩巨像 4"));
            model.Advance((float)model.LimitSeconds + 1);
            Assert.That(model.Phase, Is.EqualTo(FormationPhase.Won).Or.EqualTo(FormationPhase.Lost));
            bool won = model.Phase == FormationPhase.Won;
            Assert.That(session.SettleBattle(won, model.EncounterProgress, model.InitialDefenderCount,
                model.RemainingDefenders, model.BossAlive), Is.Null);
            var firstProgress = (run.Hope, run.MudrockXP, run.LastTrialProgress);
            Assert.That(firstProgress.LastTrialProgress, Is.Not.Empty);
            int hope = 30 + (won ? 2 : 0);
            Assert.That(firstProgress.Hope, Is.EqualTo(id == "整合" ? hope : 0));
            Assert.That(firstProgress.MudrockXP, Is.EqualTo(id == "泥岩" ? 80 : 0));

            session.SettleBattle(won, model.EncounterProgress, model.InitialDefenderCount, model.RemainingDefenders, model.BossAlive);
            Assert.That((run.Hope, run.MudrockXP, run.LastTrialProgress), Is.EqualTo(firstProgress));
            Assert.That(run.PendingBalls, Is.Empty);
            Assert.That(run.SquadHP, Is.EqualTo(100));
            if (id == "泥岩") Assert.That(session.Shop.Gold, Is.EqualTo(gold));

            var retry = (FormationBattleModel)typeof(FormationShopSession).GetMethod("PreparePracticeBattle", SessionCommand)
                .Invoke(session, new object[] { run.NodeIndex });
            Assert.That(retry, Is.Not.Null);
            Assert.That(retry.Units.Select(unit => (unit.Instance, unit.Spawn)), Is.EqualTo(positions));
            Assert.That(retry.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.MaxHealth)), Is.EqualTo(defenders));
            Assert.That((run.Hope, run.MudrockXP), Is.EqualTo((firstProgress.Hope, firstProgress.MudrockXP)));
            Assert.That(retry.StartBattle(), Is.True);
            if (id == "泥岩") Assert.That(retry.Summons.Single(unit => unit.ArtId == "GOLEM").Name, Is.EqualTo("泥岩巨像 5"));
        }

        (FormationShopSession Session, FormationBattleModel Model) Start(string id)
        {
            var trial = FormationSynergyTrial.Find(id);
            Assert.That(trial, Is.Not.Null);
            var session = (FormationShopSession)typeof(FormationShopSession).GetMethod("StartSynergyTrial", SessionCommand)
                .Invoke(null, new object[] { Seed, trial });
            var model = new FormationBattleModel(Seed, terrain);
            session.ApplyTo(model);
            return (session, model);
        }
    }
}
