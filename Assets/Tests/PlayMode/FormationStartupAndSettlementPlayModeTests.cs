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
    public sealed class FormationStartupAndSettlementPlayModeTests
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

        static object Invoke(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, AnyInstance);
            Assert.That(method, Is.Not.Null, "Missing method " + name);
            return method.Invoke(target, args);
        }

        static void SetField(object target, string name, object value)
        {
            var field = target.GetType().GetField(name, AnyInstance);
            Assert.That(field, Is.Not.Null, "Missing field " + name);
            field.SetValue(target, value);
        }

        [UnityTest]
        public IEnumerator StartupLoadingShowsReadableProgressAndVictorySettlementStagesCleanly()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires GPU D3D11 rendering.");

            string shotDir = Environment.GetEnvironmentVariable("FORMATION_UI_POLISH_SHOT_DIR");
            if (!string.IsNullOrEmpty(shotDir)) Directory.CreateDirectory(shotDir);

            // Start a formal campaign session directly so FormationBattle enters the startup loading screen immediately.
            var startChallenge = typeof(FormationShopSession).GetMethod("StartChallenge",
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.That(startChallenge, Is.Not.Null);
            startChallenge.Invoke(null, new object[] { 20261207, FormationDifficultyProgress.Load(), 1 });

            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);

            bool capturedLoadingShot = false;
            float lastProgress = 0f;
            bool sawMidProgress = false;
            double deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                controller = Object.FindAnyObjectByType<FormationBattleController>();
                if (controller != null)
                {
                    float progress = ReadProp<float>(controller, "StartupLoadingProgress");
                    string detail = ReadProp<string>(controller, "StartupLoadingDetail") ?? "";
                    Assert.That(progress, Is.GreaterThanOrEqualTo(lastProgress - .0001f),
                        "Loading progress must advance monotonically.");
                    lastProgress = progress;

                    Assert.That(detail, Does.Not.Contain("准备原有动作  "),
                        "Loading status must not expose raw internal art IDs.");
                    if (!controller.Ready && progress >= .25f)
                    {
                        sawMidProgress = true;
                        if (!capturedLoadingShot && !string.IsNullOrEmpty(shotDir) && progress >= .48f)
                        {
                            yield return new WaitForEndOfFrame();
                            ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "01-startup-loading.png"));
                            capturedLoadingShot = true;
                        }
                    }
                    if (controller.Ready && controller.Model != null) break;
                }
                yield return null;
            }

            Assert.That(controller, Is.Not.Null);
            Assert.That(controller.Ready, Is.True);
            Assert.That(ReadProp<float>(controller, "StartupLoadingProgress"), Is.EqualTo(1f).Within(.001f));
            Assert.That(sawMidProgress, Is.True, "Startup loading should report intermediate progress steps.");

            // Finish board unfold and opening delivery/preplan so we can fight real 1-1.
            Invoke(controller, "EndFormationBoardUnfold");
            if (controller.Campaign.OpeningRewardsPending)
            {
                Invoke(controller.Session, "CompleteOpeningDelivery");
                Invoke(controller, "RefreshCampaignPreparation");
            }
            if (controller.Campaign.Choices.Count > 0)
                controller.ChooseCampaignOption(0);
            if (ReadProp<int>(controller.Campaign, "SupplyPicksRemaining") > 0)
                controller.ChooseCampaignOption(0);
            int seat = 0;
            foreach (var piece in controller.Shop.Bench.ToArray())
            {
                if (controller.Session.Seats.InLineup(piece.Instance)) continue;
                while (seat < controller.Shop.PopulationCap && !controller.Session.Move(piece.Instance, true, seat).Success)
                    seat++;
                seat++;
            }
            Invoke(controller, "RefreshCampaignPreparation");
            deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (!controller.RosterArtReady && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.RosterArtReady, Is.True);

            // Start 1-1 battle and simulate to a genuine Blue Gate victory.
            controller.StartBattle();
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting));
            int guardSteps = 0;
            while (controller.Model.Phase != FormationPhase.Won && controller.Model.Phase != FormationPhase.Lost && guardSteps < 2400)
            {
                controller.Model.Advance(.05f);
                guardSteps++;
            }
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Won), "1-1 starter squad should win.");
            Invoke(controller, "SyncActors");
            Invoke(controller, "TickCampaignSettlement");

            Assert.That(ReadProp<bool>(controller, "CampaignSettlementResultVisible"), Is.True);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementLifeVisible"), Is.False);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementLedgerVisible"), Is.False);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementActionsVisible"), Is.False);

            // Advance into Beat 1 (MVP Spotlight + Victory Seal + Vitality).
            SetField(controller, "campaignSettlementElapsed", 0.95f);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementLifeVisible"), Is.True);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementLedgerVisible"), Is.False);
            if (!string.IsNullOrEmpty(shotDir))
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "02-victory-beat1-mvp-seal.png"));
            }

            // Advance into Beat 3 (Full expanded victory ledger + loot + golden CTA).
            SetField(controller, "campaignSettlementElapsed", 2.90f);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementLedgerVisible"), Is.True);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementActionsVisible"), Is.True);
            var panelRect = ReadProp<Rect>(controller, "CampaignSettlementPanelRect");
            var continueRect = ReadProp<Rect>(controller, "CampaignSettlementContinueRect");
            Assert.That(panelRect.width, Is.GreaterThan(700f));
            Assert.That(panelRect.xMax, Is.LessThan(1014f), "Settlement panel must stay clear of right-hand ranking.");
            Assert.That(continueRect.width, Is.GreaterThan(150f));
            Assert.That(panelRect.Contains(continueRect.center), Is.True);

            if (!string.IsNullOrEmpty(shotDir))
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "03-victory-beat3-full-ledger.png"));
            }

            // Verify ContinueCampaign advances cleanly to 1-2 preparation.
            Assert.That(controller.ContinueCampaign(), Is.True);
            Assert.That(controller.Campaign.CurrentNode.Id, Is.EqualTo("1-2"));
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Preparation));

            // Also verify Defeat visual path on 1-2 with an explicit short deadline.
            if (controller.Campaign.Choices.Count > 0) controller.ChooseCampaignOption(0);
            deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (!controller.RosterArtReady && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.RosterArtReady, Is.True);
            controller.StartBattle();
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting), "1-2 must enter Fighting.");
            controller.Model.LimitSeconds = .1;
            controller.Model.Advance(.2f);
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Lost));
            Invoke(controller, "SyncActors");
            Invoke(controller, "TickCampaignSettlement");
            SetField(controller, "campaignSettlementElapsed", 2.90f);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementResultVisible"), Is.True);
            Assert.That(ReadProp<bool>(controller, "CampaignSettlementActionsVisible"), Is.True);
            if (!string.IsNullOrEmpty(shotDir))
            {
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "04-defeat-settlement.png"));
            }

            // Also verify Practice Victory settlement path.
            Invoke(controller, "SelectMapPractice", FormationBattleMaps.Board.ElevatedInterchange);
            deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (!controller.RosterArtReady && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            controller.StartBattle();
            guardSteps = 0;
            while (controller.Model.Phase != FormationPhase.Won && controller.Model.Phase != FormationPhase.Lost && guardSteps < 2400)
            {
                controller.Model.Advance(.05f);
                guardSteps++;
            }
            if (controller.Model.Phase == FormationPhase.Won && !string.IsNullOrEmpty(shotDir))
            {
                Invoke(controller, "SyncActors");
                yield return null;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "05-practice-victory.png"));
            }
        }
    }
}
