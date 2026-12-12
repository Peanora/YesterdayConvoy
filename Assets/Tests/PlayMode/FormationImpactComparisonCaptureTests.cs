using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationImpactComparisonCaptureTests
    {
        FormationBattleController controller;

        static void SetExternalDrive(bool active)
        {
            var prop = typeof(FormationBalanceEvidence).GetProperty("Drives", BindingFlags.Static | BindingFlags.Public);
            var setter = prop?.GetSetMethod(true);
            setter?.Invoke(null, new object[] { active });
        }

        [TearDown]
        public void Cleanup()
        {
            SetExternalDrive(false);
            if (controller != null && controller.Model != null)
                controller.Model.Paused = true;
        }

        static object Invoke(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, "Missing method " + name);
            return method.Invoke(target, args);
        }

        [UnityTest]
        public IEnumerator CaptureDeterministicCombatClipWithAudio()
        {
            string outDir = Environment.GetEnvironmentVariable("FORMATION_COMPARE_VIDEO_DIR");
            if (string.IsNullOrEmpty(outDir))
                Assert.Ignore("Set FORMATION_COMPARE_VIDEO_DIR to capture comparison video frames and audio.");
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires GPU D3D11 rendering.");

            Directory.CreateDirectory(outDir);
            string framesDir = Path.Combine(outDir, "frames");
            Directory.CreateDirectory(framesDir);

            var baseTrial = FormationSynergyTrial.All.First(t => t.Trait.Id == "复苏");
            var ctor = typeof(FormationSynergyTrial).GetConstructor(
                BindingFlags.Instance | BindingFlags.NonPublic,
                null,
                new[] { typeof(FormationCampaignRules.DataRecord), typeof(int), typeof(string[]), typeof(string[]), typeof(string), typeof(string), typeof(string) },
                null);
            Assert.That(ctor, Is.Not.Null);
            int node24 = Array.FindIndex(FormationCampaignRules.Nodes, n => n.Id == "2-4");
            var trial = (FormationSynergyTrial)ctor.Invoke(new object[]
            {
                baseTrial.Trait,
                node24,
                new[] { "CARD_B08", "CARD_B25", "CARD_B26", "CARD_M24", "CARD_M13" },
                Array.Empty<string>(),
                "Impact Feel Comparison Capture",
                "impact-compare-capture",
                "打击感对照录屏"
            });

            var startTrial = typeof(FormationShopSession).GetMethod("StartSynergyTrial",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(startTrial, Is.Not.Null);
            startTrial.Invoke(null, new object[] { 20261212, trial });

            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                controller = Object.FindAnyObjectByType<FormationBattleController>();
                if (controller != null && controller.Ready && controller.Model != null) break;
                yield return null;
            }
            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.Ready, Is.True);

            Invoke(controller, "EndFormationBoardUnfold");
            deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (!controller.RosterArtReady && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.RosterArtReady, Is.True);

            // Prevent Update() from double-advancing Model.Clock during frame capture so BEFORE/AFTER are 100% frame-locked
            SetExternalDrive(true);
            controller.StartBattle();
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting));
            // Pause internal live AudioSources during offline deterministic mix
            Invoke(controller, "SetFormationSoundEnabled", false);
            yield return null;

            const int fps = 30;
            const float step = 1f / fps;
            const double leadInSeconds = 2.5;
            const int totalFrames = 360; // 12.0 seconds (t = 2.5s .. 14.5s: clashes -> B25/B26/B08 skills -> kills)

            // Fast-forward initial walk-in to engagement
            while (controller.Model.Clock < leadInSeconds && controller.Model.Phase == FormationPhase.Fighting)
            {
                controller.Model.Advance(step);
                Invoke(controller, "SyncActors");
                Invoke(controller, "TickFormationCamera", step);
            }

            double captureStartClock = controller.Model.Clock;
            var eventLog = new List<string>();
            var audioCueType = typeof(FormationBattleController).GetNestedType("FormationAudioCue", BindingFlags.NonPublic | BindingFlags.Public);
            var cueListType = typeof(List<>).MakeGenericType(audioCueType);
            var collectedCues = Activator.CreateInstance(cueListType);
            var collectMethod = typeof(FormationBattleController).GetMethod("CollectFormationAudio",
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(collectMethod, Is.Not.Null);

            // Re-enable sound flag purely so CollectFormationAudio collects cues accurately while keeping live sources muted
            var soundField = typeof(FormationBattleController).GetField("soundEnabled", BindingFlags.Instance | BindingFlags.NonPublic);

            const int sampleRate = 44100;
            int totalSamples = Mathf.CeilToInt((totalFrames * step + 1.5f) * sampleRate);
            float[] mixL = new float[totalSamples];
            float[] mixR = new float[totalSamples];
            var clipCache = new Dictionary<AudioClip, float[]>();

            var atField = audioCueType.GetField("At", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var clipField = audioCueType.GetField("Clip", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var gainField = audioCueType.GetField("Gain", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            var pitchField = audioCueType.GetField("Pitch", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

            for (int f = 0; f < totalFrames; f++)
            {
                double before = controller.Model.Clock;
                if (controller.Model.Phase == FormationPhase.Fighting || controller.Model.Phase == FormationPhase.Exiting)
                    controller.Model.Advance(step);
                double after = controller.Model.Clock;

                // Log notable hits (kills & major skill bursts) for exact frame inspection
                foreach (var h in controller.Model.Hits)
                {
                    if (h.At > before && h.At <= after && !h.Heal && (h.Killed || (h.Skill && h.Amount >= 180f)))
                        eventLog.Add($"frame={f:0000} t={after:F3}s src={h.SourceArtId} dmg={h.Amount:F0} skill={h.Skill} kill={h.Killed}");
                }

                Invoke(controller, "SyncActors");
                Invoke(controller, "TickFormationCamera", step);

                // Collect deterministic combat audio cues for this exact frame slice
                var clearMethod = cueListType.GetMethod("Clear");
                clearMethod.Invoke(collectedCues, null);
                if (soundField != null) soundField.SetValue(controller, true);
                collectMethod.Invoke(controller, new object[] { before, after, collectedCues, false });
                if (soundField != null) soundField.SetValue(controller, false);

                foreach (var item in (IEnumerable)collectedCues)
                {
                    var clip = (AudioClip)clipField.GetValue(item);
                    if (clip == null) continue;
                    double at = (double)atField.GetValue(item);
                    float gain = (float)gainField.GetValue(item);
                    float pitch = Mathf.Clamp((float)pitchField.GetValue(item), 0.25f, 2.5f);
                    if (!clipCache.TryGetValue(clip, out var samples))
                    {
                        if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
                        samples = new float[clip.samples * clip.channels];
                        if (!clip.GetData(samples, 0)) samples = Array.Empty<float>();
                        clipCache[clip] = samples;
                    }
                    if (samples.Length == 0) continue;
                    int startIdx = Mathf.RoundToInt((float)(at - captureStartClock) * sampleRate);
                    if (startIdx < 0) continue;
                    int ch = Math.Max(1, clip.channels);
                    int srcFrames = clip.samples;
                    float ratio = (clip.frequency / (float)sampleRate) * pitch;
                    int dstLen = Mathf.FloorToInt(srcFrames / ratio);
                    for (int s = 0; s < dstLen; s++)
                    {
                        int outIdx = startIdx + s;
                        if (outIdx >= totalSamples) break;
                        float srcPos = s * ratio;
                        int i0 = Mathf.Clamp((int)srcPos, 0, srcFrames - 1);
                        float l = samples[i0 * ch];
                        float r = ch > 1 ? samples[i0 * ch + 1] : l;
                        mixL[outIdx] += l * gain * 1.45f;
                        mixR[outIdx] += r * gain * 1.45f;
                    }
                }

                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(framesDir, $"frame_{f:0000}.png"));
                yield return null;
            }

            SetExternalDrive(false);
            File.WriteAllLines(Path.Combine(outDir, "events.txt"), eventLog);
            WriteStereoWav(Path.Combine(outDir, "audio.wav"), mixL, mixR, sampleRate, Mathf.RoundToInt(totalFrames * step * sampleRate));
            Assert.That(Directory.GetFiles(framesDir, "frame_*.png").Length, Is.GreaterThanOrEqualTo(totalFrames - 2));
        }

        static void WriteStereoWav(string path, float[] left, float[] right, int sampleRate, int frameCount)
        {
            int count = Math.Min(frameCount, Math.Min(left.Length, right.Length));
            using var fs = new FileStream(path, FileMode.Create, FileAccess.Write);
            using var bw = new BinaryWriter(fs);
            int byteRate = sampleRate * 4;
            int dataBytes = count * 4;
            bw.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            bw.Write(36 + dataBytes);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            bw.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            bw.Write(16);
            bw.Write((short)1);
            bw.Write((short)2);
            bw.Write(sampleRate);
            bw.Write(byteRate);
            bw.Write((short)4);
            bw.Write((short)16);
            bw.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            bw.Write(dataBytes);
            for (int i = 0; i < count; i++)
            {
                float l = (float)Math.Tanh(left[i]);
                float r = (float)Math.Tanh(right[i]);
                bw.Write((short)Mathf.Clamp(Mathf.RoundToInt(l * 32767f), -32768, 32767));
                bw.Write((short)Mathf.Clamp(Mathf.RoundToInt(r * 32767f), -32768, 32767));
            }
        }
    }
}
