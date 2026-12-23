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
        public IEnumerator LeavingPvpDiscardsMatchAndOnlyResumesRealSoloGame()
        {
            var initialSolo = FormationShopSession.StartNew(42, true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            controller = Object.FindAnyObjectByType<FormationBattleController>();
            double deadline = Time.realtimeSinceStartupAsDouble + 120;
            while (!controller.Ready && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.Ready, Is.True);
            Invoke(controller, "EndFormationBoardUnfold");
            var solo = controller.Session;
            Assert.That(solo, Is.SameAs(initialSolo));
            var model = controller.Model;
            var canContinue = typeof(FormationBattleController).GetProperty("CanContinueFormation", AnyInstance);
            Invoke(controller, "OpenFormationPvpLobby");
            Invoke(controller, "BindPvpSessionEvents");
            var match = controller.PvpSession;
            match.StartLocalVsAi("Test", new FormationPvpConfig(), seedOverride: 123);
            Assert.That(canContinue.GetValue(controller), Is.False);
            Assert.That(FormationShopSession.Current, Is.SameAs(solo));
            Invoke(controller, "LeavePvpMatchToLobby");
            Invoke(controller, "CloseFormationPvpLobby", true);
            yield return null;
            Assert.That(match.LocalSession, Is.Null);
            Assert.That(controller.Session, Is.SameAs(solo));
            Assert.That(controller.Model, Is.SameAs(model));
            Assert.That(canContinue.GetValue(controller), Is.True);

            // A player who started from the title has no solo session to restore.
            typeof(FormationShopSession).GetProperty("Current").SetValue(null, null);
            typeof(FormationBattleController).GetProperty("Session").SetValue(controller, null);
            typeof(FormationBattleController).GetProperty("Model").SetValue(controller, null);
            Invoke(controller, "OpenFormationPvpLobby");
            match.StartLocalVsAi("Test", new FormationPvpConfig(), seedOverride: 124);
            Invoke(controller, "LeavePvpMatchToLobby");
            Invoke(controller, "CloseFormationPvpLobby", true);
            yield return null;
            Assert.That(canContinue.GetValue(controller), Is.False);
            Assert.That(FormationShopSession.Current, Is.Null);
            Assert.That(controller.Session, Is.Null);
            Invoke(controller, "OpenFormationPvpLobby");
            match.StartLocalVsAi("Test", new FormationPvpConfig(), seedOverride: 125);
            Assert.That(controller.PvpModeActive, Is.True);
            Assert.That(controller.Campaign.IsPvpMode, Is.True);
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

            // 3a. Verify Opening Delivery animation delivers 3 starters to bench (not directly on board)
            Assert.That(controller.Campaign.OpeningRewardsPending, Is.True, "PvP match must play opening delivery to bench.");
            Assert.That(controller.Session.Seats.Lineup(controller.Shop.Bench).Count(), Is.EqualTo(0));
            for (int f = 0; f < 18; f++) yield return new WaitForSecondsRealtime(0.04f);
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "03a-pvp-opening-delivery.png"));

            // Finish opening delivery and verify 3 units landed in bench (reserve), 0 auto-deployed
            deadline = Time.realtimeSinceStartupAsDouble + 6;
            while (Time.realtimeSinceStartupAsDouble < deadline && controller.Campaign.OpeningRewardsPending)
                yield return null;
            Assert.That(controller.Campaign.OpeningRewardsPending, Is.False);
            Assert.That(controller.Shop.Bench.Count, Is.EqualTo(3));
            Assert.That(controller.Session.Seats.Lineup(controller.Shop.Bench).Count(), Is.EqualTo(0));
            // Deploy starters from bench onto left half of board
            controller.PvpSession.AutoDeployFromBenchIfEmpty(controller.Model);
            Invoke(controller, "RefreshCampaignPreparation");
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "03-pvp-prep-1-1-creep.png"));

            // 4. Fight Stage 1-1 Creep Round — verify PvE-style battle-start opening animation plays first!
            Assert.That(controller.TogglePvpReady(), Is.True);
            Assert.That(controller.PvpSession.Phase, Is.EqualTo(PvpMatchPhase.Fighting));
            Assert.That((bool)controller.GetType().GetProperty("FormationBattleOpeningActive", AnyInstance).GetValue(controller), Is.True,
                "PvP battle start must trigger the PvE-style battle opening animation.");
            // Capture the parchment battle order & crimson seal mid-opening (~0.85s)
            double openStart = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - openStart < .85) yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "04a-pvp-battle-opening.png"));

            // Wait for opening animation to finish and combat to run
            deadline = Time.realtimeSinceStartupAsDouble + 4;
            while (Time.realtimeSinceStartupAsDouble < deadline &&
                   (bool)controller.GetType().GetProperty("FormationBattleOpeningActive", AnyInstance).GetValue(controller))
                yield return null;
            Assert.That(Time.realtimeSinceStartupAsDouble - openStart, Is.LessThan(2.0),
                "The duel should enter combat directly after the shortened opening.");
            for (int f = 0; f < 25; f++) yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "04-pvp-creep-combat.png"));

            // Complete 1-1 and verify 3D ground reward orbs appear in 1-2 preparation!
            controller.PvpSession.ActiveBattle?.SimulateToCompletion();
            yield return null;
            if (controller.PvpSession.Phase == PvpMatchPhase.RoundSummary)
                controller.PvpSession.AdvanceToNextRound();
            yield return null;
            Assert.That(controller.Campaign.PendingBalls.Count, Is.GreaterThanOrEqualTo(2),
                "Creep victory must drop 3D ground reward orbs into the preparation bay.");
            for (int f = 0; f < 16; f++) yield return new WaitForSecondsRealtime(0.03f);
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "04c-pvp-ground-orbs.png"));

            // Complete 1-2 and 1-3 quickly to reach 2-1 (Augment + real Monster-vs-Monster PvP!)
            for (int r = 2; r <= 3; r++)
            {
                if (controller.PvpSession.Phase == PvpMatchPhase.Preparation)
                    Assert.That(controller.TogglePvpReady(), Is.True);
                Invoke(controller, "CancelFormationBattleOpening");
                controller.PvpSession.ActiveBattle?.SimulateToCompletion();
                yield return null;
                if (controller.PvpSession.Phase == PvpMatchPhase.RoundSummary)
                    controller.PvpSession.AdvanceToNextRound();
                yield return null;
            }

            // 5. Verify Stage 2-1 Augment uses PvE Strategy Choice UI (wait for cards to deal & flip face-up)
            Assert.That(controller.PvpSession.Round, Is.EqualTo(4));
            Assert.That(controller.PvpSession.CurrentSchedule.Label, Is.EqualTo("2-1"));
            Assert.That(controller.PvpSession.PendingAugments.Count, Is.EqualTo(3));
            double augStart = Time.realtimeSinceStartupAsDouble;
            while (Time.realtimeSinceStartupAsDouble - augStart < 1.1) yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "05-pvp-augment-2-1.png"));

            // Pick Augment and enter real 2-1 Monster-vs-Monster PvP duel!
            Assert.That(controller.PvpSession.ChooseAugment(0), Is.True);
            Assert.That(controller.TogglePvpReady(), Is.True);
            Assert.That(controller.PvpSession.Phase, Is.EqualTo(PvpMatchPhase.Fighting));
            Assert.That(controller.PvpSession.ActiveBattle.IsCreepRound, Is.False);
            Assert.That(controller.PvpCombatViewActive, Is.True);
            Invoke(controller, "CancelFormationBattleOpening");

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
            Assert.That(deckGo.GetComponent<SpriteRenderer>(), Is.Null, "PvP arena must mirror real authored left-half 3D tiles, not draw a rough SpriteRenderer.");
            Assert.That(deckGo.transform.childCount, Is.EqualTo(88), "Mirrored right half must clone all 11x8 authored left-half tiles.");
            Assert.That(deckGo.transform.localScale.x, Is.EqualTo(-1f).Within(0.001f));
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "06-pvp-monster-battle.png"));

            // Verify presentation-layer mirroring keeps Red-side local player on the LEFT (worldX < 0)!
            var localSideProp = typeof(FormationPvpMatchSession).GetProperty("LocalSide", AnyInstance);
            localSideProp.SetValue(controller.PvpSession, PvpSide.Red);
            Assert.That((bool)controller.GetType().GetProperty("PvpMirrorDisplayX", AnyInstance).GetValue(controller), Is.True);
            var redUnit = controller.PvpSession.ActiveBattle.Units.Find(u => u.Side == PvpSide.Red && u.Alive);
            if (redUnit != null)
            {
                // Right-side simulation coordinates (col >= 11) must project to left-side world X (< 0) when LocalSide == Red
                Vector3 displayedWorld = controller.ActorWorldPoint(new Vector2(18f, 3f));
                Assert.That(displayedWorld.x, Is.LessThan(0f), "Red local player units must display on the left half of the arena.");
            }
            localSideProp.SetValue(controller.PvpSession, PvpSide.Blue);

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
            yield return null;
            controller.GetType().GetField("pvpReviewOpen", AnyInstance).SetValue(controller, true);
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "07b-pvp-review.png"));
            yield return null;
        }

        [UnityTest]
        public IEnumerator PvpCombatRendersTalulahFireRainSuiClawFrostSnowAndReunionHope()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.Ignore("Requires GPU D3D11 rendering.");

            string shotDir = Environment.GetEnvironmentVariable("FORMATION_PVP_SHOT_DIR");
            if (!string.IsNullOrEmpty(shotDir)) Directory.CreateDirectory(shotDir);

            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline = Time.realtimeSinceStartupAsDouble + 30;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                controller = Object.FindAnyObjectByType<FormationBattleController>();
                if (controller != null) break;
                yield return null;
            }
            Assert.That(controller, Is.Not.Null);
            yield return null;
            yield return new WaitForEndOfFrame();

            Invoke(controller, "OpenFormationPvpLobby");
            yield return null;
            yield return new WaitForEndOfFrame();
            controller.PvpSession.StartLocalVsAi("火雨验收", new FormationPvpConfig
            {
                StartingHp = 100,
                PrepSeconds = 0,
                StartingGold = 50,
                MapBoard = (int)FormationBattleMaps.Board.Canyon
            }, seedOverride: 20261209);

            deadline = Time.realtimeSinceStartupAsDouble + 180;
            while (Time.realtimeSinceStartupAsDouble < deadline && !controller.Ready)
                yield return null;
            Assert.That(controller.Ready, Is.True);
            Invoke(controller, "EndFormationBoardUnfold");

            // Complete opening delivery and jump into a 5-cost Talulah + FrostNova + Wisadel + Sui + Reunion lineup
            Invoke(controller.Session, "CompleteOpeningDelivery");
            var shop = controller.Shop;
            var run = controller.Campaign;
            string tal = shop.TalulahId;

            // Upgrade Talulah 3 -> 4 -> 5 cost
            Assert.That(shop.GrantAtLeast(tal, 2).Success, Is.True);
            Assert.That(controller.ChooseCampaignOption(0).Success, Is.True);
            Assert.That(shop.GrantAtLeast(tal, 2).Success, Is.True);
            Assert.That(controller.ChooseCampaignOption(0).Success, Is.True);
            Assert.That(run.TalulahCost, Is.EqualTo(5));

            shop.Preset(new[]
            {
                new ShopTrialModel.Piece { Id = tal, Star = 2 },
                new ShopTrialModel.Piece { Id = FormationCampaignRules.Find("M14").CardId, Star = 2 },
                new ShopTrialModel.Piece { Id = FormationCampaignRules.Find("M20").CardId, Star = 2 },
                new ShopTrialModel.Piece { Id = FormationCampaignRules.Find("WIS").CardId, Star = 2 },
                new ShopTrialModel.Piece { Id = FormationCampaignRules.Find("B21").CardId, Star = 2 }
            }, Array.Empty<string>(), level: 9, xp: 0, gold: 40);
            Invoke(controller.Session, "Synchronize");

            // Give mana items so Talulah / FrostNova / Wisadel / Sui cast rapidly
            foreach (var p in shop.Bench)
            {
                run.Equip(run.AddItem("CF", countBudget: false).Instance, p.Instance);
                run.Equip(run.AddItem("CF", countBudget: false).Instance, p.Instance);
            }
            controller.PvpSession.AutoDeployFromBenchIfEmpty(controller.Model);
            Invoke(controller, "RefreshCampaignPreparation");

            // Skip Creep rounds 1-3 quickly so Round 4 is a real Monster-vs-Monster PvP duel
            for (int r = 1; r <= 3; r++)
            {
                while (run.HasBlockingChoice)
                    Assert.That(controller.ChooseCampaignOption(0).Success, Is.True);
                Assert.That(controller.TogglePvpReady(), Is.True);
                Invoke(controller, "CancelFormationBattleOpening");
                controller.PvpSession.ActiveBattle?.SimulateToCompletion();
                yield return null;
                if (controller.PvpSession.Phase == PvpMatchPhase.RoundSummary)
                    controller.PvpSession.AdvanceToNextRound();
                yield return null;
            }

            // Reunion Hope must have accumulated across rounds 1-3!
            Assert.That(run.Hope, Is.GreaterThanOrEqualTo(12), "Reunion Hope must grow in PvP across Creep/PvP rounds.");
            if (controller.PvpSession.PendingAugments.Count > 0)
                controller.PvpSession.ChooseAugment(0);
            while (run.HasBlockingChoice)
                Assert.That(controller.ChooseCampaignOption(0).Success, Is.True);

            // Wait briefly for Talulah/Sui/FrostNova/Wisadel art & FX warm-up
            Invoke(controller, "EnsureFormationArt");
            var suppType = typeof(FormationBattleController).Assembly.GetType("YesterdayConvoy.BossRosterSupplementArt");
            var talMethod = suppType?.GetMethod("Talulah", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            double warmUntil = Time.realtimeSinceStartupAsDouble + 12.0;
            while (Time.realtimeSinceStartupAsDouble < warmUntil)
            {
                bool streamReady = false, leftReady = false;
                if (talMethod != null)
                {
                    var sClip = talMethod.Invoke(null, new object[] { "original-fire-stream" });
                    var lClip = talMethod.Invoke(null, new object[] { "original-fire-screen-left" });
                    var seqField = sClip.GetType().GetField("Sequence", AnyInstance);
                    var sSeq = seqField?.GetValue(sClip);
                    var lSeq = seqField?.GetValue(lClip);
                    var readyProp = sSeq?.GetType().GetProperty("Ready", AnyInstance);
                    streamReady = readyProp != null && (bool)readyProp.GetValue(sSeq);
                    leftReady = readyProp != null && (bool)readyProp.GetValue(lSeq);
                }
                if (streamReady && leftReady) break;
                yield return null;
            }
            Invoke(controller, "SyncActors");
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!string.IsNullOrEmpty(shotDir))
                ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "08a-pvp-reunion-hope-prep.png"));

            Assert.That(controller.TogglePvpReady(), Is.True);
            Invoke(controller, "CancelFormationBattleOpening");
            Assert.That(controller.PvpSession.ActiveBattle.IsCreepRound, Is.False);
            // Keep Lv.4 AI enemies alive long enough for both 5-cost Talulah Fire Rain AND Sui falling claw to cast & render
            foreach (var enemy in controller.PvpSession.ActiveBattle.Units.Where(u => u.Side == PvpSide.Red && u.Alive))
            {
                enemy.MaxHealth = Math.Max(enemy.MaxHealth, 60000f);
                enemy.Health = enemy.MaxHealth;
            }

            // Advance until both 5-cost Talulah Fire Rain and Sui falling claw render on screen!
            bool sawLeftFire = false;
            bool sawSuiClaw = false;
            for (int step = 0; step < 120; step++)
            {
                controller.PvpSession.ActiveBattle.Advance(0.10f);
                Invoke(controller, "SyncActors");
                yield return null;

                var renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
                if (!sawLeftFire && renderers.Any(r => r.enabled && r.name == "Formation Talulah / left screen fire"))
                {
                    sawLeftFire = true;
                    yield return new WaitForEndOfFrame();
                    if (!string.IsNullOrEmpty(shotDir))
                        ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "08-pvp-talulah-fire-rain.png"));
                }
                if (!sawSuiClaw)
                {
                    var strikes = typeof(FormationPvpBattleModel).GetField("SuiClawStrikes", AnyInstance)?.GetValue(controller.PvpSession.ActiveBattle) as System.Collections.ICollection;
                    if (strikes != null && strikes.Count > 0)
                    {
                        // Allow async window decode (B21/claw/Skill_Begin_A) a few frames without advancing battle past the strike
                        for (int wait = 0; wait < 25; wait++)
                        {
                            Invoke(controller, "SyncActors");
                            yield return null;
                            renderers = Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);
                            if (renderers.Any(r => r.enabled && r.name == "Sui falling claw"))
                            {
                                sawSuiClaw = true;
                                yield return new WaitForEndOfFrame();
                                if (!string.IsNullOrEmpty(shotDir))
                                    ScreenCapture.CaptureScreenshot(Path.Combine(shotDir, "09-pvp-sui-claw-vfx.png"));
                                break;
                            }
                        }
                    }
                }
                if (sawLeftFire && sawSuiClaw) break;
                if (!controller.PvpSession.ActiveBattle.Running) break;
            }

            Assert.That(sawLeftFire, Is.True, "5-cost Talulah Fire Rain left screen fire must render in PvP.");
            Assert.That(sawSuiClaw, Is.True, "Sui (B21) falling claw must render in PvP instead of turning invisible.");
        }
    }
}
