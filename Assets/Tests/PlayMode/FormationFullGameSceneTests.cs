using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationFullGameSceneTests
    {
        FormationBattleController controller;
        [TearDown] public void Freeze(){if(controller?.Model!=null)controller.Model.Paused=true;}

        [UnityTest]
        public IEnumerator TutorialUsesRealDeploymentEquipmentAndBattle()
        {
            var solo = FormationShopSession.StartNew(42, true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            controller = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
            var limit = Time.realtimeSinceStartupAsDouble + 90;
            while (!controller.Ready && Time.realtimeSinceStartupAsDouble < limit) yield return null;
            Assert.IsTrue(controller.Ready);
            object TutorialCall(string name) => typeof(FormationBattleController)
                .GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(controller, null);
            TutorialCall("BeginFirstBattleTutorial");
            while (!controller.FormationPreparationUiVisible && Time.realtimeSinceStartupAsDouble < limit) yield return null;
            var run = controller.Campaign;
            Assert.AreEqual("1-3", run.CurrentNode.Id);
            Assert.AreEqual(0, controller.Model.EnabledCount);
            Assert.IsTrue(controller.BuyOffer(0).Success);
            var dog = controller.Shop.Bench.Single(p => p.Id == "CARD_M03");
            var sniper = controller.Shop.Bench.Single(p => p.Id == "CARD_M16");
            Assert.AreEqual(2, dog.Star);
            Assert.IsTrue(controller.MovePiece(dog.Instance, true, 0).Success);
            Assert.IsTrue(controller.MovePiece(sniper.Instance, true, 1).Success);
            Assert.AreEqual(2, run.TraitCount("迅攻"));
            Assert.IsTrue(controller.InspectFormationTrait("迅攻"));
            yield return null;
            yield return null;
            controller.CloseFormationTraitDetails();
            Assert.AreEqual(4, TutorialCall("TutorialStep"));
            int Item(string id) => run.Inventory.Single(i => i.Key == id).Instance;
            var quickEquip = typeof(FormationCampaignRun).GetMethod("CombineAndEquip", BindingFlags.Instance | BindingFlags.NonPublic);
            var rejected = (ShopTrialModel.Result)quickEquip.Invoke(run, new object[] { Item("A"), Item("D"), sniper.Instance, "AD", 0 });
            Assert.IsFalse(rejected.Success);
            Assert.IsTrue(run.Combine(Item("A"), Item("D")).Success);
            int ammo = Item("AD");
            Assert.IsFalse(run.Equip(ammo, sniper.Instance).Success);
            Assert.AreEqual(5, TutorialCall("TutorialStep"));
            Assert.IsTrue(run.Equip(ammo, dog.Instance).Success);
            controller.StartBattle();
            Assert.AreEqual(FormationPhase.Preparation, controller.Model.Phase);
            Assert.IsTrue(run.UseRemover(Item(FormationCampaignRun.RemoverKey), dog.Instance).Success);
            Assert.AreEqual(ammo, Item("AD"));
            Assert.IsFalse(run.Equip(ammo, dog.Instance).Success);
            controller.StartBattle();
            Assert.AreEqual(FormationPhase.Preparation, controller.Model.Phase);
            Assert.AreEqual(7, TutorialCall("TutorialStep"));
            Assert.IsTrue(run.Equip(ammo, sniper.Instance).Success);
            Assert.AreEqual(8, TutorialCall("TutorialStep"));
            while (!controller.RosterArtReady && Time.realtimeSinceStartupAsDouble < limit) yield return null;
            controller.StartBattle();
            Assert.AreEqual(FormationPhase.Fighting, controller.Model.Phase);
            Assert.IsNotEmpty(controller.Model.Defenders);
            for (int i = 0; i < 6000 && controller.Model.Phase is FormationPhase.Fighting or FormationPhase.Exiting; i++)
                controller.Model.Advance(.05f);
            Assert.AreEqual(FormationPhase.Won, controller.Model.Phase);
            yield return null;
            TutorialCall("EndFirstBattleTutorial");
            Assert.AreSame(solo, controller.Session);
            Assert.AreSame(solo, FormationShopSession.Current);
        }

        internal static IEnumerator WaitForOpeningDelivery(FormationBattleController board)
        {
            var run = board.Campaign;
            Assert.That(run.OpeningRewardsPending, Is.True);
            Assert.That(run.PendingBalls, Is.Empty);
            Assert.That(board.Shop.Bench, Is.Empty);
            Assert.That(board.Model.Units, Is.Empty);
            Assert.That(run.Inventory, Is.Empty);
            Assert.That(run.Choices, Is.Empty, "Preplans follow the automatic delivery.");
            Assert.That(board.Session.CanShop, Is.False, "Opening grants reserve stock before trading starts.");
            var reserved = board.Shop.RewardReservations.Select(ticket => ticket.Id).ToArray();
            Assert.That(reserved.Distinct().Count(), Is.EqualTo(3));

            double deadline = Time.realtimeSinceStartupAsDouble + 12;
            while (run.OpeningRewardsPending && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(run.OpeningRewardsPending, Is.False, "The scene lands grants without opening ground rewards.");
            Assert.That(board.Shop.Gold, Is.EqualTo(8));
            Assert.That(board.Shop.Bench.Select(piece => piece.Id), Is.EquivalentTo(reserved));
            Assert.That(board.Shop.Bench.All(piece => piece.Star == 1 && board.Shop.Definition(piece.Id).Cost is >= 1 and <= 3), Is.True);
            Assert.That(board.Shop.RewardReservations, Is.Empty);
            Assert.That(board.Model.EnabledCount, Is.Zero);
            Assert.That(board.Shop.Bench.All(piece => board.Session.Seats.For(piece.Instance) is { Lineup: false }), Is.True,
                "Opening recruits belong to the reserve until explicitly deployed.");
            Assert.That(run.Inventory.Count, Is.EqualTo(2));
            Assert.That(run.Inventory.Count(item => item.Key == FormationCampaignRun.RemoverKey), Is.EqualTo(1));
            Assert.That(new[] { "A", "B", "C", "D", "E", "F" },
                Does.Contain(run.Inventory.Single(item => item.Key != FormationCampaignRun.RemoverKey).Key));
            Assert.That(run.PendingBalls, Is.Empty);
            Assert.That(run.BallRewards, Is.Empty);
            Assert.That(run.Choices.Count, Is.EqualTo(3));
            Assert.That(run.ChoiceTitle, Does.Contain("战略预案"));
            board.Shop.Validate();
        }

        internal static void DeployOpeningRecruits(FormationBattleController board)
        {
            foreach (var piece in board.Shop.Bench.Take(3).ToArray())
            {
                int slot = board.Session.Seats.FirstEmpty(true, board.Shop.PopulationCap);
                Assert.That(board.MovePiece(piece.Instance, true, slot).Success, Is.True);
            }
        }

        [UnityTest]
        public IEnumerator HandbookTrainingPurchasesTheSelectedStatAndLocksTheSpecialtyIntoANewChallenge()
        {
            FormationShopSession.StartNew(20261201, fullCampaign: true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            controller = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
            Assert.That(controller, Is.Not.Null);
            double deadline = Time.realtimeSinceStartupAsDouble + 90;
            while (!controller.Ready && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.Ready, Is.True);

            const BindingFlags privateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(FormationBattleController);
            var profile = new FormationDifficultyProgress();
            type.GetField("formationProgress", privateInstance).SetValue(controller, profile);
            var finish = typeof(FormationDifficultyProgress).GetMethod("Finish", privateInstance);
            for (int tier = 1; tier <= 11; tier++)
                finish.Invoke(profile, new object[] { tier, true, tier == 11 ? 85 : 100, FormationDifficulty.Roll(tier, 11) });
            Assert.That(profile.AvailablePoints, Is.EqualTo(54));
            int[] baseRanks = { 3, 3, 3, 4, 2 };
            foreach (var stat in FormationDifficultyProgress.TrainingStats)
                for (int i = 0; i < baseRanks[(int)stat]; i++) Assert.That(profile.TryUpgrade(stat), Is.True);
            Assert.That(profile.AvailablePoints, Is.EqualTo(8), "46 points spent: one purchase short of the first specialty.");

            var page = type.GetField("formationStartPage", privateInstance);
            var open = type.GetMethod("OpenFormationStart", privateInstance);
            var selected = type.GetField("handbookTrainingStat", privateInstance);
            var enable = type.GetMethod("EnableHandbookSpecialty", privateInstance);
            var streakBonus = Enum.Parse(enable.GetParameters()[0].ParameterType, "StreakBonus");
            void OpenTraining()
            {
                open.Invoke(controller, new object[] { null });
                page.SetValue(controller, Enum.Parse(page.FieldType, "Training"));
            }
            OpenTraining();
            enable.Invoke(controller, new[] { streakBonus });
            Assert.That(type.GetField("handbookTrainingFeedback", privateInstance).GetValue(controller), Is.Null,
                "The locked specialty must not report a successful purchase.");
            selected.SetValue(controller, FormationTrainingStat.Health);
            type.GetMethod("UpgradeHandbookTraining", privateInstance).Invoke(controller, null);
            Assert.That(FormationDifficultyProgress.TrainingStats.Select(profile.Ranks), Is.EqualTo(new[] { 3, 4, 3, 4, 2 }));
            Assert.That(profile.AvailablePoints, Is.EqualTo(3), "The 3 → 4 purchase takes total investment from 46 to 51.");
            enable.Invoke(controller, new[] { streakBonus });
            Assert.That(profile.AvailablePoints, Is.EqualTo(3), "Enabling an unlocked specialty is free.");

            string capture = Environment.GetEnvironmentVariable("YESTERDAY_CONVOY_HANDBOOK_CAPTURE");
            if (!string.IsNullOrWhiteSpace(capture) && !Application.isBatchMode &&
                SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
            {
                yield return new WaitForEndOfFrame();
                var image = ScreenCapture.CaptureScreenshotAsTexture();
                Assert.That(image, Is.Not.Null);
                try
                {
                    System.IO.Directory.CreateDirectory(capture);
                    System.IO.File.WriteAllBytes(System.IO.Path.Combine(capture, "training-specialty.png"), image.EncodeToPNG());
                }
                finally { UnityEngine.Object.Destroy(image); }
            }

            var launch = type.GetMethod("LaunchFormationDifficulty", privateInstance);
            Assert.That(launch.Invoke(controller, new object[] { 1 }), Is.True);
            var enhanced = controller.Campaign;
            Assert.That(enhanced.Training.HealthPercent, Is.EqualTo(.12f).Within(.0001f));
            OpenTraining();
            type.GetMethod("ResetHandbookTraining", privateInstance).Invoke(controller, null);
            Assert.That(profile.AvailablePoints, Is.EqualTo(54));
            Assert.That(FormationDifficultyProgress.TrainingStats.Select(profile.Ranks), Is.All.EqualTo(0));
            Assert.That(launch.Invoke(controller, new object[] { 1 }), Is.True);
            var reset = controller.Campaign;
            Assert.That(reset.Training.HealthPercent, Is.Zero);

            // The opening reward battles pay no streak gold. The first eligible sixth victory is 2-1.
            foreach (var run in new[] { enhanced, reset })
            {
                if (run.OpeningRewardsPending)
                    typeof(FormationCampaignRun).GetMethod("CompleteOpeningDelivery", privateInstance).Invoke(run, null);
                while (run.CurrentNode.Id != "2-1")
                {
                    while (run.HasBlockingChoice) Assert.That(run.Choose(0).Success, Is.True, run.CurrentNode.Id);
                    if (!run.NodeSettled)
                    {
                        int before = run.Shop.WinStreak;
                        var receipt = run.SettleBattle(true, 1, 3, 0, false);
                        Assert.That(receipt, Is.Not.Null, run.CurrentNode.Id);
                        if (run.CurrentNode.Kind == "奖励")
                        {
                            Assert.That(receipt.Streak, Is.Zero, run.CurrentNode.Id);
                            Assert.That(run.Shop.WinStreak, Is.EqualTo(before), run.CurrentNode.Id);
                        }
                    }
                    Assert.That(run.AdvanceNode(), Is.True, run.CurrentNode.Id);
                }
                Assert.That(run.Shop.WinStreak, Is.EqualTo(5));
                var sixth = run.SettleBattle(true, 1, 3, 0, false);
                Assert.That(sixth, Is.Not.Null);
                Assert.That(run.Shop.WinStreak, Is.EqualTo(6));
                Assert.That(sixth.Streak, Is.EqualTo(run == enhanced ? 4 : 3));
            }
        }

        [UnityTest]
        public IEnumerator RankedStartRoutesSelectionsIntoTheOfficialCampaign()
        {
            FormationShopSession.StartNew(20261117, fullCampaign: true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            controller = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
            Assert.That(controller, Is.Not.Null);
            double deadline = Time.realtimeSinceStartupAsDouble + 90;
            while (!controller.Ready && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.Ready, Is.True);

            const BindingFlags nonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(FormationBattleController);
            var progress = new FormationDifficultyProgress();
            type.GetField("formationProgress", nonPublic).SetValue(controller, progress);
            var open = type.GetMethod("OpenFormationStart", nonPublic);
            var launch = type.GetMethod("LaunchFormationDifficulty", nonPublic);
            var overlay = type.GetProperty("FormationStartOverlayVisible", nonPublic);
            var finish = typeof(FormationDifficultyProgress).GetMethod("Finish", nonPublic);
            var original = controller.Session;
            open.Invoke(controller, new object[] { null });
            Assert.That(overlay.GetValue(controller), Is.True);
            Assert.That(controller.FormationPreparationUiVisible, Is.False);
            Assert.That(launch.Invoke(controller, new object[] { 2 }), Is.False);
            Assert.That(controller.Session, Is.SameAs(original));

            Assert.That(launch.Invoke(controller, new object[] { 1 }), Is.True);
            Assert.That(controller.Campaign.RankedDifficulty, Is.True);
            Assert.That(controller.Campaign.CurrentNode.Id, Is.EqualTo("1-1"));
            Assert.That(controller.Campaign.DifficultyTags, Is.Empty);
            Assert.That(overlay.GetValue(controller), Is.False);
            var withoutTags = controller.Campaign;
            finish.Invoke(progress, new object[] { 1, true, 100, FormationDifficulty.Roll(1, 1234) });
            finish.Invoke(progress, new object[] { 2, true, 85, FormationDifficulty.Roll(2, 1234) });
            Assert.That(progress.TryUpgrade(FormationTrainingStat.Attack), Is.True);

            open.Invoke(controller, new object[] { null });
            Assert.That(launch.Invoke(controller, new object[] { 3 }), Is.True);
            Assert.That(controller.Campaign, Is.Not.SameAs(withoutTags));
            Assert.That(controller.Campaign.Difficulty, Is.EqualTo(3));
            Assert.That(controller.Campaign.CurrentNode.Id, Is.EqualTo("1-1"));
            Assert.That(controller.Campaign.SquadHP, Is.EqualTo(100));
            Assert.That(controller.Campaign.Training.AttackPercent, Is.EqualTo(.02f));
            Assert.That(controller.Campaign.DifficultyTags, Has.Count.EqualTo(1));
            Assert.That(overlay.GetValue(controller), Is.True, "The tag briefing precedes opening preparation.");
            yield return null;
        }

        [UnityTest]
        public IEnumerator FreshChallengeUnfoldsSavedBoardBeforeOpeningGrants()
        {
            // This seed retains the Canyon-specific river and hidden basin checks.
            FormationShopSession.StartNew(5, fullCampaign: true);
            var authored = new Dictionary<string, (Transform Outer, Renderer Basin, Renderer[] Gate,
                Vector3 Position, Quaternion Rotation, Vector3 Scale)>();

            void CaptureAuthoredBoard(Scene scene, LoadSceneMode mode)
            {
                if (!scene.path.StartsWith("Assets/Scenes/Maps/", StringComparison.Ordinal)) return;
                var map = scene.GetRootGameObjects().Single().GetComponent<FormationMapScene>();
                bool canyon = scene.path == FormationBattleMaps.ScenePath(FormationBattleMaps.Board.Canyon);
                var tiles = canyon ? map.canyonScenery[0].transform : map.terrain.transform.Find("Board cells");
                var outer = tiles.Find("Tile 00,03");
                var basin = canyon ? tiles.Find("Tile 12,01").GetComponent<Renderer>() : null;
                var gate = map.gates.Find("Blue gate row 3").GetComponentsInChildren<Renderer>(true);
                authored.Add(scene.path, (outer, basin, gate, outer.localPosition, outer.localRotation, outer.localScale));
            }

            SceneManager.sceneLoaded += CaptureAuthoredBoard;
            try
            {
                yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
                controller = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
                Assert.That(controller, Is.Not.Null);
                double boardDeadline = Time.realtimeSinceStartupAsDouble + 600;
                while (!controller.Ready && Time.realtimeSinceStartupAsDouble < boardDeadline) yield return null;
            }
            finally
            {
                SceneManager.sceneLoaded -= CaptureAuthoredBoard;
            }
            Assert.That(controller.Ready, Is.True);
            Assert.That(controller.maps.ActiveBoard, Is.EqualTo(FormationBattleMaps.Board.Canyon));

            const BindingFlags nonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(FormationBattleController);
            var activeProperty = type.GetProperty("FormationBoardUnfoldActive", nonPublic);
            var elapsedProperty = type.GetProperty("FormationBoardUnfoldElapsed", nonPublic);
            Assert.That(activeProperty, Is.Not.Null);
            Assert.That(elapsedProperty, Is.Not.Null);
            bool Active() => (bool)activeProperty.GetValue(controller);

            IEnumerator VerifyOpening()
            {
                var run = controller.Campaign;
                var (outer, basin, gate, position, rotation, scale) = authored[controller.maps.ActiveScene.path];
                Assert.That(gate, Is.Not.Empty);
                if (basin != null) Assert.That(basin.enabled, Is.False);
                bool AtAuthoredPose() => outer.localPosition.Equals(position) &&
                    outer.localRotation.Equals(rotation) && outer.localScale.Equals(scale);
                bool BlueGateCanRender() => gate.Any(part => part.gameObject.activeInHierarchy &&
                    part.enabled && !part.forceRenderingOff);
                double deadline = Time.realtimeSinceStartupAsDouble + 8;
                while (!Active() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
                Assert.That(Active(), Is.True, "A fresh official challenge must unfold the board.");
                bool moved = false;
                bool grantsHeld = true;
                bool gateWasHidden = false;
                float elapsed = 0;
                while (Active() && Time.realtimeSinceStartupAsDouble < deadline)
                {
                    moved |= !AtAuthoredPose();
                    gateWasHidden |= !BlueGateCanRender();
                    grantsHeld &= run.OpeningRewardsPending && !controller.Session.CanShop &&
                        controller.Shop.Bench.Count == 0 && run.Inventory.Count == 0 && run.Choices.Count == 0;
                    elapsed = (float)elapsedProperty.GetValue(controller);
                    yield return null;
                }
                Assert.That(Active(), Is.False, "The board must finish unfolding automatically.");
                Assert.That(elapsed, Is.GreaterThan(.25f), "The board must animate over multiple frames.");
                Assert.That(moved, Is.True, "The saved outer tile must physically move during the unfold.");
                Assert.That(grantsHeld, Is.True, "Shopping, grants and preplans must wait until the board is open.");
                Assert.That(AtAuthoredPose(), Is.True, "The real tile must return to its exact authored pose.");
                if (basin != null) Assert.That(basin.enabled, Is.False, "The unfold must not restore the covered basin tile.");
                Assert.That(gateWasHidden, Is.True, "The blue gate must wait for its part of the board to unfold.");
                Assert.That(BlueGateCanRender(), Is.True, "The authored gate must render again after the unfold.");
                yield return WaitForOpeningDelivery(controller);
            }

            yield return VerifyOpening();
            var previousRun = controller.Campaign;
            var restart = type.GetMethod("SetNewFormationSession", nonPublic);
            var variant = FormationShopSession.StartNew(20261117, fullCampaign: true);
            restart.Invoke(controller, new object[] { variant, true });
            Assert.That(controller.Campaign, Is.Not.SameAs(previousRun));
            Assert.That(controller.maps.ActiveBoard, Is.EqualTo(FormationBattleMaps.Board.SubterraneanArchive));
            yield return VerifyOpening();
        }

        [UnityTest]
        public IEnumerator DifficultyPracticeSwitchesRealDefensesAndKeepsItsOwnArmy()
        {
            FormationShopSession.StartNew(20261117,fullCampaign:true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline=Time.realtimeSinceStartupAsDouble+600;
            while(Time.realtimeSinceStartupAsDouble<deadline)
            {
                controller=UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
                if(controller!=null&&controller.Ready)break;
                yield return null;
            }
            Assert.That(controller?.Ready,Is.True);
            const BindingFlags commands=BindingFlags.Instance|BindingFlags.NonPublic;
            var select=typeof(FormationBattleController).GetMethod("SelectPracticeBattle",commands);
            var nodes=FormationCampaignRules.Nodes;
            select.Invoke(controller,new object[]{0});
            Assert.That(controller.Campaign.IsPractice,Is.True);
            Assert.That(controller.Shop.UnlimitedGold,Is.True);
            var session=controller.Session;
            for(int i=0;controller.Campaign.HasBlockingChoice;i++)
            {
                Assert.That(i,Is.LessThan(15));
                Assert.That(controller.ChooseCampaignOption(0).Success,Is.True);
            }

            int gold=controller.Shop.Gold;
            for(int i=0;i<3;i++)Assert.That(controller.BuyExperience().Success,Is.True);
            Assert.That(controller.RefreshMarket().Success,Is.True);
            int offer=Array.FindIndex(controller.Shop.Offers.ToArray(),id=>id!=null);
            Assert.That(offer,Is.GreaterThanOrEqualTo(0));
            Assert.That(controller.BuyOffer(offer).Success,Is.True);
            Assert.That(controller.Shop.Gold,Is.EqualTo(gold));
            var deployed=controller.Model.Units.Select(u=>(u.Instance,u.Spawn)).ToArray();
            var collection=controller.Shop.Bench.Select(p=>(p.Instance,p.Id,p.Star)).ToArray();
            var starter=controller.Campaign.Inventory.First();
            Assert.That(controller.Campaign.Equip(starter.Instance,deployed[0].Instance).Success,Is.True);

            var mapPaths = ((FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board)))
                .Select(FormationBattleMaps.ScenePath).ToArray();
            foreach(int index in Enumerable.Range(0,nodes.Length))
            {
                int previous=controller.Campaign.NodeIndex;
                select.Invoke(controller,new object[]{index});
                if(nodes[index].DefenderCount==0)
                {
                    Assert.That(controller.Campaign.NodeIndex,Is.EqualTo(previous));
                    continue;
                }
                Assert.That(controller.Campaign.CurrentNode.Id,Is.EqualTo(nodes[index].Id));
                var expectedBoard = FormationBattleMaps.ForNode(nodes[index].Id, nodes[index].Plane);
                Assert.That(controller.maps.ActiveBoard, Is.EqualTo(expectedBoard));
                string expectedScene = FormationBattleMaps.ScenePath(expectedBoard);
                Assert.That(controller.maps.ActiveScene.path, Is.EqualTo(expectedScene));
                var visibleMaps = mapPaths.Select(SceneManager.GetSceneByPath)
                    .Where(scene => scene.isLoaded && scene.GetRootGameObjects().Any(root => root.activeInHierarchy))
                    .Select(scene => scene.path);
                CollectionAssert.AreEqual(new[] { expectedScene }, visibleMaps);
                Assert.That(controller.Model.Round,Is.EqualTo(index+1));
                Assert.That(controller.Model.Defenders.Count,Is.EqualTo(nodes[index].DefenderCount));
                Assert.That(controller.Model.LimitSeconds,Is.EqualTo(nodes[index].TimeLimit));
            }
            Assert.That(controller.Session,Is.SameAs(session));
            Assert.That(controller.Campaign.CurrentNode.Id,Is.EqualTo("3-7"));
            Assert.That(controller.Model.BossAlive,Is.True);
            Assert.That(controller.Model.Units.Select(u=>(u.Instance,u.Spawn)),Is.EqualTo(deployed));
            Assert.That(controller.Shop.Bench.Select(p=>(p.Instance,p.Id,p.Star)),Is.EqualTo(collection));
            Assert.That(controller.Campaign.Equipment(deployed[0].Instance).Select(x=>x.Instance),Does.Contain(starter.Instance));
            var defense=controller.Model.Defenders.Select(d=>(d.ArtId,d.Position,d.MaxHealth)).ToArray();
            Assert.That(controller.Model.StartBattle(),Is.True);
            controller.Model.Advance(151);
            Assert.That(controller.Model.Phase,Is.EqualTo(FormationPhase.Lost).Or.EqualTo(FormationPhase.Won));
            yield return null;
            Assert.That(controller.Campaign.NodeSettled,Is.False);
            controller.ResetDemo();
            Assert.That(controller.Model.Phase,Is.EqualTo(FormationPhase.Preparation));
            Assert.That(controller.Model.Clock,Is.Zero);
            Assert.That(controller.Model.Defenders.Select(d=>(d.ArtId,d.Position,d.MaxHealth)),Is.EqualTo(defense));

            typeof(FormationBattleController).GetMethod("StartNewFormationChallenge",commands).Invoke(controller,new object[]{true});
            Assert.That(controller.Campaign.CurrentNode.Id,Is.EqualTo("1-1"));
            Assert.That(controller.Shop.UnlimitedGold,Is.False);
            Assert.That(controller.Shop.Gold,Is.EqualTo(8));
        }

        [UnityTest]
        public IEnumerator ApprovedFiniteChallengeUsesRealChoicesEquipmentAndCurrentBoard()
        {
            FormationShopSession.StartNew(20261117,fullCampaign:true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline=Time.realtimeSinceStartupAsDouble+600;
            while(Time.realtimeSinceStartupAsDouble<deadline)
            {controller=UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();if(controller!=null&&controller.Ready)break;yield return null;}
            Assert.That(controller,Is.Not.Null);Assert.That(controller.Ready,Is.True);
            Assert.That(controller.Campaign,Is.Not.Null);Assert.That(controller.Shop.UnlimitedGold,Is.False);
            Assert.That(controller.Shop.Gold,Is.EqualTo(8));Assert.That(controller.Shop.Level,Is.EqualTo(3));
            Assert.That(controller.Shop.Roles.Count,Is.EqualTo(47));
            controller.StartBattle();Assert.That(controller.Model.Phase,Is.EqualTo(FormationPhase.Preparation),"Automatic opening delivery must finish before combat.");
            yield return WaitForOpeningDelivery(controller);
            controller.StartBattle();Assert.That(controller.Model.Phase,Is.EqualTo(FormationPhase.Preparation),"The preplan must be confirmed before combat.");
            var old=controller.Campaign.Choices.Select(c=>c.Id).ToArray();
            Assert.That(controller.Campaign.RerollChoice(),Is.True);
            Assert.That(controller.Campaign.Choices.Any(c=>old.Contains(c.Id)),Is.False);
            int safety=0;
            while(controller.Campaign.HasBlockingChoice)
            {Assert.That(++safety,Is.LessThan(15));Assert.That(controller.ChooseCampaignOption(0).Success,Is.True);yield return null;}
            Assert.That(controller.Session.CanShop,Is.True);
            controller.StartBattle();
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Preparation), "An empty board cannot start even after the opening choice.");
            DeployOpeningRecruits(controller);
            var piece=controller.Session.Seats.Lineup(controller.Shop.Bench).First();
            var item=controller.Campaign.Inventory.First();
            Assert.That(controller.Campaign.Equip(item.Instance,piece.Instance).Success,Is.True);
            controller.Session.ApplyTo(controller.Model);
            Assert.That(controller.Campaign.Equipment(piece.Instance).Count,Is.EqualTo(1));
            Assert.That(controller.Model.Units.Count,Is.EqualTo(3));
            Assert.That(controller.Model.Defenders.Count,Is.EqualTo(3));
            Assert.That(double.IsPositiveInfinity(controller.Model.LimitSeconds),Is.True,"Opening reward battles must have no deadline.");
            Assert.That(controller.maps.ActiveBoard, Is.EqualTo(controller.Campaign.CurrentBoard));
            Assert.That(controller.Model.Terrain.Regions, Is.EqualTo(controller.maps.ActiveMap.terrain.regions));
            Assert.That(FormationBattleModel.Width,Is.EqualTo(22));
            Assert.That(FormationBattleModel.Height,Is.EqualTo(8));
            Assert.That(FormationBattleModel.DeploymentColumns,Is.EqualTo(10));
            controller.SetMarketVisible(false);controller.SetFormationView(true);yield return null;
            Assert.That(controller.MarketVisible,Is.False,"The finite preparation shop can collapse to reveal the normal sized board.");
            Assert.That(controller.ViewingDefenders,Is.True);
            controller.SetFormationView(false);yield return null;
            Assert.That(controller.ViewingDefenders,Is.False);
        }

        delegate bool ItemTilePoint(int instance, out Vector2 point);
        delegate bool EquippedSlot(int instance, out Rect slot);

        IEnumerator OpenInspectionFixture()
        {
            FormationShopSession.StartNew(20261117, fullCampaign: true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline = Time.realtimeSinceStartupAsDouble + 120;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                controller = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
                if (controller?.Ready == true) break;
                yield return null;
            }
            Assert.That(controller?.Ready, Is.True);
            var openFixture = controller.GetType().GetMethod("OpenEconomyFixture", BindingFlags.Instance | BindingFlags.NonPublic);
            yield return (IEnumerator)openFixture.Invoke(controller, new object[] { false, false });
            controller.SetMarketVisible(false);
            deadline = Time.realtimeSinceStartupAsDouble + 5;
            while (controller.ShopPanelTransitioning && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.ShopPanelTransitioning, Is.False);
        }

        [UnityTest]
        public IEnumerator EquipmentRecipePreviewUsesActualEligibleMaterialInstances()
        {
            yield return OpenInspectionFixture();

            const BindingFlags nonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(FormationBattleController);
            var pointer = (Func<EventType, Vector2, bool>)type.GetMethod("ProcessFormationEquipmentPointer", nonPublic)
                .CreateDelegate(typeof(Func<EventType, Vector2, bool>), controller);
            var tilePoint = (ItemTilePoint)type.GetMethod("TryEquipmentTilePoint", nonPublic)
                .CreateDelegate(typeof(ItemTilePoint), controller);
            var highlights = (Func<int, bool>)type.GetMethod("FormationEquipmentRecipeHighlights", nonPublic)
                .CreateDelegate(typeof(Func<int, bool>), controller);
            var recipeRows = type.GetProperty("FormationEquipmentRecipeRows", nonPublic);
            var inspectedItem = type.GetProperty("FormationInspectedItemId", nonPublic);
            var recipeItem = type.GetProperty("FormationRecipeInspectedKey", nonPublic);
            var openRecipeItem = (Func<string, bool>)type.GetMethod("OpenFormationRecipeItem", nonPublic)
                .CreateDelegate(typeof(Func<string, bool>), controller);
            var dismiss = type.GetMethod("DismissFormationInteraction", nonPublic);
            var run = controller.Campaign;
            Assert.That(run.Inventory, Is.Empty);

            Vector2 Point(FormationCampaignRun.ItemInstance item)
            {
                Assert.That(tilePoint(item.Instance, out var point), Is.True);
                return point;
            }

            void Click(FormationCampaignRun.ItemInstance item)
            {
                var point = Point(item);
                Assert.That(pointer(EventType.MouseDown, point), Is.True);
                Assert.That(pointer(EventType.MouseUp, point), Is.True);
                Assert.That(inspectedItem.GetValue(controller), Is.EqualTo(item.Instance));
            }

            (string Material, string Result, bool Available) Row(string key)
            {
                var rows = (IEnumerable<(string Material, string Result, bool Available)>)recipeRows.GetValue(controller);
                return rows.Single(row => row.Material == key);
            }

            var first = run.AddItem("A");
            var second = run.AddItem("B");
            var red = run.AddItem("赤宝石");
            var blue = run.AddItem("蓝宝石");
            var complete = run.AddItem("AB");
            var prior = run.AllEquipment.Select(item => (item.Instance, item.Key, item.Owner)).ToArray();
            int gold = controller.Shop.Gold;

            Click(first);
            Assert.That(Row("A"), Is.EqualTo(("A", "AA", false)), "One component cannot combine with itself.");
            Assert.That(Row("B"), Is.EqualTo(("B", "AB", true)));
            Assert.That(Row("C"), Is.EqualTo(("C", "AC", false)), "Unavailable recipes remain discoverable.");
            Assert.That(Row("赤宝石").Available, Is.True);
            Assert.That(Row("蓝宝石").Available, Is.True);
            Assert.That(highlights(first.Instance), Is.False);
            Assert.That(highlights(second.Instance), Is.True);
            Assert.That(highlights(red.Instance), Is.True);
            Assert.That(highlights(blue.Instance), Is.True);
            Assert.That(highlights(complete.Instance), Is.False);

            var missingRecipe = Row("C");
            Assert.That(openRecipeItem("DE"), Is.False, "Only materials and results in the selected recipe list can open.");
            Assert.That(openRecipeItem(missingRecipe.Material), Is.True);
            Assert.That(recipeItem.GetValue(controller), Is.EqualTo("C"), "A missing material opens its own details.");
            Assert.That(inspectedItem.GetValue(controller), Is.EqualTo(first.Instance));
            Assert.That(highlights(second.Instance), Is.True, "Opening details preserves the recipe source and matches.");
            dismiss.Invoke(controller, null);
            Assert.That(recipeItem.GetValue(controller), Is.Null);
            Assert.That(Row("C"), Is.EqualTo(missingRecipe), "Closing an item returns to the same recipe list.");

            Assert.That(openRecipeItem(missingRecipe.Result), Is.True);
            Assert.That(recipeItem.GetValue(controller), Is.EqualTo("AC"), "A missing product opens its own details.");
            Assert.That(run.AllEquipment.Select(item => (item.Instance, item.Key, item.Owner)), Is.EqualTo(prior));
            Assert.That(controller.Shop.Gold, Is.EqualTo(gold));
            dismiss.Invoke(controller, null);
            Assert.That(recipeItem.GetValue(controller), Is.Null, "Escape closes the inner detail first.");
            Assert.That(inspectedItem.GetValue(controller), Is.EqualTo(first.Instance));
            Assert.That(highlights(second.Instance), Is.True);
            dismiss.Invoke(controller, null);
            Assert.That(inspectedItem.GetValue(controller), Is.Zero, "The next Escape closes the preview.");
            Click(first);

            var duplicate = run.AddItem("A");
            Assert.That(Row("A").Available, Is.True);
            Assert.That(highlights(duplicate.Instance), Is.True);
            Click(red);
            Assert.That(Row("A").Result, Is.EqualTo("徽章:整合:A"));
            Assert.That(Row("A").Available, Is.True);

            run.AddItem("徽章:整合");
            run.AddItem("徽章:整合");
            Assert.That(Row("A").Available, Is.False, "The badge limit is reflected in an already open preview.");
            Assert.That(highlights(first.Instance), Is.False);
            Assert.That(highlights(duplicate.Instance), Is.False);
            Assert.That(highlights(blue.Instance), Is.False);
            Click(blue);
            Assert.That(Row("A").Result, Is.EqualTo("徽章:连击:A"));
            Assert.That(Row("A").Available, Is.True, "Capping a red gem badge does not disable a blue gem recipe.");

            dismiss.Invoke(controller, null);
            Assert.That(inspectedItem.GetValue(controller), Is.Zero);
            Assert.That(highlights(first.Instance), Is.False);
            var source = Point(first);
            var target = Point(second);
            Assert.That(pointer(EventType.MouseDown, source), Is.True);
            Assert.That(pointer(EventType.MouseDrag, target), Is.True);
            Assert.That(pointer(EventType.MouseUp, target), Is.True);
            Assert.That((bool)type.GetProperty("EquipmentCombinationPending", nonPublic).GetValue(controller), Is.True);
            Assert.That(run.Inventory.Any(item => item.Instance == first.Instance), Is.True);
            Assert.That(run.Inventory.Any(item => item.Instance == second.Instance), Is.True);
            Assert.That(type.GetMethod("ConfirmFormationEquipmentCombination", nonPublic).Invoke(controller, null), Is.True);
            Assert.That(run.Inventory.Any(item => item.Instance == first.Instance), Is.False);
            Assert.That(run.Inventory.Any(item => item.Instance == second.Instance), Is.False);
            Assert.That(run.Inventory.Count(item => item.Key == "AB"), Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator TraitMemberInspectionPreservesTraitAndSupportsOwnedAndMissingCards()
        {
            yield return OpenInspectionFixture();

            var type = typeof(FormationBattleController);
            const BindingFlags nonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
            var inspect = type.GetMethod("ToggleFormationTraitMemberInspection", nonPublic);
            var equippedSlot = (EquippedSlot)type.GetMethod("TryFormationInspectedEquipmentSlot", nonPublic)
                .CreateDelegate(typeof(EquippedSlot), controller);
            var traitScroll = type.GetField("formationTraitDetailScroll", nonPublic);
            var dismiss = type.GetMethod("DismissFormationInteraction", nonPublic);
            Assert.That(controller.InspectFormationTrait("提词"), Is.True);
            var members = controller.SelectedFormationTrait.Members;
            var deployed = members.First(member => member.State == FormationTraitMemberState.Lineup);
            var missing = members.First(member => member.State == FormationTraitMemberState.Missing);
            var gear = controller.Campaign.AddItem("AA");
            Assert.That(controller.Campaign.Equip(gear.Instance, deployed.Instance).Success, Is.True);
            var original = controller.Shop.Bench.Select(piece => (piece.Instance, piece.Star)).ToArray();
            int gold = controller.Shop.Gold;
            var scrollPosition = new Vector2(0, 94);
            traitScroll.SetValue(controller, scrollPosition);

            inspect.Invoke(controller, new object[] { deployed });
            Assert.That(controller.FormationInspectedCardId, Is.EqualTo(deployed.CardId));
            Assert.That(controller.SelectedFormationTraitId, Is.EqualTo("提词"));
            Assert.That(traitScroll.GetValue(controller), Is.EqualTo(scrollPosition));
            Assert.That(equippedSlot(gear.Instance, out var slot), Is.True);
            Assert.That(slot.width, Is.GreaterThan(0));

            inspect.Invoke(controller, new object[] { missing });
            Assert.That(controller.FormationInspectedCardId, Is.EqualTo(missing.CardId));
            Assert.That(controller.FormationTraitDetailsOpen, Is.True);
            Assert.That(equippedSlot(gear.Instance, out _), Is.False);
            Assert.That(controller.Shop.Bench.Select(piece => (piece.Instance, piece.Star)), Is.EqualTo(original));
            Assert.That(controller.Shop.Gold, Is.EqualTo(gold));

            inspect.Invoke(controller, new object[] { missing });
            Assert.That(controller.FormationInspectedCardId, Is.Null);
            Assert.That(controller.FormationTraitDetailsOpen, Is.True);
            inspect.Invoke(controller, new object[] { deployed });
            dismiss.Invoke(controller, null);
            Assert.That(controller.FormationInspectedCardId, Is.Null);
            Assert.That(controller.FormationTraitDetailsOpen, Is.True);
            dismiss.Invoke(controller, null);
            Assert.That(controller.FormationTraitDetailsOpen, Is.False);

            Assert.That(controller.InspectFormationTrait("提词"), Is.True);
            inspect.Invoke(controller, new object[] { deployed });
            controller.StartBattle();
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting));
            Assert.That(controller.FormationInspectedCardId, Is.Null);
            Assert.That(controller.FormationTraitDetailsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator EquipmentRailCanInspectAndDragToFieldAndBench()
        {
            FormationShopSession.StartNew(20261117, fullCampaign: true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            double deadline = Time.realtimeSinceStartupAsDouble + 600;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            {
                controller = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
                if (controller != null && controller.Ready) break;
                yield return null;
            }
            Assert.That(controller?.Ready, Is.True);
            yield return WaitForOpeningDelivery(controller);
            for (int i = 0; controller.Campaign.HasBlockingChoice; i++)
            {
                Assert.That(i, Is.LessThan(15));
                Assert.That(controller.ChooseCampaignOption(0).Success, Is.True);
            }

            var startingArmy = controller.Shop.Bench.ToArray();
            int onBoard = startingArmy[0].Instance;
            int inReserve = startingArmy[1].Instance;
            int fullReserve = startingArmy[2].Instance;
            Assert.That(controller.MovePiece(onBoard, true, 0).Success, Is.True);
            controller.SetMarketVisible(false);
            controller.SetFormationView(false);
            deadline = Time.realtimeSinceStartupAsDouble + 600;
            while ((!controller.RosterArtReady || controller.ShopPanelTransitioning) &&
                   Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(controller.RosterArtReady, Is.True);
            Assert.That(controller.ShopPanelTransitioning, Is.False);

            // Grant fixed samples to exercise the UI independently of the random reward pool.
            var fieldItem = controller.Campaign.AddItem("AB");
            var reserveItem = controller.Campaign.AddItem("D");
            var gem = controller.Campaign.AddItem("赤宝石");
            foreach (var key in new[] { "A", "B", "C" })
                Assert.That(controller.Campaign.Equip(controller.Campaign.AddItem(key).Instance, fullReserve).Success, Is.True);
            var originalPositions = controller.Model.Units.Select(unit => (unit.Instance, unit.Spawn)).ToArray();
            int gold = controller.Shop.Gold;

            const BindingFlags nonPublic = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(FormationBattleController);
            var equipmentPointer = (Func<EventType, Vector2, bool>) type
                .GetMethod("ProcessFormationEquipmentPointer", nonPublic)
                .CreateDelegate(typeof(Func<EventType, Vector2, bool>), controller);
            var equipmentTilePoint = (ItemTilePoint) type.GetMethod("TryEquipmentTilePoint", nonPublic)
                .CreateDelegate(typeof(ItemTilePoint), controller);
            var inspectedItem = type.GetProperty("FormationInspectedItemId", nonPublic);
            var detailsRect = type.GetProperty("FormationEquipmentDetailsRect", nonPublic);
            var hover = type.GetProperty("FormationEquipmentHover", nonPublic);
            var feedback = type.GetProperty("FormationEquipmentFeedback", nonPublic);
            var dismissInteraction = type.GetMethod("DismissFormationInteraction", nonPublic);

            (int Owner, bool Allowed, string Message) Hover() =>
                ((int, bool, string)) hover.GetValue(controller);

            (int Item, int Owner, bool Equipped) Feedback() =>
                ((int, int, bool)) feedback.GetValue(controller);

            void DragOver(int item, Vector2 destination)
            {
                Assert.That(equipmentTilePoint(item, out var source), Is.True, "The item must be visible on the equipment rail.");
                Assert.That(equipmentPointer(EventType.MouseDown, source), Is.True);
                Assert.That(equipmentPointer(EventType.MouseDrag, destination), Is.True);
            }

            Assert.That(equipmentTilePoint(fieldItem.Instance, out var railPoint), Is.True);
            Assert.That(equipmentPointer(EventType.MouseDown, railPoint), Is.True);
            Assert.That(equipmentPointer(EventType.MouseUp, railPoint), Is.True);
            Assert.That(inspectedItem.GetValue(controller), Is.EqualTo(fieldItem.Instance));
            Assert.That(((Rect) detailsRect.GetValue(controller)).width, Is.GreaterThan(0));
            Assert.That(fieldItem.Owner, Is.Zero, "Inspecting an inventory item must leave it unequipped.");

            var bodyPoint = controller.FormationPieceRect(onBoard).center;
            var reservePoint = controller.FormationPieceRect(inReserve).center;
            var fullReservePoint = controller.FormationPieceRect(fullReserve).center;
            var emptySlotPoint = FormationBattleController.FormationReserveRect(controller.Session.Seats.FirstEmpty(false, 10)).center;
            Assert.That(FormationBattleController.BoardInputRect.Contains(bodyPoint), Is.True);
            DragOver(fieldItem.Instance, bodyPoint);
            Assert.That(Hover().Owner, Is.EqualTo(onBoard));
            Assert.That(Hover().Allowed, Is.True);
            Assert.That(fieldItem.Owner, Is.Zero, "Hovering leaves the equipment in inventory.");
            Assert.That(equipmentPointer(EventType.MouseDrag, emptySlotPoint), Is.True);
            Assert.That(Hover().Owner, Is.Zero, "Moving off the character removes its preview.");
            Assert.That(equipmentPointer(EventType.MouseDrag, bodyPoint), Is.True);
            Assert.That(equipmentPointer(EventType.MouseUp, bodyPoint), Is.True);
            Assert.That(fieldItem.Owner, Is.EqualTo(onBoard));
            Assert.That(Hover().Owner, Is.Zero);
            Assert.That(Feedback(), Is.EqualTo((fieldItem.Instance, onBoard, true)));
            Assert.That(equipmentTilePoint(fieldItem.Instance, out _), Is.False);

            DragOver(reserveItem.Instance, emptySlotPoint);
            Assert.That(Hover().Owner, Is.Zero);
            Assert.That(equipmentPointer(EventType.MouseUp, emptySlotPoint), Is.True);
            Assert.That(Feedback(), Is.EqualTo((reserveItem.Instance, 0, false)));
            Assert.That(reserveItem.Owner, Is.Zero, "An empty reserve seat cannot receive equipment.");

            DragOver(reserveItem.Instance, fullReservePoint);
            Assert.That(Hover().Owner, Is.EqualTo(fullReserve));
            Assert.That(Hover().Allowed, Is.False);
            Assert.That(Hover().Message, Does.Contain("三件"));
            Assert.That(equipmentPointer(EventType.MouseUp, fullReservePoint), Is.True);
            Assert.That(Feedback(), Is.EqualTo((reserveItem.Instance, fullReserve, false)));
            Assert.That(reserveItem.Owner, Is.Zero);
            Assert.That(controller.Campaign.Equipment(fullReserve).Count, Is.EqualTo(3));

            DragOver(gem.Instance, reservePoint);
            Assert.That(Hover().Owner, Is.EqualTo(inReserve));
            Assert.That(Hover().Allowed, Is.False);
            Assert.That(equipmentPointer(EventType.MouseUp, reservePoint), Is.True);
            Assert.That(gem.Owner, Is.Zero, "A gem is a crafting material and must stay in inventory.");

            DragOver(reserveItem.Instance, reservePoint);
            Assert.That(Hover().Owner, Is.EqualTo(inReserve));
            Assert.That(Hover().Allowed, Is.True);
            dismissInteraction.Invoke(controller, null);
            Assert.That(Hover().Owner, Is.Zero);
            Assert.That(Feedback(), Is.EqualTo((reserveItem.Instance, 0, false)));
            Assert.That(equipmentPointer(EventType.MouseUp, reservePoint), Is.False);
            Assert.That(reserveItem.Owner, Is.Zero, "Escape cancels a legal hover before releasing the button.");

            DragOver(reserveItem.Instance, reservePoint);
            Assert.That(reserveItem.Owner, Is.Zero);
            Assert.That(equipmentPointer(EventType.MouseUp, reservePoint), Is.True);
            Assert.That(reserveItem.Owner, Is.EqualTo(inReserve));
            Assert.That(Feedback(), Is.EqualTo((reserveItem.Instance, inReserve, true)));
            Assert.That(controller.Model.Units.Select(unit => (unit.Instance, unit.Spawn)), Is.EqualTo(originalPositions));
            Assert.That(controller.Shop.Gold, Is.EqualTo(gold));

            controller.ProcessPointer(EventType.MouseDown, reservePoint);
            controller.ProcessPointer(EventType.MouseUp, reservePoint);
            Assert.That(controller.FormationInspectedCardId, Is.EqualTo(startingArmy[1].Id));
            var tryEquippedSlot = (EquippedSlot) type.GetMethod("TryFormationInspectedEquipmentSlot", nonPublic)
                .CreateDelegate(typeof(EquippedSlot), controller);
            Assert.That(tryEquippedSlot(reserveItem.Instance, out var equippedSlot), Is.True);
            Assert.That(tryEquippedSlot(fieldItem.Instance, out _), Is.False);
            type.GetMethod("ToggleFormationEquipmentDetails", nonPublic)
                .Invoke(controller, new object[] { reserveItem.Instance, equippedSlot });
            Assert.That(inspectedItem.GetValue(controller), Is.EqualTo(reserveItem.Instance));
            Assert.That(((Rect) detailsRect.GetValue(controller)).width, Is.GreaterThan(0));
            Assert.That(controller.FormationInspectedCardId, Is.EqualTo(startingArmy[1].Id));

            controller.StartBattle();
            Assert.That(controller.Model.Phase, Is.EqualTo(FormationPhase.Fighting));
            Assert.That(inspectedItem.GetValue(controller), Is.EqualTo(0));
            Assert.That(Hover().Owner, Is.Zero);
            Assert.That(Feedback().Item, Is.Zero);
            Assert.That(equipmentPointer(EventType.MouseDown, railPoint), Is.False);
            Assert.That(controller.Campaign.Equipment(onBoard).Single().Instance, Is.EqualTo(fieldItem.Instance));
            Assert.That(controller.Campaign.Equipment(inReserve).Single().Instance, Is.EqualTo(reserveItem.Instance));
        }
    }
}
