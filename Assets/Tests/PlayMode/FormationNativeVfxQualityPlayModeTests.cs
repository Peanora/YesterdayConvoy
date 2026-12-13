using System;
using System.Collections;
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
    public sealed class FormationNativeVfxQualityPlayModeTests
    {
        FormationBattleController controller;

        [TearDown]
        public void Cleanup()
        {
            if (controller != null && controller.Model != null)
                controller.Model.Paused = true;
        }

        static object Invoke(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(method, Is.Not.Null, "Missing method " + name);
            return method.Invoke(target, args);
        }

        static T GetProp<T>(object target, string name)
        {
            var prop = target.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(prop, Is.Not.Null, "Missing property " + name);
            return (T)prop.GetValue(target);
        }

        [Serializable] sealed class EffectKey { public string key = null; }
        [Serializable] sealed class DefenderCatalog { public EffectKey[] effects = null; }

        [UnityTest, Timeout(180000)]
        public IEnumerator AllDefenderEffectsLoadWithoutDetachedScriptReferences()
        {
            var text = Resources.Load<TextAsset>("NativeDefenders/Catalog");
            Assert.That(text, Is.Not.Null);
            var keys = JsonUtility.FromJson<DefenderCatalog>(text.text).effects.Select(e => e.key).ToArray();
            Resources.UnloadAsset(text);
            Assert.That(keys.Distinct().Count(), Is.GreaterThanOrEqualTo(187));
            Assert.That(keys, Does.Contain("defender/D21/whitw2_skill_03_buff_start"));
            var catalog = typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.OriginalNativeFxCatalog", true);
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            var prepare = catalog.GetMethod("Prepare", flags);
            var get = catalog.GetMethod("TryPrepared", flags);
            yield return (IEnumerator)prepare.Invoke(null, new object[] { keys });
            foreach (string key in keys)
            {
                var args = new object[] { key, null, null };
                Assert.That(get.Invoke(null, args), Is.True, key);
                var prefab = args[2] as GameObject;
                Assert.That(prefab != null, Is.True, key);
                Assert.That(prefab.GetComponentsInChildren<Component>(true).Any(c => c == null), Is.False, key);
            }
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PrototypesB08B25B26RenderNativeUnityParticlesWithSelectiveBloomAndDimming()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires GPU D3D11 rendering.");

            // The catalog test checks every defender prefab. Check actual playback here.
            int errorLogs = 0;
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (type is LogType.Error or LogType.Exception or LogType.Assert) errorLogs++;
            }
            Application.logMessageReceived += OnLog;
            try
            {
                var baseTrial = FormationSynergyTrial.All.First(t => t.Trait.Id == "复苏");
                var ctor = typeof(FormationSynergyTrial).GetConstructor(
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(FormationCampaignRules.DataRecord), typeof(int), typeof(string[]), typeof(string[]), typeof(string), typeof(string), typeof(string) },
                    null);
                Assert.That(ctor, Is.Not.Null);
                int node24 = Array.FindIndex(FormationCampaignRules.Nodes, n => n.Id == "2-4");
                var protoTrial = (FormationSynergyTrial)ctor.Invoke(new object[]
                {
                    baseTrial.Trait,
                    node24,
                    new[] { "CARD_B08", "CARD_B25", "CARD_B26", "CARD_M24", "CARD_M17" },
                    Array.Empty<string>(),
                    "Native VFX Prototype Verification: B08 + B25 + B26 + M24 + M17",
                    "vfx-proto-verify",
                    "原生特效样板验证"
                });

                var startTrial = typeof(FormationShopSession).GetMethod("StartSynergyTrial",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(startTrial, Is.Not.Null);
                startTrial.Invoke(null, new object[] { 20261212, protoTrial });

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

                var prepPost = controller.battleCamera.GetComponent<FormationCombatPostProcess>();
                if (prepPost != null)
                    Assert.That(GetProp<float>(prepPost, "ActiveWeight"), Is.LessThan(0.01f),
                        "Preparation view must keep combat post-process inactive.");

                controller.StartBattle();
                Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting));
                yield return null;

                string shotDir = Environment.GetEnvironmentVariable("FORMATION_VFX_SHOT_DIR");
                if (!string.IsNullOrEmpty(shotDir)) Directory.CreateDirectory(shotDir);

                int maxNativeVisible = 0;
                float minObservedFov = 40f;
                bool sawPostProcessActive = false;
                bool sawDimSpotlight = false;
                bool sawB08Skill = false;
                bool sawB25Skill = false;
                bool sawB26Skill = false;
                bool shotB08 = false;
                bool shotB25Compare = false;
                bool shotB26 = false;

                bool HasActiveSkill(string artId, double padAfterContact)
                {
                    double now = controller.Model.Clock;
                    return controller.Model.PresentationActions.Any(a =>
                        !a.Cancelled && a.Skill &&
                        now >= a.At + 0.15 && now <= Math.Max(a.EndAt, a.ContactAt) + padAfterContact &&
                        controller.Model.Units.Any(u => u.Id == a.ActorId && u.ArtId == artId));
                }

                deadline = Time.realtimeSinceStartupAsDouble + 60;
                while (Time.realtimeSinceStartupAsDouble < deadline && controller.Model.Phase == FormationPhase.Fighting)
                {
                    controller.Model.Advance(.05f);
                    Invoke(controller, "SyncActors");
                    Invoke(controller, "TickFormationCamera", .05f);

                    int nativeVisible = GetProp<int>(controller, "FormationAttackerNativeVisibleCount");
                    if (nativeVisible > maxNativeVisible) maxNativeVisible = nativeVisible;

                    var postProcess = controller.battleCamera.GetComponent<FormationCombatPostProcess>();
                    Assert.That(postProcess, Is.Not.Null);
                    Assert.That((float)Invoke(controller, "ComputeFormationCameraTrauma"), Is.Zero,
                        "Screen shake must remain strictly disabled.");
                    minObservedFov = Mathf.Min(minObservedFov, controller.battleCamera.fieldOfView);
                    Assert.That(controller.battleCamera.allowHDR, Is.False,
                        "Camera must stay in Gamma LDR to prevent signed-half-float artifacts on ported GLES3 shaders.");
                    if (GetProp<float>(postProcess, "ActiveWeight") > 0.9f && GetProp<bool>(postProcess, "IsPipelineReady"))
                        sawPostProcessActive = true;
                    if (GetProp<float>(postProcess, "DimAmount") > 0.01f)
                        sawDimSpotlight = true;

                    bool b08Now = HasActiveSkill("B08", 0.55);
                    bool b25Now = HasActiveSkill("B25", 0.35);
                    bool b26Now = HasActiveSkill("B26", 0.55);
                    if (b08Now) sawB08Skill = true;
                    if (b25Now) sawB25Skill = true;
                    if (b26Now) sawB26Skill = true;

                    if (!string.IsNullOrEmpty(shotDir))
                    {
                        if (!shotB25Compare && b25Now && controller.Model.Hits.Count >= 5)
                        {
                            // Capture Bloom ON then Bloom OFF on the exact same frozen frame without pause HUD banner
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "02-b25-valerio-bloom-on.png"));
                            yield return null;

                            Invoke(controller, "SetFormationBloomEnabled", false);
                            Invoke(controller, "SyncActors");
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "03-b25-valerio-bloom-off.png"));
                            yield return null;

                            Invoke(controller, "SetFormationBloomEnabled", true);
                            Invoke(controller, "SyncActors");
                            shotB25Compare = true;
                        }
                        else if (!shotB08 && b08Now)
                        {
                            // Advance slightly closer to B08 molten contact peak
                            for (int s = 0; s < 6 && controller.Model.Phase == FormationPhase.Fighting; s++)
                            {
                                controller.Model.Advance(.05f);
                                Invoke(controller, "SyncActors");
                                Invoke(controller, "TickFormationCamera", .05f);
                            }
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "01-b08-molten-ultimate.png"));
                            shotB08 = true;
                        }
                        else if (!shotB26 && b26Now)
                        {
                            for (int s = 0; s < 5 && controller.Model.Phase == FormationPhase.Fighting; s++)
                            {
                                controller.Model.Advance(.05f);
                                Invoke(controller, "SyncActors");
                                Invoke(controller, "TickFormationCamera", .05f);
                            }
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "04-b26-yi-ink-beams.png"));
                            shotB26 = true;
                        }
                    }

                    if (maxNativeVisible > 0 && sawPostProcessActive && sawDimSpotlight &&
                        sawB08Skill && sawB25Skill && sawB26Skill &&
                        (string.IsNullOrEmpty(shotDir) || (shotB08 && shotB25Compare && shotB26)))
                        break;
                    yield return null;
                }

                Assert.That(maxNativeVisible, Is.GreaterThan(0),
                    "B08/B25/B26 must render live native Unity ParticleSystem/Mesh renderers in battle.");
                Assert.That(sawPostProcessActive, Is.True, "Combat selective bloom post-process must activate during battle.");
                Assert.That(sawDimSpotlight, Is.True, "Flagship 4/5-cost skill casts must drive smooth battlefield dimming.");
                Assert.That(minObservedFov, Is.LessThan(39.4f), "Flagship 4/5-cost skill casts must smoothly zoom camera FOV without screen shake.");
                Assert.That(sawB08Skill && sawB25Skill && sawB26Skill, Is.True,
                    "All three prototype carries must cast their native skills.");
                Assert.That(errorLogs, Is.Zero, "Must produce zero Error/Exception logs during native VFX playback.");
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        }

        [UnityTest]
        public IEnumerator AllTierUpgradedMonstersRenderLiveNativeVfxWithZeroErrors()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires GPU D3D11 rendering.");

            int errorLogs = 0;
            string firstError = null;
            void OnLog(string condition, string stackTrace, LogType type)
            {
                if (type is LogType.Error or LogType.Exception or LogType.Assert)
                {
                    errorLogs++;
                    firstError ??= condition + "\n" + stackTrace;
                }
            }
            Application.logMessageReceived += OnLog;
            try
            {
                var baseTrial = FormationSynergyTrial.All.First(t => t.Trait.Id == "复苏");
                var ctor = typeof(FormationSynergyTrial).GetConstructor(
                    BindingFlags.Instance | BindingFlags.NonPublic,
                    null,
                    new[] { typeof(FormationCampaignRules.DataRecord), typeof(int), typeof(string[]), typeof(string[]), typeof(string), typeof(string), typeof(string) },
                    null);
                Assert.That(ctor, Is.Not.Null);
                int node24 = Array.FindIndex(FormationCampaignRules.Nodes, n => n.Id == "2-4");
                var allTierTrial = (FormationSynergyTrial)ctor.Invoke(new object[]
                {
                    baseTrial.Trait,
                    node24,
                    new[] { "CARD_B11", "CARD_TALULAH_TRIAL", "CARD_B04", "CARD_M14", "CARD_M31", "CARD_M12" },
                    Array.Empty<string>(),
                    "All-50 Native VFX Verification: B11 + TAL + B04 + M14 + M31 + M12",
                    "vfx-all50-verify",
                    "全怪物原版特效验证"
                });

                var startTrial = typeof(FormationShopSession).GetMethod("StartSynergyTrial",
                    BindingFlags.Static | BindingFlags.NonPublic);
                Assert.That(startTrial, Is.Not.Null);
                startTrial.Invoke(null, new object[] { 20261213, allTierTrial });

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

                controller.StartBattle();
                Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting));
                yield return null;

                string shotDir = Environment.GetEnvironmentVariable("FORMATION_VFX_SHOT_DIR");
                if (!string.IsNullOrEmpty(shotDir)) Directory.CreateDirectory(shotDir);

                int maxNativeVisible = 0;
                bool sawSkillCast = false;
                bool shotEarly = false;
                bool shotClimax = false;
                bool shotLate = false;
                double firstClimaxAt = -1;

                bool HasAnyMonsterSkill(double pad)
                {
                    double now = controller.Model.Clock;
                    return controller.Model.PresentationActions.Any(a =>
                        !a.Cancelled && a.Skill &&
                        now >= a.At + 0.12 && now <= Math.Max(a.EndAt, a.ContactAt) + pad &&
                        controller.Model.Units.Any(u => u.Id == a.ActorId));
                }

                deadline = Time.realtimeSinceStartupAsDouble + 75;
                while (Time.realtimeSinceStartupAsDouble < deadline && controller.Model.Phase == FormationPhase.Fighting)
                {
                    controller.Model.Advance(.05f);
                    Invoke(controller, "SyncActors");
                    Invoke(controller, "TickFormationCamera", .05f);

                    int nativeVisible = GetProp<int>(controller, "FormationAttackerNativeVisibleCount");
                    if (nativeVisible > maxNativeVisible) maxNativeVisible = nativeVisible;
                    bool skillNow = HasAnyMonsterSkill(0.45);
                    if (skillNow) sawSkillCast = true;

                    if (!string.IsNullOrEmpty(shotDir))
                    {
                        if (!shotEarly && controller.Model.Clock >= 9.5 && controller.Model.Hits.Count >= 4 && nativeVisible >= 4)
                        {
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "05-all50-early-combat.png"));
                            shotEarly = true;
                        }
                        else if (!shotClimax && skillNow && controller.Model.Clock >= 11.5 && nativeVisible >= 10)
                        {
                            for (int s = 0; s < 4 && controller.Model.Phase == FormationPhase.Fighting; s++)
                            {
                                controller.Model.Advance(.05f);
                                Invoke(controller, "SyncActors");
                                Invoke(controller, "TickFormationCamera", .05f);
                            }
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "06-all50-boss-ultimates.png"));
                            shotClimax = true;
                            firstClimaxAt = controller.Model.Clock;
                        }
                        else if (shotClimax && !shotLate && skillNow && controller.Model.Clock >= firstClimaxAt + 2.4 && nativeVisible >= 10)
                        {
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "07-all50-second-climax.png"));
                            shotLate = true;
                        }
                    }

                    if (controller.Model.Clock >= 28.0 || (sawSkillCast && maxNativeVisible >= 10 && (string.IsNullOrEmpty(shotDir) || (shotEarly && shotClimax && shotLate))))
                        break;
                    yield return null;
                }

                Assert.That(maxNativeVisible, Is.GreaterThan(0), "Upgraded 2-5 cost lineup must render live native Unity VFX.");
                Assert.That(sawSkillCast, Is.True, "Upgraded 2-5 cost lineup must cast real native skills during live battle.");
                Assert.That(errorLogs, Is.Zero, "Must produce zero Error/Exception logs across upgraded 2-5 cost lineup: " + firstError);
            }
            finally
            {
                Application.logMessageReceived -= OnLog;
            }
        }
    }
}
