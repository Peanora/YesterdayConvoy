using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationCampaignEvidence
    {
        const string PopulationUpgradeFlag = "-formationPopulationUpgradeSmokeTest";
        const string PopulationUpgradeClip = "population-upgrade-normal-speed";
        const string PopulationUpgradeAudio = "population-upgrade-listener.wav";
        static bool PopulationUpgradeRequested => Array.IndexOf(Environment.GetCommandLineArgs(), PopulationUpgradeFlag) >= 0;

        [Serializable]
        sealed class PopulationUpgradeReplay
        {
            public int framesPerSecond = 24, goldBeforeFixture, audioSampleRate;
            public string framesDirectory = PopulationUpgradeClip, listenerWave = PopulationUpgradeAudio;
            public string purchaseInput, levelInput, rejectedInput;
            public long audioFirstBlockUtcTicks;
            public double audioSeconds, audioOffsetSeconds;
            public double purchaseAt = -1, levelPurchaseAt = -1, levelCueAt = -1, sweepAt = -1, arrowAt = -1, settledAt = -1;
            public List<long> frameUtcTicks = new List<long>();
        }

        IEnumerator VerifyPopulationUpgrade()
        {
            result.scope = "Default Windows Player campaign preparation at ordinary speed. Opening grants and choices follow the normal flow. " +
                "The fixture restores the wallet to 8 gold after choices. XP uses the foreground Windows mouse when available. " +
                "Each transaction reports its input path. Screenshots and listener PCM come from the same playthrough.";
            yield return WaitForOpeningDelivery();
            yield return ResolveChoices();
            DeployOpeningRecruits();
            yield return Market(false);
            yield return WaitForScoutingView(false);
            yield return ReadyArt();
            yield return WaitForStrategyUi(() => controller.CanEditFormationView && !controller.FormationDecisionVisible,
                "The ordinary preparation view is ready for XP input");

            var shop = controller.Shop;
            var replay = result.populationUpgrade = new PopulationUpgradeReplay { goldBeforeFixture = shop.Gold };
            result.node = controller.Campaign.CurrentNode.Id;
            if (shop.Gold != 8) shop.AddGold(8 - shop.Gold);
            Assert(shop.Gold == 8 && shop.Level == 3 && shop.XP == 0 && shop.PopulationCap == 3 &&
                controller.Model.EnabledCount == 3, "Start with three deployed recruits at 3/3 and enough gold for exactly two XP purchases");

            var tile = controller.maps.ActiveMap.GetComponentsInChildren<MeshRenderer>().Single(renderer => renderer.name == "Tile 04,05");
            var paint = new MaterialPropertyBlock();
            tile.GetPropertyBlock(paint);
            Assert(PopulationGlyphsMatch(paint, "_PopulationPaintGlyphs", 3), "The authored tile carries the original 3/3 floor paint");
            var listener = FindObjectsByType<AudioListener>(FindObjectsSortMode.None).SingleOrDefault(item => item.isActiveAndEnabled);
            Assert(listener != null, "The Player has one active listener for actual mix capture");
            var audio = listener.gameObject.AddComponent<FormationSnowBossAudioEvidence>();
            audio.Begin();
            replay.audioSampleRate = AudioSettings.outputSampleRate;

            double videoStart = 0;
            bool ordinaryPaintClear = true, sawOldAndNew = false, rejectPaintClear = true, observingRejection = false;
            AudioSource purchaseCue = null, levelCue = null;
            void ObserveFrame(int frame)
            {
                double now = Time.realtimeSinceStartupAsDouble;
                if (frame == 0) videoStart = now;
                replay.frameUtcTicks.Add(DateTime.UtcNow.Ticks);
                double at = now - videoStart;
                tile.GetPropertyBlock(paint);
                var old = paint.GetVector("_PopulationPaintOldRect");
                var sweep = paint.GetVector("_PopulationPaintSweep");
                var arrow = paint.GetVector("_PopulationPaintArrow");
                bool transient = old.z > 0 || sweep != Vector4.zero || arrow != Vector4.zero;
                purchaseCue ??= PopulationExperienceSource("formation-experience-purchase");
                levelCue ??= PopulationExperienceSource("formation-experience-level");
                if (shop.Gold == 4)
                {
                    if (replay.purchaseAt < 0) replay.purchaseAt = at;
                    ordinaryPaintClear &= !transient && levelCue == null;
                }
                if (shop.Gold != 0) return;

                if (replay.levelPurchaseAt < 0) replay.levelPurchaseAt = at;
                if (replay.levelCueAt < 0 && levelCue != null) replay.levelCueAt = at;
                if (replay.sweepAt < 0 && sweep.y > .001f) replay.sweepAt = at;
                if (replay.arrowAt < 0 && arrow.z > 0 && arrow.w > 0) replay.arrowAt = at;
                if (old.z > 0 && !sawOldAndNew)
                    sawOldAndNew = PopulationGlyphsMatch(paint, "_PopulationPaintOldGlyphs", 3) &&
                        PopulationGlyphsMatch(paint, "_PopulationPaintGlyphs", 4);
                if (replay.settledAt < 0 && replay.arrowAt >= 0 && !transient) replay.settledAt = at;
                if (observingRejection)
                    rejectPaintClear &= !transient && (purchaseCue == null || !purchaseCue.isPlaying) &&
                        (levelCue == null || !levelCue.isPlaying);
            }

            var clip = StartCoroutine(CaptureInterfaceClip(PopulationUpgradeClip, 108, PopulationUpgradeFlag,
                beforeFrame: ObserveFrame));
            yield return new WaitForSecondsRealtime(.55f);
            yield return BuyPopulationExperienceForEvidence(true, input => replay.purchaseInput = input);
            yield return WaitForStrategyUi(() => shop.Gold == 4, "First XP purchase charges four gold");
            yield return new WaitForSecondsRealtime(.60f);
            Assert(shop.Level == 3 && shop.XP == 4 && shop.PopulationCap == 3 && shop.Gold == 4 &&
                replay.purchaseAt >= 0 && purchaseCue != null && ordinaryPaintClear &&
                PopulationGlyphsMatch(paint, "_PopulationPaintGlyphs", 3),
                "Ordinary purchase pays four gold, adds four XP and plays its cue without level or floor effects");

            yield return BuyPopulationExperienceForEvidence(true, input => replay.levelInput = input);
            yield return WaitForStrategyUi(() => shop.Gold == 0, "Second XP purchase charges the remaining four gold");
            yield return new WaitForSecondsRealtime(1.62f);
            Assert(shop.Level == 4 && shop.XP == 2 && shop.PopulationCap == 4 && controller.Model.EnabledCount == 3,
                "The real level-up leaves two carryover XP and raises the cap without changing the roster");
            double cueDelay = replay.levelCueAt - replay.levelPurchaseAt;
            double sweepDelay = replay.sweepAt - replay.levelPurchaseAt;
            double arrowDelay = replay.arrowAt - replay.levelPurchaseAt;
            Assert(sawOldAndNew && cueDelay is >= .24 and <= .46 && sweepDelay is >= .29 and <= .51 &&
                arrowDelay is >= .61 and <= .83 && replay.levelCueAt <= replay.sweepAt && replay.sweepAt < replay.arrowAt,
                "Level audio, cyan sweep and rising arrow follow their 0.31s, 0.36s and 0.68s beats within capture tolerance");
            Assert(replay.settledAt > replay.arrowAt && PopulationGlyphsMatch(paint, "_PopulationPaintGlyphs", 4),
                "The effects clear back to plain 3/4 floor paint after the arrow settles");

            observingRejection = true;
            yield return BuyPopulationExperienceForEvidence(false, input => replay.rejectedInput = input);
            yield return clip;
            Assert(shop.Gold == 0 && shop.XP == 2 && shop.Level == 4 && rejectPaintClear && replay.frameUtcTicks.Count == 108,
                "The third attempt with no gold stays inert through the recorded tail");
            replay.audioFirstBlockUtcTicks = audio.Save(Path.Combine(directory, PopulationUpgradeAudio), out replay.audioSeconds);
            Destroy(audio);
            Assert(replay.audioFirstBlockUtcTicks > 0 && replay.audioSeconds >= 4, "The playthrough records PCM from the live listener");
            replay.audioOffsetSeconds = (replay.audioFirstBlockUtcTicks - replay.frameUtcTicks[0]) / (double)TimeSpan.TicksPerSecond;
        }

        IEnumerator BuyPopulationExperienceForEvidence(bool expectedSuccess, Action<string> recordInput)
        {
            if (Application.platform == RuntimePlatform.WindowsPlayer && StrategyUiWindow() != IntPtr.Zero)
            {
                recordInput("foreground Windows mouse");
                yield return ClickStrategyUi(FormationBattleController.FormationExperienceRect.center);
            }
            else
            {
                recordInput("production controller command because the Player is not foreground");
                Assert(controller.BuyExperience().Success == expectedSuccess, "Controller XP fallback returns the expected outcome");
            }
        }

        AudioSource PopulationExperienceSource(string clipName) =>
            controller.GetComponents<AudioSource>().FirstOrDefault(source => source.clip != null && source.clip.name == clipName);

        static bool PopulationGlyphsMatch(MaterialPropertyBlock paint, string property, int cap)
        {
            var glyphs = paint.GetFloatArray(property);
            return glyphs != null && glyphs.Length >= 4 && glyphs[0] == 11 && glyphs[1] == 3 && glyphs[2] == 10 && glyphs[3] == cap;
        }
    }
}
