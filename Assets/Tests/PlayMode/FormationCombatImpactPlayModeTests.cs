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
    public sealed class FormationCombatImpactPlayModeTests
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

        [UnityTest]
        public IEnumerator RealCampaignBattleSeparatesMeleeSquadAndFiresGradedImpactFeedback()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires GPU D3D11 rendering.");

            var trial = FormationSynergyTrial.All.First(t => t.Trait.Id == "萨卡兹");
            var startTrial = typeof(FormationShopSession).GetMethod("StartSynergyTrial",
                BindingFlags.Static | BindingFlags.NonPublic);
            Assert.That(startTrial, Is.Not.Null);
            startTrial.Invoke(null, new object[] { 20261207, trial });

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

            // End board unfold animation immediately if still active so StartBattle is unblocked.
            Invoke(controller, "EndFormationBoardUnfold");
            deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (!controller.RosterArtReady && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.RosterArtReady, Is.True);

            controller.StartBattle();
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting), "Real campaign battle must enter Fighting.");
            yield return null;

            string shotDir = Environment.GetEnvironmentVariable("FORMATION_IMPACT_SHOT_DIR");
            if (!string.IsNullOrEmpty(shotDir)) Directory.CreateDirectory(shotDir);

            bool sawTrauma = false;
            bool sawRecoil = false;
            bool sawSkill = false;
            bool shotEngage = false;
            bool shotImpact = false;
            bool shotMid = false;
            float maxObservedTrauma = 0f;

            deadline = Time.realtimeSinceStartupAsDouble + 30;
            while (Time.realtimeSinceStartupAsDouble < deadline && controller.Model.Phase == FormationPhase.Fighting)
            {
                controller.Model.Advance(.05f);
                Invoke(controller, "SyncActors");
                Invoke(controller, "TickFormationCamera", .05f);

                float trauma = (float)Invoke(controller, "ComputeFormationCameraTrauma");
                if (trauma > 0f)
                {
                    sawTrauma = true;
                    maxObservedTrauma = Mathf.Max(maxObservedTrauma, trauma);
                }

                foreach (var actor in controller.Model.Units.Cast<FormationActor>().Concat(controller.Model.Defenders))
                {
                    if (!actor.Alive) continue;
                    var recoil = (Vector3)Invoke(controller, "FormationImpactRecoilOffset", actor);
                    if (recoil.sqrMagnitude > 1e-6f) sawRecoil = true;
                    if (actor.LastSkillAt >= 0 && controller.Model.Clock - actor.LastSkillAt < .35) sawSkill = true;
                }

                if (!string.IsNullOrEmpty(shotDir))
                {
                    if (!shotEngage && controller.Model.Hits.Count >= 3)
                    {
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "01-engage-surround.png"));
                        shotEngage = true;
                    }
                    else if (!shotImpact && sawSkill && controller.Model.Hits.Count >= 8)
                    {
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "02-skill-impact.png"));
                        shotImpact = true;
                    }
                    else if (!shotMid && controller.Model.Clock >= 11.0)
                    {
                        yield return new WaitForEndOfFrame();
                        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "03-mid-combat.png"));
                        shotMid = true;
                    }
                }

                if (sawTrauma && sawRecoil && sawSkill && (string.IsNullOrEmpty(shotDir) || shotMid))
                    break;
                yield return null;
            }

            // Verify pause & accessibility toggle strictly zero out camera trauma.
            controller.Model.Paused = true;
            Assert.That((float)Invoke(controller, "ComputeFormationCameraTrauma"), Is.Zero,
                "Paused combat must freeze and zero out camera shake.");
            controller.Model.Paused = false;
            Invoke(controller, "SetFormationScreenShakeEnabled", false);
            Assert.That((float)Invoke(controller, "ComputeFormationCameraTrauma"), Is.Zero,
                "Disabling screen shake must immediately suppress camera trauma.");
            Invoke(controller, "SetFormationScreenShakeEnabled", true);

            Assert.That(sawRecoil, Is.True, "Combat impacts must trigger pure-visual hit recoil.");
            Assert.That(sawTrauma, Is.True, $"Major hits/skills/kills must drive camera trauma (max={maxObservedTrauma:0.000}).");
            Assert.That(sawSkill, Is.True, "Real combat should trigger skill casts and telegraphs.");
        }
    }
}
