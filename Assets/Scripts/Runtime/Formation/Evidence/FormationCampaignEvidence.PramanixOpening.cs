using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationCampaignEvidence
    {
        const string PramanixOpeningEvidenceFlag = "-formationPramanixOpeningSmokeTest";
        const string PramanixControllerInputFlag = "-formationPramanixOpeningControllerInput";
        const string BossOpeningsEvidenceFlag = "-formationBossOpeningsSmokeTest";
        static bool PramanixOpeningRequested => Array.IndexOf(Environment.GetCommandLineArgs(), PramanixOpeningEvidenceFlag) >= 0;
        static bool BossOpeningsRequested => Array.IndexOf(Environment.GetCommandLineArgs(), BossOpeningsEvidenceFlag) >= 0;

        readonly struct BossOpeningScenario
        {
            public readonly string Name, ArtId, Music;
            public readonly Action SelectTrial;

            public BossOpeningScenario(string name, string artId, string music, Action selectTrial)
            {
                Name = name;
                ArtId = artId;
                Music = music;
                SelectTrial = selectTrial;
            }
        }

        [Serializable]
        sealed class BossOpeningReplay
        {
            public string boss, artId, formalNode, formalMap, voiceClip, battleMusicClip;
            public double handoffSeconds, engineHandoffSeconds, audioCaptureSeconds;
            public long audioCaptureUtcTicks;
            public int capturedFrames, heldVoiceSample, resumedVoiceSample, phaseOneRandomVoices;
        }

        BossOpeningScenario PramanixOpeningScenario() =>
            new BossOpeningScenario("pramanix", "D27", "battle", controller.SelectPramanixBossTrial);

        IEnumerator VerifyBossOpenings()
        {
            result.scope = "Rendered Windows Player. A seeded formal challenge uses fixture wins before the three solo boss draws and the paired elites. " +
                "Dedicated trials use the production controller actions at 1x, with actual listener capture and pause, resume and mute checks.";
            var scenarios = new[]
            {
                PramanixOpeningScenario(),
                new BossOpeningScenario("supernova", "D31", "arsonist", controller.SelectSupernovaBossTrial),
                new BossOpeningScenario("makoto", FormationCampaignRules.MakotoBossArtId, MakotoOpeningMusic, controller.SelectMakotoBossTrial)
            };
            foreach (var boss in scenarios)
                result.bossOpenings.Add(new BossOpeningReplay { boss = boss.Name, artId = boss.ArtId });

            var run = controller.Campaign;
            yield return WaitForOpeningDelivery();
            yield return ResolveChoices();
            foreach (var node in FormationCampaignRules.Nodes.Where(node => node.Kind == "首领" || node.Id == "3-5"))
            {
                if (node.Id == "3-5")
                {
                    yield return VerifyPairedElitePaperOpening(node);
                    continue;
                }
                var draw = FormationPlaneBossPlan.Resolve(run.DefenseSeed, node);
                var boss = scenarios.Single(scenario => scenario.ArtId == draw.Boss.ArtId);
                var replay = result.bossOpenings.Single(sample => sample.artId == boss.ArtId);
                yield return VerifyFormalBossOpening(node, boss, replay);
            }
            Assert(result.bossOpenings.All(sample => !string.IsNullOrEmpty(sample.formalNode)),
                "All three seeded solo boss draws use their own opening");

            foreach (var boss in scenarios)
            {
                var replay = result.bossOpenings.Single(sample => sample.artId == boss.ArtId);
                yield return PrepareBossOpeningTrial(boss);
                yield return RecordBossOpening(boss, replay, false, BossOpeningsEvidenceFlag);
                yield return VerifyBossOpeningPause(boss, replay);
                yield return VerifyBossOpeningMute(boss);
            }
        }

        IEnumerator VerifyPramanixOpening()
        {
            result.scope = "Rendered Windows Player. A seeded formal finale uses fixture wins before the drawn boss. " +
                "The dedicated trial runs at normal speed; subsequent trial checks cover pause and the sound option.";
            var boss = PramanixOpeningScenario();
            var replay = result.pramanixOpening = new BossOpeningReplay { boss = boss.Name, artId = boss.ArtId };
            var run = controller.Campaign;
            yield return WaitForOpeningDelivery();
            yield return ResolveChoices();
            var finale = FormationCampaignRules.Nodes.First(node => node.Kind == "首领" &&
                FormationPlaneBossPlan.Resolve(run.DefenseSeed, node).Boss.ArtId == boss.ArtId);
            yield return AdvanceFormalFinaleFixture(finale.Id);
            StageDefenseEvidenceRoster(finale.Plane, false);
            yield return ReadyArt();
            Assert(!controller.Campaign.IsPractice && IsSoloBoss(boss.ArtId), "The formal draw selects the actual Pramanix boss");
            replay.formalNode = finale.Id;
            replay.formalMap = FormationBattleMaps.DisplayName(controller.Campaign.CurrentBoard);
            Assert(controller.StartFormationBattleOpening() && IsBossOpening(boss.ArtId),
                "The formal battle start plays the Pramanix opening");
            yield return WaitForStrategyUi(() => controller.FormationOpeningTime >= .5f,
                "The formal opening progresses with the drawn boss");
            yield return Frame("formal-pramanix-opening");

            bool nativeMenu = Array.IndexOf(Environment.GetCommandLineArgs(), PramanixControllerInputFlag) < 0 &&
                Application.platform == RuntimePlatform.WindowsPlayer && StrategyUiWindow() != IntPtr.Zero;
            if (nativeMenu)
            {
                yield return ClickStrategyUi(new Vector2(1243, 30));
                yield return ClickStrategyUi(new Vector2(ApprovedUi.Menu.center.x, ApprovedUi.Menu.y + 207));
            }
            else controller.SelectPramanixBossTrial();
            yield return WaitForStrategyUi(() => controller.Campaign.IsPramanixBossTrial,
                nativeMenu ? "The production menu opens the dedicated Pramanix trial" :
                    "The production trial-selection action opens the dedicated Pramanix trial");
            yield return ReadyArt();
            yield return WaitForScoutingView(false);
            result.node = controller.Campaign.CurrentNode.Id;
            bool nativeStart = nativeMenu && StrategyUiWindow() != IntPtr.Zero;
            result.scope += $" Trial entry used {(nativeMenu ? "native mouse" : "the production controller action")}. " +
                $"Trial start used {(nativeStart ? "native mouse" : "the production controller action")}.";
            yield return RecordBossOpening(boss, replay, nativeStart, PramanixOpeningEvidenceFlag);
            yield return VerifyBossOpeningPause(boss, replay);
            yield return VerifyBossOpeningMute(boss);
        }

        bool IsSoloBoss(string artId) => controller.Model.Defenders.Count == 1 &&
            controller.Model.Defenders[0] is { HasBossHealthPhases: true, BossHealthPhase: 1 } guard &&
            guard.ArtId == artId && controller.Model.IsBossDefender(guard);

        bool IsBossOpening(string artId) => controller.FormationBossOpeningActive && controller.FormationBossOpeningArtId == artId;

        IEnumerator VerifyFormalBossOpening(FormationCampaignRules.NodeDefinition node, BossOpeningScenario boss,
            BossOpeningReplay replay)
        {
            yield return AdvanceFormalFinaleFixture(node.Id);
            StageDefenseEvidenceRoster(node.Plane, false);
            yield return ReadyArt();
            yield return WaitForScoutingView(false);
            string label = node.Id + " " + boss.Name;
            Assert(!controller.Campaign.IsPractice && IsSoloBoss(boss.ArtId), $"{label}: a true solo boss is drawn");
            replay.formalNode = node.Id;
            replay.formalMap = FormationBattleMaps.DisplayName(controller.Campaign.CurrentBoard);
            Assert(controller.StartFormationBattleOpening() && IsBossOpening(boss.ArtId),
                $"{label}: the live campaign starts the matching boss opening");
            yield return WaitForStrategyUi(() => IsBossOpening(boss.ArtId) && controller.FormationOpeningTime >= 2f,
                $"{label}: the opening advances to the portrait hold");
            yield return Frame("formal-" + boss.Name + "-opening");
            yield return WaitForStrategyUi(() => !controller.FormationBattleOpeningActive,
                $"{label}: the formal opening returns to live combat", 5);
        }

        IEnumerator VerifyPairedElitePaperOpening(FormationCampaignRules.NodeDefinition node)
        {
            yield return AdvanceFormalFinaleFixture(node.Id);
            StageDefenseEvidenceRoster(node.Plane, false);
            yield return ReadyArt();
            yield return WaitForScoutingView(false);
            var model = controller.Model;
            var elites = model.Defenders.Where(guard => guard.IsSupernovaBoss || guard.IsMakotoBoss).ToArray();
            Assert(elites.Length == 2 && elites.Any(guard => guard.IsSupernovaBoss) && elites.Any(guard => guard.IsMakotoBoss) &&
                elites.All(guard => guard.HasBossHealthPhases && !model.IsBossDefender(guard)),
                "3-5 deploys both phased elites in ordinary encounter slots");
            Assert(controller.StartFormationBattleOpening() && controller.FormationBattleOpeningActive &&
                !controller.FormationBossOpeningActive && controller.BossOpeningAudio?.isPlaying != true,
                "3-5 starts the ordinary paper opening without boss portrait or voice");
            yield return WaitForStrategyUi(() => controller.FormationBattleOpeningActive && controller.FormationOpeningTime >= 1.8f,
                "3-5 advances to the ordinary battle-order title");
            yield return Frame("formal-3-5-paired-elites-paper");
            yield return WaitForStrategyUi(() => !controller.FormationBattleOpeningActive,
                "3-5 returns from the paper opening to combat", 4);
        }

        IEnumerator PrepareBossOpeningTrial(BossOpeningScenario boss)
        {
            boss.SelectTrial();
            Assert(controller.Campaign.IsPractice && IsSoloBoss(boss.ArtId), $"{boss.Name}: the production trial selects its solo boss");
            yield return ReadyArt();
            yield return WaitForScoutingView(false);
        }

        static (int Id, Vector2 Position, float SkillCharge)[] OpeningActorState(FormationBattleModel model) =>
            model.Units.Where(unit => unit.Enabled).Cast<FormationActor>().Concat(model.Defenders)
                .Select(actor => (actor.Id, actor.Position, actor.SkillCharge)).ToArray();

        IEnumerator RecordBossOpening(BossOpeningScenario boss, BossOpeningReplay replay, bool nativeStart, string flag)
        {
            var model = controller.Model;
            string filePrefix = "trial-" + boss.Name;
            result.node = controller.Campaign.CurrentNode.Id;
            var listener = FindAnyObjectByType<AudioListener>();
            Assert(listener != null, $"{boss.Name}: a live Player listener supplies the opening mix");
            var audioCapture = listener.gameObject.AddComponent<FormationSnowBossAudioEvidence>();
            audioCapture.Begin();
            if (nativeStart) yield return ClickStrategyUi(FormationBattleController.FormationStartRect.center);
            else Assert(controller.StartFormationBattleOpening(), $"{boss.Name}: the battle-start action accepts the trial roster");
            Assert(IsBossOpening(boss.ArtId) && model.Phase == FormationPhase.Fighting && model.Speed == 1,
                $"{boss.Name}: the trial starts the matching opening at the ordinary battle speed");
            var starts = OpeningActorState(model);

            bool combatHeld = true, musicHeld = true, voicePlayed = false;
            double openingStart = Time.realtimeSinceStartupAsDouble - controller.FormationOpeningTime;
            string[] timeline = new string[64];
            yield return CaptureInterfaceClip(filePrefix + "-opening", timeline.Length, flag,
                continueRecording: () => replay.handoffSeconds == 0 ||
                    Time.realtimeSinceStartupAsDouble - openingStart < replay.handoffSeconds + .65,
                beforeFrame: frame =>
                {
                    bool opening = IsBossOpening(boss.ArtId);
                    var audio = controller.BossOpeningAudio;
                    timeline[frame] = FormattableString.Invariant($"{DateTime.UtcNow.Ticks},{controller.FormationOpeningTime:F6},{opening},{model.Clock:F6}");
                    replay.capturedFrames++;
                    if (opening)
                    {
                        combatHeld &= model.Clock <= .0001 && starts.SequenceEqual(OpeningActorState(model));
                        musicHeld &= controller.BossPhaseMusic?.isPlaying != true;
                        if (audio != null && audio.isPlaying && !audio.mute && audio.timeSamples > 0)
                        {
                            replay.voiceClip = audio.clip?.name;
                            voicePlayed = true;
                        }
                    }
                    else if (replay.handoffSeconds == 0)
                    {
                        replay.handoffSeconds = Time.realtimeSinceStartupAsDouble - openingStart;
                        replay.engineHandoffSeconds = controller.FormationOpeningTime;
                    }
                }, framesPerSecond: 10);
            File.WriteAllLines(Path.Combine(directory, filePrefix + "-timeline.csv"),
                new[] { "utc_ticks,opening_seconds,opening_active,battle_seconds" }.Concat(timeline.Take(replay.capturedFrames)));
            replay.audioCaptureUtcTicks = audioCapture.Save(Path.Combine(directory, filePrefix + "-mix.wav"), out replay.audioCaptureSeconds);
            Destroy(audioCapture);
            replay.phaseOneRandomVoices = controller.BossPhaseVoiceStarts.Count;
            replay.battleMusicClip = controller.BossPhaseMusic?.clip?.name;

            const float expectedHandoff = FormationBattleController.FormationBossOpeningDuration;
            Assert(voicePlayed && !string.IsNullOrEmpty(replay.voiceClip) && replay.audioCaptureUtcTicks > 0 &&
                replay.audioCaptureSeconds >= expectedHandoff,
                $"{boss.Name}: the dedicated intro voice source plays and the listener records it");
            Assert(combatHeld && musicHeld && replay.engineHandoffSeconds >= expectedHandoff &&
                replay.engineHandoffSeconds <= expectedHandoff + .25f,
                $"{boss.Name}: the opening holds the actors, skill charge, timer and music through the handoff ({replay.engineHandoffSeconds:F3}s engine time)");
            Assert(!controller.FormationBattleOpeningActive && model.Clock > 0 && replay.battleMusicClip == boss.Music &&
                controller.BossPhaseMusic?.isPlaying == true && replay.phaseOneRandomVoices == 0 && controller.BossPhaseVoice?.isPlaying != true,
                $"{boss.Name}: real combat and {boss.Music} take over without a second phase-one line");
            result.battles++;
        }

        IEnumerator VerifyBossOpeningPause(BossOpeningScenario boss, BossOpeningReplay replay)
        {
            yield return PrepareBossOpeningTrial(boss);
            var model = controller.Model;
            Assert(controller.StartFormationBattleOpening(), $"{boss.Name}: a fresh trial starts the opening again");
            var starts = OpeningActorState(model);
            yield return WaitForStrategyUi(() => IsBossOpening(boss.ArtId) &&
                controller.BossOpeningAudio is { isPlaying: true, timeSamples: > 0 }, $"{boss.Name}: the intro playhead advances before pause");
            var voice = controller.BossOpeningAudio;
            model.Paused = true;
            yield return WaitForStrategyUi(() => !voice.isPlaying, $"{boss.Name}: pause suspends the dedicated opening AudioSource");
            yield return new WaitForSecondsRealtime(.12f);
            var heldTime = controller.FormationOpeningTime;
            var heldCamera = controller.battleCamera.transform.position;
            replay.heldVoiceSample = voice.timeSamples;
            yield return new WaitForSecondsRealtime(.30f);
            Assert(model.Paused && IsBossOpening(boss.ArtId) && controller.FormationOpeningTime == heldTime &&
                controller.battleCamera.transform.position == heldCamera && model.Clock == 0 &&
                starts.SequenceEqual(OpeningActorState(model)) &&
                replay.heldVoiceSample > 0 && voice.timeSamples == replay.heldVoiceSample,
                $"{boss.Name}: pause freezes the opening, camera, battle state and current voice sample");
            yield return Frame("trial-" + boss.Name + "-paused");
            model.Paused = false;
            yield return WaitForStrategyUi(() => IsBossOpening(boss.ArtId) && controller.FormationOpeningTime > heldTime &&
                voice.isPlaying && voice.timeSamples > replay.heldVoiceSample && controller.BossOpeningAudio == voice,
                $"{boss.Name}: resume continues the same voice and opening from the held sample");
            replay.resumedVoiceSample = voice.timeSamples;
        }

        IEnumerator VerifyBossOpeningMute(BossOpeningScenario boss)
        {
            yield return PrepareBossOpeningTrial(boss);
            controller.SetFormationSoundEnabled(false);
            Assert(controller.StartFormationBattleOpening(), $"{boss.Name}: the muted trial can start normally");
            yield return WaitForStrategyUi(() => IsBossOpening(boss.ArtId) && controller.BossOpeningAudio?.mute == true,
                $"{boss.Name}: the sound option mutes the dedicated opening voice");
            yield return WaitForStrategyUi(() => !controller.FormationBattleOpeningActive &&
                controller.BossPhaseMusic is { isPlaying: true, mute: true } music && music.clip?.name == boss.Music,
                $"{boss.Name}: the same sound option applies to the expected combat music after handoff", 5);
            controller.SetFormationSoundEnabled(true);
        }
    }
}
