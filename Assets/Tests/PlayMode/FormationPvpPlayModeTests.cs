using System;
using System.Collections;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationPvpPlayModeTests
    {
        const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        FormationBattleController controller;

        [TearDown]
        public void Cleanup()
        {
            controller?.PvpSession?.Dispose();
            var currentProp = typeof(FormationShopSession).GetProperty("Current", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            currentProp?.SetValue(null, null);
        }

        static object Invoke(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, AnyInstance);
            Assert.That(method, Is.Not.Null, "Missing method " + name);
            return method.Invoke(target, args);
        }

        [UnityTest]
        public IEnumerator PvpLobbyCreepAugmentAndMonsterDuelRenderCleanly()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires GPU D3D11 rendering.");

            string shotDir = Environment.GetEnvironmentVariable("FORMATION_PVP_SHOT_DIR");
            if (!string.IsNullOrEmpty(shotDir)) Directory.CreateDirectory(shotDir);

            // Boot scene cleanly to the Title Screen
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline = Time.realtimeSinceStartupAsDouble + 30;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                controller = Object.FindAnyObjectByType<FormationBattleController>();
                if (controller != null) break;
                yield return null;
            }
            Assert.That(controller, Is.Not.Null);

            // 1. Capture Title Screen with new "双人对战" entry
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "01-title-pvp-entry.png"));

            // 2. Open PvP Lobby and capture
            Invoke(controller, "OpenFormationPvpLobby");
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "02-pvp-lobby.png"));

            // 3. Start Local vs AI match (Stage 1-1 Creep Round)
            var cfg = new FormationPvpConfig
            {
                StartingHp = 100,
                PrepSeconds = 0,
                StartingGold = 10,
                MapBoard = (int)FormationBattleMaps.Board.Canyon
            };
            controller.PvpSession.StartLocalVsAi("蓝方指挥官", cfg, seedOverride: 20261208);

            // Wait for scenes & art loading to finish
            deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (Time.realtimeSinceStartupAsDouble < deadline && !controller.Ready)
                yield return null;
            Assert.That(controller.Ready, Is.True);
            Assert.That(controller.PvpModeActive, Is.True);
            Invoke(controller, "EndFormationBoardUnfold");
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "03-pvp-prep-1-1-creep.png"));

            // 4. Fight Stage 1-1 Creep Round
            Assert.That(controller.TogglePvpReady(), Is.True);
            Assert.That(controller.PvpSession.Phase, Is.EqualTo(PvpMatchPhase.Fighting));
            for (int f = 0; f < 25; f++) yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "04-pvp-creep-combat.png"));

            // Complete 1-1, 1-2, 1-3 quickly to reach 2-1 (Augment + real Monster-vs-Monster PvP!)
            for (int r = 1; r <= 3; r++)
            {
                if (controller.PvpSession.Phase == PvpMatchPhase.Preparation)
                    Assert.That(controller.TogglePvpReady(), Is.True);
                controller.PvpSession.ActiveBattle?.SimulateToCompletion();
                yield return null;
                if (controller.PvpSession.Phase == PvpMatchPhase.RoundSummary)
                    controller.PvpSession.AdvanceToNextRound();
                yield return null;
            }

            // 5. Verify Stage 2-1 Augment Modal
            Assert.That(controller.PvpSession.Round, Is.EqualTo(4));
            Assert.That(controller.PvpSession.CurrentSchedule.Label, Is.EqualTo("2-1"));
            Assert.That(controller.PvpSession.PendingAugments.Count, Is.EqualTo(3));
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "05-pvp-augment-2-1.png"));

            // Pick Augment and enter real 2-1 Monster-vs-Monster PvP duel!
            Assert.That(controller.PvpSession.ChooseAugment(0), Is.True);
            Assert.That(controller.TogglePvpReady(), Is.True);
            Assert.That(controller.PvpSession.Phase, Is.EqualTo(PvpMatchPhase.Fighting));
            Assert.That(controller.PvpSession.ActiveBattle.IsCreepRound, Is.False);
            Assert.That(controller.PvpCombatViewActive, Is.True);

            // Let real monster-vs-monster combat advance into active clash with damage popups & VFX!
            for (int step = 0; step < 30; step++)
            {
                controller.PvpSession.ActiveBattle.Advance(0.15f);
                if (controller.PvpSession.ActiveBattle.Hits.Count >= 6) break;
            }
            yield return null;
            yield return new WaitForEndOfFrame();
            var deckGo = GameObject.Find("PvpSymmetricFlatDeck");
            Assert.That(deckGo, Is.Not.Null);
            Assert.That(deckGo.activeInHierarchy, Is.True);
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "06-pvp-monster-battle.png"));

            // Finish round and advance settlement animation to capture full PvE-style settlement card!
            controller.PvpSession.ActiveBattle.SimulateToCompletion();
            yield return null;
            Assert.That(controller.PvpSession.Phase, Is.EqualTo(PvpMatchPhase.RoundSummary));
            Assert.That(controller.PvpSession.LastSummary, Is.Not.Null);
            Assert.That(controller.PvpSession.BlueHp + controller.PvpSession.RedHp, Is.LessThan(200));
            // Let animated settlement reveal progress (count-up gold cards + stamp + MVP card)
            for (int f = 0; f < 35; f++) yield return new WaitForSecondsRealtime(0.04f);
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "07-pvp-round-summary.png"));
        }
    }
}
