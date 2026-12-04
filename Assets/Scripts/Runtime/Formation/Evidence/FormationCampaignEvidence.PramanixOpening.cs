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
        static bool PramanixOpeningRequested => Array.IndexOf(Environment.GetCommandLineArgs(), PramanixOpeningEvidenceFlag) >= 0;

        [Serializable]
        sealed class PramanixOpeningReplay
        {
            public string formalNode, voiceClip, battleMusicClip;
            public double handoffSeconds, engineHandoffSeconds, audioCaptureSeconds;
            public long audioCaptureUtcTicks;
            public int capturedFrames, heldVoiceSample, resumedVoiceSample, phaseOneRandomVoices;
        }

        IEnumerator VerifyPramanixOpening()
        {
            result.scope = "Rendered Windows Player. A seeded formal finale uses fixture wins before the drawn boss. " +
                "The dedicated trial runs at normal speed; subsequent trial checks cover pause and the sound option.";
            var replay = result.pramanixOpening = new PramanixOpeningReplay();
            var run = controller.Campaign;
            yield return WaitForOpeningDelivery();
            yield return ResolveChoices();
            var finale = FormationCampaignRules.Nodes.First(node => node.Kind == "首领" &&
                FormationPlaneBossPlan.Resolve(run.DefenseSeed, node).Boss.ArtId == "D27");
            yield return AdvanceFormalFinaleFixture(finale.Id);
            StageDefenseEvidenceRoster(finale.Plane, false);
            yield return ReadyArt();
            Assert(!controller.Campaign.IsPractice && !controller.Campaign.IsPramanixBossTrial &&
                controller.Model.Defenders.Single().ArtId == "D27", "The formal draw selects the actual Pramanix boss");
            replay.formalNode = finale.Id;
            Assert(controller.StartFormationBattleOpening() && controller.FormationPramanixOpeningActive,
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
            yield return RecordPramanixOpening(replay, nativeStart);
            yield return VerifyPramanixOpeningPause(replay);
            yield return VerifyPramanixOpeningMute();
        }

        IEnumerator RecordPramanixOpening(PramanixOpeningReplay replay, bool nativeStart)
        {
            var model = controller.Model;
            var starts = model.Units.Where(unit => unit.Enabled).Select(unit => unit.Position).ToArray();
            var listener = FindAnyObjectByType<AudioListener>();
            Assert(listener != null, "A live Player listener supplies the opening mix");
            var audioCapture = listener.gameObject.AddComponent<FormationSnowBossAudioEvidence>();
            audioCapture.Begin();
            if (nativeStart) yield return ClickStrategyUi(FormationBattleController.FormationStartRect.center);
            else Assert(controller.StartFormationBattleOpening(), "The production battle-start action accepts the trial roster");
            Assert(controller.FormationPramanixOpeningActive && model.Phase == FormationPhase.Fighting && model.Speed == 1,
                "The production battle start begins the Pramanix opening at the ordinary battle speed");

            bool combatHeld = true, musicHeld = true, voicePlayed = false;
            double openingStart = Time.realtimeSinceStartupAsDouble - controller.FormationOpeningTime;
            string[] timeline = new string[64];
            yield return CaptureInterfaceClip("trial-pramanix-opening", timeline.Length, PramanixOpeningEvidenceFlag,
                continueRecording: () => replay.handoffSeconds == 0 ||
                    Time.realtimeSinceStartupAsDouble - openingStart < replay.handoffSeconds + .65,
                beforeFrame: frame =>
                {
                    bool opening = controller.FormationPramanixOpeningActive;
                    var audio = controller.PramanixOpeningAudio;
                    timeline[frame] = FormattableString.Invariant($"{DateTime.UtcNow.Ticks},{controller.FormationOpeningTime:F6},{opening},{model.Clock:F6}");
                    replay.capturedFrames++;
                    if (opening)
                    {
                        combatHeld &= model.Clock <= .0001 && starts.SequenceEqual(model.Units.Where(unit => unit.Enabled).Select(unit => unit.Position));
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
                }, framesPerSecond: 12);
            File.WriteAllLines(Path.Combine(directory, "trial-pramanix-timeline.csv"),
                new[] { "utc_ticks,opening_seconds,opening_active,battle_seconds" }.Concat(timeline.Take(replay.capturedFrames)));
            replay.audioCaptureUtcTicks = audioCapture.Save(Path.Combine(directory, "trial-pramanix-mix.wav"), out replay.audioCaptureSeconds);
            Destroy(audioCapture);
            replay.phaseOneRandomVoices = controller.BossPhaseVoiceStarts.Count;
            replay.battleMusicClip = controller.BossPhaseMusic?.clip?.name;

            Assert(voicePlayed && !string.IsNullOrEmpty(replay.voiceClip) && replay.audioCaptureUtcTicks > 0 && replay.audioCaptureSeconds >= 3.65,
                "The introductory voice plays on its own source and the listener records it");
            const float expectedHandoff = FormationBattleController.PramanixOpeningDuration;
            Assert(combatHeld && musicHeld && replay.engineHandoffSeconds >= expectedHandoff &&
                replay.engineHandoffSeconds <= expectedHandoff + .25f,
                $"The opening holds actors, battle timer and music through the handoff (engine {replay.engineHandoffSeconds:F3}s; sampled wall time {replay.handoffSeconds:F3}s)");
            Assert(!controller.FormationBattleOpeningActive && model.Clock > 0 && replay.battleMusicClip == "battle" &&
                controller.BossPhaseMusic.isPlaying && replay.phaseOneRandomVoices == 0 && controller.BossPhaseVoice?.isPlaying != true,
                "Combat and battle music start after the opening without repeating a phase-one line");
            result.battles++;
        }

        IEnumerator VerifyPramanixOpeningPause(PramanixOpeningReplay replay)
        {
            controller.SelectPramanixBossTrial();
            yield return ReadyArt();
            yield return WaitForScoutingView(false);
            var model = controller.Model;
            var starts = model.Units.Where(unit => unit.Enabled).Select(unit => unit.Position).ToArray();
            Assert(controller.StartFormationBattleOpening(), "A new trial starts the opening again");
            yield return WaitForStrategyUi(() => controller.FormationPramanixOpeningActive &&
                controller.PramanixOpeningAudio is { isPlaying: true, timeSamples: > 0 }, "The intro playhead advances before pause");
            var voice = controller.PramanixOpeningAudio;
            model.Paused = true;
            yield return WaitForStrategyUi(() => !voice.isPlaying, "Pause suspends the dedicated opening AudioSource");
            yield return new WaitForSecondsRealtime(.12f);
            var heldTime = controller.FormationOpeningTime;
            var heldCamera = controller.battleCamera.transform.position;
            replay.heldVoiceSample = voice.timeSamples;
            yield return new WaitForSecondsRealtime(.30f);
            Assert(model.Paused && controller.FormationPramanixOpeningActive && controller.FormationOpeningTime == heldTime &&
                controller.battleCamera.transform.position == heldCamera && model.Clock == 0 &&
                starts.SequenceEqual(model.Units.Where(unit => unit.Enabled).Select(unit => unit.Position)) &&
                replay.heldVoiceSample > 0 && voice.timeSamples == replay.heldVoiceSample,
                "Pausing freezes the opening, camera, battle state and current voice sample");
            yield return Frame("trial-pramanix-paused");
            model.Paused = false;
            yield return WaitForStrategyUi(() => controller.FormationPramanixOpeningActive && controller.FormationOpeningTime > heldTime &&
                voice.isPlaying && voice.timeSamples > replay.heldVoiceSample, "Resume continues the same voice and opening from the held sample");
            replay.resumedVoiceSample = voice.timeSamples;
        }

        IEnumerator VerifyPramanixOpeningMute()
        {
            controller.SelectPramanixBossTrial();
            yield return ReadyArt();
            yield return WaitForScoutingView(false);
            controller.SetFormationSoundEnabled(false);
            Assert(controller.StartFormationBattleOpening(), "The sound option allows the player to start the opening normally");
            yield return WaitForStrategyUi(() => controller.FormationPramanixOpeningActive &&
                controller.PramanixOpeningAudio?.mute == true, "Turning sound off mutes the dedicated opening voice");
            yield return WaitForStrategyUi(() => !controller.FormationBattleOpeningActive &&
                controller.BossPhaseMusic is { isPlaying: true, mute: true }, "The sound option also applies to battle music at handoff", 5);
        }
    }
}
