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
        public void RiftbeastComparisonKeepsTheSameFormationAndTarget()
        {
            var (linkedSession, linked) = Start("riftbeast-link");
            var (controlSession, control) = Start("riftbeast-control");
            var linkedRun = linkedSession.Run;
            var controlRun = controlSession.Run;
            var linkedBeast = linked.Units.Single(unit => unit.ArtId == "B22");
            var controlBeast = control.Units.Single(unit => unit.ArtId == "B22");

            Assert.That(linkedRun.CurrentNode, Is.SameAs(controlRun.CurrentNode));
            Assert.That(linked.LimitSeconds, Is.EqualTo(control.LimitSeconds));
            Assert.That(linkedRun.HasBlockingChoice || controlRun.HasBlockingChoice, Is.False);
            var expectedCards = new[] { "B22", "B13", "M20", "B23", "B25", "WIS" }
                .Select(id => FormationCampaignRules.Find(id).CardId);
            Assert.That(linkedSession.Shop.Bench.Select(piece => piece.Id), Is.EquivalentTo(expectedCards));
            Assert.That(linked.Units.Count, Is.EqualTo(6));
            Assert.That(linked.Units.All(unit => unit.Enabled && unit.Star == 1), Is.True);
            Assert.That(linked.Units.Select(unit => (unit.ArtId, unit.Star, unit.Spawn)),
                Is.EqualTo(control.Units.Select(unit => (unit.ArtId, unit.Star, unit.Spawn))));
            var linkedGuard = linked.Defenders.Single();
            var controlGuard = control.Defenders.Single();
            Assert.That(terrain.CanPlaceDefender(linkedGuard.Position), Is.True);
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
            Assert.That(controlRun.AllEquipment.Single(item => item.Key == "徽章:同频").Owner, Is.Zero);
            Assert.That(linked.ActiveSynergies["连击"], Is.EqualTo(6));
            Assert.That(control.ActiveSynergies["连击"], Is.EqualTo(6));
            Assert.That(linked.ActiveSynergies["同频"], Is.EqualTo(2));
            Assert.That(control.ActiveSynergies["同频"], Is.Zero);
        }

        [Test]
        public void RiftbeastTrialExposesNativeSkillAndComboBeatsDuringOrdinaryCombat()
        {
            var (_, linked) = Start("riftbeast-link");
            var (_, control) = Start("riftbeast-control");
            Assert.That(linked.StartBattle(), Is.True);
            Assert.That(control.StartBattle(), Is.True);

            float quickestLinkedAction = 1;
            float quickestControlAction = 1;
            for (int i = 0; i < 80 && linked.Phase == FormationPhase.Fighting && control.Phase == FormationPhase.Fighting; i++)
            {
                linked.Advance(.5f);
                control.Advance(.5f);
                quickestLinkedAction = Mathf.Min(quickestLinkedAction,
                    RiftbeastTrialValue<float>(RiftbeastTrialReadout(linked), "LastActionMultiplier"));
                quickestControlAction = Mathf.Min(quickestControlAction,
                    RiftbeastTrialValue<float>(RiftbeastTrialReadout(control), "LastActionMultiplier"));
            }

            var linkedReadout = RiftbeastTrialReadout(linked);
            var controlReadout = RiftbeastTrialReadout(control);
            int linkedCombos = RiftbeastTrialValue<int>(linkedReadout, "ComboTriggers");
            int linkedCasts = RiftbeastTrialValue<int>(linkedReadout, "SkillCasts");
            int linkedResonances = RiftbeastTrialValue<int>(linkedReadout, "ResonanceTriggers");
            int controlCasts = RiftbeastTrialValue<int>(controlReadout, "SkillCasts");
            Assert.That(linked.Clock, Is.EqualTo(control.Clock).Within(.001));
            Assert.That(linkedCombos, Is.GreaterThan(0));
            Assert.That(RiftbeastTrialValue<int>(controlReadout, "ComboTriggers"), Is.GreaterThan(0));
            Assert.That(RiftbeastTrialValue<int>(linkedReadout, "SkillBeats"),
                Is.GreaterThan(0).And.LessThanOrEqualTo(4 * linkedCasts));
            Assert.That(RiftbeastTrialValue<float>(linkedReadout, "ComboBeats"),
                Is.EqualTo(.5f * linkedCombos).Within(.001f));
            Assert.That(RiftbeastTrialValue<int>(controlReadout, "SkillBeats"), Is.Zero);
            Assert.That(RiftbeastTrialValue<float>(controlReadout, "ComboBeats"), Is.Zero);
            Assert.That(RiftbeastTrialValue<int>(controlReadout, "ResonanceTriggers"), Is.Zero);
            Assert.That(linkedResonances, Is.GreaterThan(0));
            Assert.That(linkedResonances, Is.EqualTo(linked.BattleEvents.Count(message =>
                message.EndsWith($":同频:{linked.Campaign.MainCarryInstance}", StringComparison.Ordinal))));
            Assert.That(quickestLinkedAction, Is.EqualTo(.85f).Within(.001f));
            Assert.That(quickestControlAction, Is.EqualTo(1f).Within(.001f));
            Assert.That(controlCasts, Is.EqualTo(control.SkillCasts.Count(cast => cast.UnitId == "B22")));
            Assert.That(linkedCasts, Is.EqualTo(linked.SkillCasts.Count(cast => cast.UnitId == "B22")));
            TestContext.WriteLine($"At {linked.Clock:0.0}s: linked casts={linkedCasts}, control casts={controlCasts}; " +
                $"linked resonances={linkedResonances}");
        }

        static object RiftbeastTrialReadout(FormationBattleModel model) =>
            typeof(FormationBattleModel).GetMethod("RiftbeastTrialReadout", SessionCommand).Invoke(model, null);

        static T RiftbeastTrialValue<T>(object readout, string property) =>
            (T)readout.GetType().GetProperty(property).GetValue(readout);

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
