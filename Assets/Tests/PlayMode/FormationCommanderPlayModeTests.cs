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
    public sealed class FormationCommanderPlayModeTests
    {
        const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        FormationBattleController controller;

        [TearDown]
        public void Cleanup()
        {
            if (controller != null && controller.Model != null)
                controller.Model.Paused = true;
            var currentProp = typeof(FormationShopSession).GetProperty("Current", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            currentProp?.SetValue(null, null);
        }

        static T ReadProp<T>(object target, string name)
        {
            var prop = target.GetType().GetProperty(name, AnyInstance);
            Assert.That(prop, Is.Not.Null, "Missing property " + name);
            return (T)prop.GetValue(target);
        }

        static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, AnyInstance);
            Assert.That(field, Is.Not.Null, "Missing field " + name);
            field.SetValue(target, value);
        }

        static object Invoke(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, AnyInstance);
            Assert.That(method, Is.Not.Null, "Missing method " + name);
            return method.Invoke(target, args);
        }

        [UnityTest]
        public IEnumerator CommanderStartPageAndSilverWolfBattleHudRenderAndCastCleanly()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires GPU D3D11 rendering.");

            string shotDir = Environment.GetEnvironmentVariable("FORMATION_COMMANDER_SHOT_DIR");
            if (!string.IsNullOrEmpty(shotDir)) Directory.CreateDirectory(shotDir);

            // Launch 2-1 practice battle with Silver Wolf LV.999 so Tier III [Q]/[E] are active immediately
            int node = Array.FindIndex(FormationCampaignRules.Nodes, entry => entry.Id == "2-1");
            var startPractice = typeof(FormationShopSession).GetMethod("StartPractice", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(startPractice, Is.Not.Null);
            var session = (FormationShopSession)startPractice.Invoke(null, new object[] { 20261208, node });
            session.Run.SetCommander(FormationCommanderId.SilverWolf999);
            var completeOpening = typeof(FormationCampaignRun).GetMethod("CompleteOpeningDelivery", AnyInstance);
            if (session.Run.OpeningRewardsPending) completeOpening?.Invoke(session.Run, null);
            while (session.Run.HasBlockingChoice)
                session.Run.Choose(0);
            if (session.Shop.Bench.Count == 0)
            {
                session.Shop.AddGold(40);
                session.Shop.Refresh(true);
                for (int i = 0; i < session.Shop.Offers.Count && session.Shop.Bench.Count < 3; i++)
                    session.Purchase(i);
            }
            int deployRow = 2;
            foreach (var piece in session.Shop.Bench.Take(2).ToArray())
            {
                session.TryDeploy(piece.Instance, new Vector2Int(8, deployRow));
                deployRow += 2;
            }

            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            controller = Object.FindAnyObjectByType<FormationBattleController>();
            Assert.That(controller, Is.Not.Null);

            float waited = 0f;
            while (!controller.Ready && waited < 25f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(controller.Ready, Is.True, "FormationBattleController should finish loading");

            // Skip board unfold
            Invoke(controller, "EndFormationBoardUnfold");
            yield return new WaitForEndOfFrame();

            // 1. Verify Start Page 「执棋者」 view renders Silver Wolf LV.999 cleanly
            // Preview this commander without overwriting the editor user's saved selection.
            SetField(controller, "selectedStartCommander", FormationCommanderId.SilverWolf999);
            SetField(controller, "commanderStartInitialized", true);
            Assert.That(ReadProp<FormationCommanderId>(controller, "SelectedStartCommander"),
                Is.EqualTo(FormationCommanderId.SilverWolf999));
            var startPageEnum = typeof(FormationBattleController).GetNestedType("FormationStartPage", BindingFlags.NonPublic);
            Assert.That(startPageEnum, Is.Not.Null);
            SetField(controller, "formationStartPage", Enum.Parse(startPageEnum, "Commander"));
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "01-start-commander-sw999.png"));
            yield return new WaitForEndOfFrame();

            // Close start overlay and enter battle
            SetField(controller, "formationStartPage", Enum.Parse(startPageEnum, "Closed"));
            yield return null;

            Assert.That(controller.Model.HasCommander, Is.True);
            Assert.That(controller.Model.CommanderId, Is.EqualTo(FormationCommanderId.SilverWolf999));

            // Ensure battle starts cleanly
            controller.StartBattle();
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting));

            // Advance 1.5s, top up energy with overflow, enter [Q] 0.35x aiming mode
            controller.Model.Advance(1.5f);
            Invoke(controller.Model, "GainCommanderEnergy", 100f);
            Assert.That(controller.Model.CommanderEnergy, Is.EqualTo(100f).Within(0.01f));
            Assert.That(controller.Model.CommanderOverflow, Is.GreaterThan(0f));

            Invoke(controller, "ToggleCommanderAim", 1);
            Assert.That(ReadProp<bool>(controller, "CommanderAimingActive"), Is.True);
            Assert.That(ReadProp<float>(controller, "CommanderSimulationTimeScale"), Is.EqualTo(0.35f).Within(0.001f));
            SetField(controller, "commanderAimBoardValid", true);
            SetField(controller, "commanderAimBoardCell", controller.Model.Defenders.First(d => d.Alive).Position);

            yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "02-battle-sw999-aim.png"));
            yield return new WaitForEndOfFrame();

            // Cast [Q] then refill and trigger [E] God Mode ON! Cut-in
            var defTarget = controller.Model.Defenders.First(d => d.Alive);
            Assert.That(controller.Model.TryCastCommanderQ(defTarget.Position), Is.True);
            Assert.That(controller.Model.CommanderDamageDone, Is.GreaterThan(0f));

            Invoke(controller.Model, "GainCommanderEnergy", 100f);
            Assert.That(controller.Model.TryCastCommanderE(defTarget.Position), Is.True);
            controller.Model.Advance(0.25f);
            Assert.That(controller.Model.CommanderLastCutinTitle, Is.EqualTo("神仙模式 ON！"));

            yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "03-battle-sw999-cutin.png"));
            yield return new WaitForEndOfFrame();

            // Verify ranking row includes Commander
            var rows = (ApprovedShopWidgets.RankingRow[])Invoke(controller, "FormationDamageRankingRows");
            Assert.That(rows.Any(r => r.Name == "执棋者 · 银狼 LV.999" && r.Damage > 0f), Is.True);
        }
    }
}
