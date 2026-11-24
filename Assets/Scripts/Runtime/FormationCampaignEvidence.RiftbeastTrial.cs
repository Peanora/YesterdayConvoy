using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationCampaignEvidence
    {
        const string RiftbeastTrialFlag = "-formationRiftbeastTrialEvidence";
        const string RiftbeastTrialClipsFlag = "-formationRiftbeastTrialClips";
        static bool RiftbeastTrialRequested => Array.IndexOf(Environment.GetCommandLineArgs(), RiftbeastTrialFlag) >= 0;

        [Serializable]
        sealed class RiftbeastTrialStage
        {
            public string id, outcome;
            public int comboTriggers, skillBeats, resonanceTriggers, skillCasts;
            public float comboBeats, actionDurationMultiplier;
            public double sampleAt, battleSeconds;
            public double[] firstCastTimes;
            public string[] resonanceEvents;
        }

        IEnumerator VerifyRiftbeastTrial()
        {
            yield return WaitForStrategyUi(() => !controller.FormationBoardUnfoldActive && !controller.Campaign.OpeningRewardsPending,
                "The normal campaign entrance finishes opening", timeoutSeconds: 25);
            yield return ResolveChoices();
            yield return WaitForStrategyUi(() => !controller.FormationDecisionVisible, "The opening choice has closed");
            bool useMouse = Application.platform == RuntimePlatform.WindowsPlayer && StrategyUiWindow() != IntPtr.Zero;
            result.scope = "Authored FormationBattle Windows Player. Both selectable Riftbeast presets run on the same board through ordinary combat. " +
                "First measurable beats and the cast sample run at natural speed. The remainder advances the real simulation to its own outcome. " +
                (useMouse ? "Menu and start accept Windows mouse input." : "Selection and start use the production controller commands.");

            FormationBattleModel linked = null;
            (string ArtId, Vector2 Position, float Health, float Attack)[] linkedGuards = null;
            foreach (bool link in new[] { true, false })
            {
                string id = link ? FormationSynergyTrial.RiftbeastLinkId : FormationSynergyTrial.RiftbeastControlId;
                string prefix = link ? "01-linked" : "02-combo-only";
                result.node = id;
                if (useMouse)
                {
                    yield return ClickStrategyUi(new Vector2(1239, 38));
                    yield return ClickStrategyUi(new Vector2(ApprovedUi.Menu.center.x, 253));
                    yield return Frame(prefix + "-picker");
                    yield return ClickStrategyUi(new Vector2(link ? 337.5f : 637.5f, 571.5f));
                }
                else controller.SelectSynergyTrial(id);

                var run = controller.Campaign;
                var model = controller.Model;
                Assert(run.SynergyTrial == FormationSynergyTrial.Find(id) && run.SynergyTrial != null && !run.HasBlockingChoice &&
                    model.Phase == FormationPhase.Preparation, id + " opens as a fresh playable preset");
                var bear = model.Units.Single(unit => unit.Enabled && unit.ArtId == "B22");
                var saint = model.Units.Single(unit => unit.Enabled && unit.ArtId == "B13");
                Assert(run.TraitCount("连击") == 6 && run.TraitCount("同频") == (link ? 2 : 1) &&
                    run.AllEquipment.Single(item => item.Key == "徽章:同频").Owner == (link ? bear.Instance : 0),
                    id + " equips the only test variable and preserves the six native Combo members");
                if (link)
                    Assert(run.ResonanceLeaderInstance == bear.Instance && run.ResonancePartnerInstance == saint.Instance,
                        "The preset assigns Riftbeast as leader and Saint as support");
                var guards = model.Defenders.Select(guard => (guard.ArtId, guard.Position, guard.MaxHealth, guard.Attack)).ToArray();
                Assert(guards.Length > 0 && model.Defenders.All(guard => model.Terrain.CanPlaceDefender(guard.Position)),
                    id + " uses a legal guard placement on the saved board");
                if (link) { linked = model; linkedGuards = guards; }
                else
                    Assert(model.Terrain.Regions.SequenceEqual(linked.Terrain.Regions),
                        "Both presets open the same board layout");
                if (!link)
                    Assert(guards.SequenceEqual(linkedGuards) && model.LimitSeconds == linked.LimitSeconds &&
                        model.Units.Select(unit => (unit.ArtId, unit.Star, unit.Spawn))
                            .SequenceEqual(linked.Units.Select(unit => (unit.ArtId, unit.Star, unit.Spawn))),
                        "Both presets share guards, timer, roster, stars and deployment positions");

                yield return ReadyArt();
                yield return WaitForScoutingView(false);
                yield return Frame(prefix + "-preparation");
                if (useMouse) yield return ClickStrategyUi(FormationBattleController.FormationStartRect.center);
                else Assert(controller.StartFormationBattleOpening(), "The start button action accepts the " + id + " preset");
                Assert(model.Phase == FormationPhase.Fighting && model.Speed == 1 && model.ActiveSynergies["连击"] == 6 &&
                    model.ActiveSynergies["同频"] == (link ? 2 : 0), id + " locks the actual tiers at normal battle speed");
                yield return WaitForStrategyUi(() => !controller.FormationBattleOpeningActive, id + " completes the standard battle opening", 8);
                yield return WaitForStrategyUi(() =>
                {
                    var readout = model.RiftbeastTrialReadout();
                    return readout.ComboTriggers > 0 && (!link || readout.ResonanceTriggers > 0);
                }, id + " reaches the first measured trigger without fast-forwarding", Math.Min(model.LimitSeconds + 5, 40));
                var stage = new RiftbeastTrialStage { id = id, sampleAt = model.Clock };
                result.riftbeastTrials.Add(stage);
                yield return Frame(prefix + "-trigger");
                yield return CaptureInterfaceClip(prefix + "-trigger-and-follow-through", 48, RiftbeastTrialClipsFlag, () => IsBattleRunning);

                yield return WaitForStrategyUi(() =>
                {
                    var readout = model.RiftbeastTrialReadout();
                    return link ? readout.LastActionMultiplier < 1 : readout.SkillCasts >= 2;
                }, id + " plays the next observed casts without fast-forwarding", Math.Min(model.LimitSeconds + 5, 40));
                stage.actionDurationMultiplier = model.RiftbeastTrialReadout().LastActionMultiplier;
                yield return Frame(prefix + "-cast");
                while (IsBattleRunning)
                {
                    if (model.Clock > model.LimitSeconds + .01)
                        throw new InvalidOperationException(id + " exceeded the test timer");
                    model.Advance(1f);
                    yield return null;
                }

                var final = model.RiftbeastTrialReadout();
                stage.comboTriggers = final.ComboTriggers;
                stage.skillBeats = final.SkillBeats;
                stage.comboBeats = final.ComboBeats;
                stage.resonanceTriggers = final.ResonanceTriggers;
                stage.skillCasts = final.SkillCasts;
                stage.battleSeconds = model.Clock;
                stage.outcome = model.Phase.ToString();
                stage.firstCastTimes = model.SkillCasts.Where(cast => cast.Instance == bear.Instance).Take(8).Select(cast => cast.At).ToArray();
                stage.resonanceEvents = model.BattleEvents.Where(line => line.Contains(":同频:")).ToArray();
                Assert((model.Phase is FormationPhase.Won or FormationPhase.Lost) && model.Clock <= model.LimitSeconds + .01 &&
                    model.EncounterProgress > 0 &&
                    stage.comboTriggers > 0 && stage.skillCasts > 0, id + " reaches ordinary settlement after real attacks and skills");
                Assert(link
                    ? stage.skillBeats > 0 && stage.comboBeats > 0 && stage.resonanceTriggers > 0 &&
                        stage.resonanceEvents.Length == stage.resonanceTriggers &&
                        stage.resonanceEvents.All(line => line.EndsWith(":" + bear.Instance, StringComparison.Ordinal)) &&
                        stage.actionDurationMultiplier < 1
                    : stage.skillBeats == 0 && stage.comboBeats == 0 && stage.resonanceTriggers == 0 &&
                        stage.resonanceEvents.Length == 0 && Mathf.Approximately(stage.actionDurationMultiplier, 1),
                    id + " establishes the expected connection between Combo, Resonance beats and Riftbeast's next cast");
                result.battles++;
                yield return Frame(prefix + "-result");
            }

            var previous = controller.Model;
            controller.ResetDemo();
            var retry = controller.Model.RiftbeastTrialReadout();
            Assert(controller.Model != previous && controller.Model.Phase == FormationPhase.Preparation &&
                retry.ComboTriggers == 0 && retry.SkillBeats == 0 && retry.ComboBeats == 0 && retry.ResonanceTriggers == 0 &&
                controller.Campaign.SynergyTrial == FormationSynergyTrial.Find(FormationSynergyTrial.RiftbeastControlId),
                "Retry preserves the selected preset and clears observations from the last battle");
        }
    }
}
