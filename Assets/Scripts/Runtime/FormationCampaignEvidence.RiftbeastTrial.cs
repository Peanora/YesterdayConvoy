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
        const int ExpectedRiftbeastTrialSeconds = 30;
        static bool RiftbeastTrialRequested => Array.IndexOf(Environment.GetCommandLineArgs(), RiftbeastTrialFlag) >= 0;

        [Serializable]
        sealed class RiftbeastRankingEvidence
        {
            public string cardId, name;
            public float damage;
            public bool hasPortrait;
        }

        [Serializable]
        sealed class RiftbeastTrialStage
        {
            public string id, outcome;
            public int growthLayers, trainingGrade, heavyStrikes, comboTriggers, skillBeats, resonanceTriggers, skillCasts, effectiveSkillCasts;
            public float startingAttack, targetMaxHealth, targetArmor, comboBeats, actionDurationMultiplier;
            public float personalDamage, personalDps, saintGrantedDamage, teamDamage, targetHealthLoss;
            public double sampleAt, battleSeconds, shortestCastGap;
            public double[] firstCastTimes;
            public string[] resonanceEvents;
            public RiftbeastRankingEvidence[] combatRanking, settlementRanking;
        }

        RiftbeastRankingEvidence[] CaptureRiftbeastRanking(FormationBattleModel model, FormationFighter bear, string sample)
        {
            var rows = controller.FormationDamageRankingRows();
            var units = model.Units.Where(unit => unit.Enabled).ToArray();
            float personal = model.RiftbeastTrialReadout().PersonalDamage;
            float granted = Mathf.Max(0, bear.DamageDone - personal);
            var grantRows = rows.Where(row => row.Name == "圣徒 · 赐福").ToArray();
            int grants = granted > 0 ? 1 : 0;
            Assert(rows.Length == units.Length + grants && grantRows.Length == grants &&
                rows.Select(row => row.Damage).SequenceEqual(rows.Select(row => row.Damage).OrderByDescending(damage => damage)),
                sample + " shows one ordered row per deployed fighter and only adds active Blessing");
            Assert(units.All(unit =>
            {
                var row = rows.Single(entry => entry.Name == unit.Name);
                return row.CardId == FormationUnitCatalog.Find(unit.ArtId).CardId && row.Portrait != null &&
                    Mathf.Approximately(row.Damage, unit == bear ? personal : unit.DamageDone);
            }) && (grants == 0 || grantRows[0].CardId == "CARD_B13" && grantRows[0].Portrait != null &&
                Mathf.Approximately(grantRows[0].Damage, granted)) &&
                Mathf.Abs(rows.Sum(row => row.Damage) - units.Sum(unit => unit.DamageDone)) < .1f,
                sample + " uses actual portraits and attributes every point without overlap");
            return rows.Select(row => new RiftbeastRankingEvidence
            {
                cardId = row.CardId, name = row.Name, damage = row.Damage, hasPortrait = row.Portrait != null
            }).ToArray();
        }

        IEnumerator VerifyRiftbeastTrial()
        {
            yield return WaitForStrategyUi(() => !controller.FormationBoardUnfoldActive && !controller.Campaign.OpeningRewardsPending,
                "The normal campaign entrance finishes opening", timeoutSeconds: 25);
            yield return ResolveChoices();
            yield return WaitForStrategyUi(() => !controller.FormationDecisionVisible, "The opening choice has closed");
            bool useMouse = Application.platform == RuntimePlatform.WindowsPlayer && StrategyUiWindow() != IntPtr.Zero;
            result.scope = $"Authored FormationBattle Windows Player. Fully trained and solo four-star Riftbeast presets fight the same guard for {ExpectedRiftbeastTrialSeconds} simulated seconds. " +
                "First damage and cast observations run at normal speed. The remainder advances the real battle simulation. Damage measures actual guard HP loss. " +
                (useMouse ? "Menu and start accept Windows mouse input." : "Selection and start use the production controller commands.");

            FormationBattleModel linked = null;
            FormationFighter linkedBeast = null;
            (string id, Vector2 cell, float health, float attack, float armor, float interval, float range, float resist) linkedGuard = default;
            foreach (bool link in new[] { true, false })
            {
                string id = link ? FormationSynergyTrial.RiftbeastLinkId : FormationSynergyTrial.RiftbeastControlId;
                string prefix = link ? "01-linked" : "02-solo";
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
                Assert(bear.Star == 4 && run.MainCarryInstance == bear.Instance &&
                    run.RiftbeastGrowthLayers == (link ? 12 : 0) && run.TraitCount("连击") == (link ? 6 : 1) &&
                    run.TraitCount("同频") == (link ? 2 : 0), id + " has the expected four-star build and training");
                if (link)
                {
                    var saint = model.Units.Single(unit => unit.Enabled && unit.ArtId == "B13");
                    Assert(model.EnabledCount == 6 && model.Units.Where(unit => unit != bear).All(unit => unit.Star == 1) &&
                        run.ResonanceLeaderInstance == bear.Instance && run.ResonancePartnerInstance == saint.Instance &&
                        run.AllEquipment.Single(item => item.Key == "徽章:同频").Owner == bear.Instance &&
                        run.AllEquipment.Count(item => item.Key == "徽章:连击" && item.Owner != 0) == 2,
                        "The full preset uses one-star support, two Combo badges, and Riftbeast leading with Saint");
                }
                else
                    Assert(model.EnabledCount == 1 && run.AllEquipment.Count == 0, "The baseline is a bare solo Riftbeast");
                var guard = model.Defenders.Single();
                Assert(guard.ArtId == "D02" && model.Terrain.CanPlaceDefender(guard.Position) &&
                    Mathf.Approximately(guard.MaxHealth, 250000) && Mathf.Approximately(guard.Armor, 60) &&
                    Math.Abs(model.LimitSeconds - ExpectedRiftbeastTrialSeconds) < .001,
                    $"{id} uses the {ExpectedRiftbeastTrialSeconds}-second durable guard test");
                var guardSetup = (guard.ArtId, guard.Position, guard.MaxHealth, guard.Attack, guard.Armor, guard.Interval, guard.Range,
                    guard.MagicResistance);
                if (link) { linked = model; linkedBeast = bear; linkedGuard = guardSetup; }
                else
                {
                    Assert(model.Terrain.Regions.SequenceEqual(linked.Terrain.Regions) && bear.Spawn == linkedBeast.Spawn &&
                        guardSetup == linkedGuard,
                        "Both presets share the board, Riftbeast star and spawn, and guard placement and stats");
                }

                var stage = new RiftbeastTrialStage
                {
                    id = id, growthLayers = run.RiftbeastGrowthLayers, startingAttack = model.RiftbeastTrialReadout().Attack,
                    targetMaxHealth = guard.MaxHealth, targetArmor = guard.Armor
                };
                result.riftbeastTrials.Add(stage);

                yield return ReadyArt();
                yield return WaitForScoutingView(false);
                yield return Frame(prefix + "-preparation");
                if (useMouse) yield return ClickStrategyUi(FormationBattleController.FormationStartRect.center);
                else Assert(controller.StartFormationBattleOpening(), "The start button action accepts the " + id + " preset");
                // Starting from the real preparation UI reprojects shop actors before combat.
                bear = model.Units.Single(unit => unit.Enabled && unit.ArtId == "B22");
                guard = model.Defenders.Single();
                Assert(model.Phase == FormationPhase.Fighting && model.Speed == 1 && model.ActiveSynergies["连击"] == (link ? 6 : 0) &&
                    model.ActiveSynergies["同频"] == (link ? 2 : 0), id + " locks the actual tiers at normal battle speed");
                yield return WaitForStrategyUi(() => !controller.FormationBattleOpeningActive, id + " completes the standard battle opening", 8);
                yield return WaitForStrategyUi(() =>
                {
                    var readout = model.RiftbeastTrialReadout();
                    return readout.PersonalDamage > 0 && (!link || (readout.ComboTriggers > 0 && readout.ResonanceTriggers > 0));
                }, id + " reaches the first measured personal damage without fast-forwarding", 40);
                stage.sampleAt = model.Clock;
                yield return Frame(prefix + "-trigger");
                yield return CaptureInterfaceClip(prefix + "-trigger-and-follow-through", 48, RiftbeastTrialClipsFlag, () => IsBattleRunning);

                yield return WaitForStrategyUi(() =>
                {
                    var readout = model.RiftbeastTrialReadout();
                    return link ? readout.LastActionMultiplier < 1 && readout.HeavyStrikes > 0 : readout.SkillCasts >= 2;
                }, id + " plays the measured skill actions without fast-forwarding", 40);
                stage.actionDurationMultiplier = model.RiftbeastTrialReadout().LastActionMultiplier;
                yield return Frame(prefix + "-cast");
                model.Paused = true;
                double clockBeforePause = model.Clock;
                var beforePause = model.RiftbeastTrialReadout();
                stage.combatRanking = CaptureRiftbeastRanking(model, bear, id + " in combat");
                model.Advance(2f);
                yield return Frame(prefix + "-ranking-paused");
                var afterPause = model.RiftbeastTrialReadout();
                Assert(model.Clock == clockBeforePause && beforePause.PersonalDamage == afterPause.PersonalDamage &&
                    beforePause.HeavyStrikes == afterPause.HeavyStrikes,
                    id + " freezes damage, strikes, and clock while paused");
                Assert(controller.FormationDamageRankingRows().Select(row => (row.CardId, row.Name, row.Damage))
                    .SequenceEqual(stage.combatRanking.Select(row => (row.cardId, row.name, row.damage))),
                    id + " preserves the displayed ranking while paused");
                model.Paused = false;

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
                stage.effectiveSkillCasts = final.EffectiveSkillCasts;
                stage.trainingGrade = model.RiftbeastGrowthGrade();
                stage.heavyStrikes = final.HeavyStrikes;
                stage.personalDamage = final.PersonalDamage;
                stage.saintGrantedDamage = bear.DamageDone - stage.personalDamage;
                stage.teamDamage = model.Units.Sum(unit => unit.DamageDone);
                stage.targetHealthLoss = stage.targetMaxHealth - guard.Health;
                stage.battleSeconds = model.Clock;
                stage.personalDps = stage.personalDamage / (float)stage.battleSeconds;
                stage.outcome = model.Phase.ToString();
                var castTimes = model.SkillCasts.Where(cast => cast.Instance == bear.Instance).Select(cast => cast.At).ToArray();
                stage.firstCastTimes = castTimes.Take(8).ToArray();
                stage.shortestCastGap = castTimes.Skip(1).Zip(castTimes, (later, earlier) => later - earlier).DefaultIfEmpty(0).Min();
                stage.resonanceEvents = model.BattleEvents.Where(line => line.Contains(":同频:")).ToArray();
                float minimumCastGap = link ? FormationBattleModel.TrainedRiftbeastSkillInterval : FormationBattleModel.RiftbeastSkillInterval;
                Assert(model.Phase == FormationPhase.Lost && Math.Abs(model.Clock - ExpectedRiftbeastTrialSeconds) < .001 && guard.Alive &&
                    stage.personalDamage > 0 && stage.effectiveSkillCasts >= 2 && stage.shortestCastGap >= minimumCastGap - .0001 &&
                    stage.trainingGrade == (link ? 3 : 0),
                    $"{id} measures ordinary combat for the full {ExpectedRiftbeastTrialSeconds} seconds with a surviving target");
                Assert(Math.Abs(stage.teamDamage - stage.targetHealthLoss) < 2 &&
                    stage.saintGrantedDamage >= 0 && (link
                        ? stage.saintGrantedDamage > 0 && stage.personalDamage > model.Units.Where(unit => unit != bear).Max(unit => unit.DamageDone)
                        : Mathf.Approximately(stage.saintGrantedDamage, 0) && Mathf.Approximately(stage.personalDamage, stage.teamDamage)),
                    id + " reconciles actual target health loss with attributed damage and Riftbeast leads damage");
                Assert(link
                    ? stage.heavyStrikes >= 6 && stage.shortestCastGap < FormationBattleModel.RiftbeastSkillInterval &&
                        stage.comboTriggers > 0 && stage.skillBeats > 0 && stage.comboBeats > 0 && stage.resonanceTriggers > 0 &&
                        stage.resonanceEvents.Length == stage.resonanceTriggers &&
                        stage.resonanceEvents.All(line => line.EndsWith(":" + bear.Instance, StringComparison.Ordinal)) &&
                        stage.actionDurationMultiplier < 1
                    : stage.heavyStrikes == 0 && stage.comboTriggers == 0 && stage.skillBeats == 0 && stage.comboBeats == 0 && stage.resonanceTriggers == 0 &&
                        stage.resonanceEvents.Length == 0 && Mathf.Approximately(stage.actionDurationMultiplier, 1),
                    id + " shows the expected trained strikes, Combo, Resonance, and action duration");
                stage.settlementRanking = CaptureRiftbeastRanking(model, bear, id + " at settlement");
                Assert(stage.settlementRanking[0].cardId == "CARD_B22" &&
                    (link ? stage.settlementRanking.Length == 7 : stage.settlementRanking.Length == 1),
                    id + " keeps Riftbeast first and exposes the complete settled ranking");
                result.battles++;
                yield return Frame(prefix + "-result");
            }

            var full = result.riftbeastTrials[0];
            var solo = result.riftbeastTrials[1];
            Assert(Mathf.Approximately(full.startingAttack, solo.startingAttack * 1.96f) &&
                Math.Abs(full.battleSeconds - solo.battleSeconds) < .001 && full.personalDamage > solo.personalDamage * 1.8f,
                "The mature build gains 96% starting attack and delivers more than 1.8 times the solo personal damage in the same window");
            controller.SelectSynergyTrial(FormationSynergyTrial.RiftbeastLinkId);
            var previous = controller.Model;
            controller.ResetDemo();
            var retry = controller.Model.RiftbeastTrialReadout();
            Assert(controller.Model != previous && controller.Model.Phase == FormationPhase.Preparation &&
                retry.ComboTriggers == 0 && retry.SkillBeats == 0 && retry.ComboBeats == 0 && retry.ResonanceTriggers == 0 &&
                retry.PersonalDamage == 0 && retry.HeavyStrikes == 0 && controller.Campaign.RiftbeastGrowthLayers == 12 &&
                controller.Campaign.SynergyTrial == FormationSynergyTrial.Find(FormationSynergyTrial.RiftbeastLinkId),
                "Retry preserves the selected grown preset and clears observations from the battle");
        }
    }
}
