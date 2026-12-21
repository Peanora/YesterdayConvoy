using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationAchievementPlayModeTests
    {
        const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        const string CompendiumPrefs = "YesterdayConvoy.FormationCompendiumDiscovery.v1";
        static readonly Type ControllerType = typeof(FormationBattleController);
        static readonly Type ArchiveType = ControllerType.Assembly.GetType("YesterdayConvoy.FormationAchievementArchive", true);
        static readonly Type AchievementIdType = ControllerType.Assembly.GetType("YesterdayConvoy.FormationAchievementId", true);
        static readonly Type CatalogType = ControllerType.Assembly.GetType("YesterdayConvoy.FormationAchievements", true);

        [UnityTest]
        public IEnumerator FormalBlueGateVictoryRevealsTheStampAndRecordsItInTheTitleBook()
        {
            var savedSession = FormationShopSession.Current;
            bool hadCompendium = PlayerPrefs.HasKey(CompendiumPrefs);
            string savedCompendium = PlayerPrefs.GetString(CompendiumPrefs);
            FormationBattleController board = null;
            try
            {
                FormationShopSession.StartNew(20261204, fullCampaign: true);
                yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
                yield return WaitFor(() =>
                {
                    board = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
                    return board != null && board.Ready;
                }, 100, "The normal FormationBattle scene must finish loading.");

                var archive = Activator.CreateInstance(ArchiveType, Members, null, new object[] { null }, null);
                ControllerType.GetField("formationAchievementArchive", Members).SetValue(board, archive);
                ControllerType.GetField("formationProgress", Members).SetValue(board, new FormationDifficultyProgress());

                Call(board, "OpenFormationStart", 1);
                Call(board, "OpenFormationAchievements");
                Assert.That(State<bool>(board, "FormationAchievementsVisible"), Is.True);
                Assert.That(State<int>(archive, "Count"), Is.Zero);
                const BindingFlags staticMembers = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
                var catalog = (IEnumerable)CatalogType.GetProperty("All", staticMembers).GetValue(null);
                // Removed achievements keep their legacy save IDs but no longer occupy a title slot.
                var retired = new[] { "Foresight", "Miracle", "PopulationGear" }
                    .Select(id => Convert.ToInt32(Enum.Parse(AchievementIdType, id))).ToHashSet();
                var actual = catalog.Cast<object>().Select(item => Convert.ToInt32(State<object>(item, "Id")));
                Assert.That(actual.OrderBy(id => id), Is.EqualTo(Enumerable.Range(1, 54).Where(id => !retired.Contains(id))));
                yield return Capture("01-title-achievements-locked");
                Call(board, "CloseFormationAchievements");
                Assert.That(State<bool>(board, "FormationAchievementsVisible"), Is.False);
                Assert.That(Call(board, "LaunchFormationDifficulty", 1), Is.True);

                yield return FormationFullGameSceneTests.WaitForOpeningDelivery(board);
                yield return ResolveDecisions(board);
                var run = board.Campaign;
                Assert.That(run.RankedDifficulty, Is.True);
                Assert.That(run.IsPractice, Is.False);
                var carry = FormationCampaignRules.Find("B08");
                Assert.That(board.Shop.GrantAtLeast(carry.CardId, 3).Success, Is.True,
                    "The fixture takes real copies from the finite pool for a reliable battle, without editing any combat statistic.");
                board.Session.ApplyTo(board.Model);
                var carryPiece = board.Shop.Bench.Single(piece => piece.Id == carry.CardId);
                Assert.That(board.MovePiece(carryPiece.Instance, true, 0).Success, Is.True);
                foreach (var starter in board.Shop.Bench.Where(piece => piece != carryPiece).Take(2).ToArray())
                {
                    int slot = board.Session.Seats.FirstEmpty(true, board.Shop.PopulationCap);
                    Assert.That(board.MovePiece(starter.Instance, true, slot).Success, Is.True);
                }
                board.Shop.Validate();

                foreach (string rewardNode in new[] { "1-1", "1-2" })
                {
                    Assert.That(run.CurrentNode.Id, Is.EqualTo(rewardNode));
                    yield return WaitFor(() => board.RosterArtReady, 100, "Starting lineup art must be ready.");
                    board.StartBattle();
                    Assert.That(board.Model.Phase, Is.EqualTo(FormationPhase.Fighting));
                    yield return ReachBlueGate(board);
                    yield return WaitFor(() => run.NodeSettled, 6, "The reward victory must settle.");
                    Assert.That(State<int>(archive, "Count"), Is.Zero,
                        "Reward battles should not unlock a victory, full interest, or five-cost-star achievement.");
                    Assert.That(State<bool>(board, "FormationAchievementToastVisible"), Is.False);
                    Assert.That(board.ContinueCampaign(), Is.True);
                }

                Assert.That(run.CurrentNode.Id, Is.EqualTo("1-3"));
                yield return ResolveDecisions(board);
                var starters = board.Session.Seats.Lineup(board.Shop.Bench).ToArray();
                Assert.That(starters, Has.Length.EqualTo(3));
                var advancedGear = FormationCampaignRules.AllItems.Take(starters.Length).ToArray();
                for (int index = 0; index < starters.Length; index++)
                {
                    var item = run.AddItem(advancedGear[index].Id);
                    var equip = board.Session.UseItem(item.Instance, starters[index].Instance);
                    Assert.That(equip.Success, Is.True, equip.Message);
                }
                Assert.That(ReadRecord(archive, "ThreeEquipped"), Is.Null,
                    "The loaded roster still has to win a scored battle.");

                int interestTarget = board.Shop.InterestCap * board.Shop.InterestDivisor;
                board.Shop.AddGold(Math.Max(0, interestTarget - board.Shop.Gold));
                yield return WaitFor(() => board.RosterArtReady, 100, "Current opponents and lineup need their real art.");
                Assert.That(Call(board, "StartFormationBattleOpening"), Is.True);
                yield return WaitFor(() => !State<bool>(board, "FormationBattleOpeningActive"), 10,
                    "The normal battle opening must finish before the model is advanced.");
                yield return ReachBlueGate(board);
                yield return WaitFor(() => run.NodeSettled, 6, "The scored victory must settle through the controller.");
                Assert.That(board.Session.LastReward.Interest, Is.EqualTo(board.Shop.InterestCap));
                Assert.That(ReadRecord(archive, "FirstWin"), Is.Not.Null);
                Assert.That(ReadRecord(archive, "FullInterest"), Is.Not.Null);
                Assert.That(ReadRecord(archive, "FiveCostStar"), Is.Not.Null);
                Assert.That(ReadRecord(archive, "ThreeEquipped"), Is.Not.Null);
                Assert.That(State<bool>(board, "CampaignSettlementActionsVisible"), Is.False);
                Assert.That(State<bool>(board, "FormationAchievementToastVisible"), Is.False,
                    "The stamp must wait for the settlement reveal.");

                yield return WaitFor(() => State<bool>(board, "FormationAchievementToastVisible"), 7,
                    "The real settlement must produce the live achievement effect.");
                Assert.That(State<bool>(board, "CampaignSettlementActionsVisible"), Is.True);
                Assert.That(State<int>(board, "FormationAchievementNoticeCount"), Is.GreaterThanOrEqualTo(4),
                    "The four unlocks from this settlement must appear in one notice.");
                var notice = (IEnumerable)ControllerType.GetField("formationAchievementNotice", Members).GetValue(board);
                Assert.That(notice.Cast<object>().Select(id => id.ToString()), Does.Contain("ThreeEquipped"),
                    "The merged notice includes the newly added achievement.");
                string captures = Environment.GetEnvironmentVariable("YESTERDAY_CONVOY_ACHIEVEMENT_CAPTURE");
                if (!string.IsNullOrWhiteSpace(captures) && !Application.isBatchMode)
                {
                    for (int frame = 0; frame < 12; frame++)
                    {
                        yield return Capture($"02-stamp-{frame:D2}");
                        yield return new WaitForSecondsRealtime(.045f);
                    }
                }
                Assert.That(State<bool>(board, "FormationAchievementToastVisible"), Is.True);
                Assert.That(State<Rect>(board, "FormationAchievementToastRect").width, Is.GreaterThan(0));
                yield return Capture("03-settled-stamp");

                int notices = State<int>(board, "FormationAchievementNoticeCount");
                Call(board, "ToggleBattleReview");
                yield return null;
                Assert.That(State<bool>(board, "BattleReviewVisible"), Is.True);
                yield return Capture("03b-review");
                Assert.That(State<bool>(board, "FormationAchievementToastVisible"), Is.False,
                    "A new achievement must not cover the selected fighter's timeline.");
                Call(board, "ToggleBattleReview");
                yield return null;
                Assert.That(State<bool>(board, "BattleReviewVisible"), Is.False);
                Assert.That(State<bool>(board, "FormationAchievementToastVisible"), Is.True);
                Assert.That(State<int>(board, "FormationAchievementNoticeCount"), Is.EqualTo(notices));
                yield return Capture("03c-return-to-stamp");

                Call(board, "OpenFormationStart", 1);
                Call(board, "OpenFormationAchievements");
                Assert.That(State<bool>(board, "FormationAchievementsVisible"), Is.True);
                Assert.That(State<int>(archive, "Count"), Is.GreaterThanOrEqualTo(4));
                Assert.That(board.Campaign, Is.SameAs(run));
                Assert.That(run.CurrentNode.Id, Is.EqualTo("1-3"));
                yield return Capture("04-title-achievements-earned");
            }
            finally
            {
                if (board != null) board.enabled = false;
                typeof(FormationShopSession).GetProperty("Current", BindingFlags.Public | BindingFlags.Static).SetValue(null, savedSession);
                if (hadCompendium) PlayerPrefs.SetString(CompendiumPrefs, savedCompendium);
                else PlayerPrefs.DeleteKey(CompendiumPrefs);
                PlayerPrefs.Save();
            }
        }

        static IEnumerator ResolveDecisions(FormationBattleController board)
        {
            for (int i = 0; board.Campaign.HasBlockingChoice && i < 10; i++)
            {
                var result = board.ChooseCampaignOption(0);
                Assert.That(result.Success, Is.True, result.Message);
                yield return null;
            }
            Assert.That(board.Campaign.HasBlockingChoice, Is.False);
            yield return WaitFor(() => !State<bool>(board, "FormationDecisionClosing"), 6, "The decision drawer must close.");
        }

        static IEnumerator ReachBlueGate(FormationBattleController board)
        {
            var model = board.Model;
            bool Active() => model.Phase is FormationPhase.Fighting or FormationPhase.Exiting;
            for (int slice = 0; Active() && slice < 300; slice++)
            {
                for (int step = 0; Active() && step < 10; step++) model.Advance(.15f);
                yield return null;
            }
            Assert.That(model.Phase, Is.EqualTo(FormationPhase.Won));
            Assert.That(model.RemainingDefenders, Is.Zero);
            Assert.That(model.Units.Any(unit => unit.Enabled && unit.Alive && unit.Position.x >= FormationBattleModel.Width - 1 - .001f), Is.True,
                "A surviving recruited actor must really reach the blue gate.");
        }

        static IEnumerator WaitFor(Func<bool> condition, float seconds, string message)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + seconds;
            while (!condition() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(condition(), Is.True, message);
        }

        static IEnumerator Capture(string filename)
        {
            string output = Environment.GetEnvironmentVariable("YESTERDAY_CONVOY_ACHIEVEMENT_CAPTURE");
            if (string.IsNullOrWhiteSpace(output) || Application.isBatchMode ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
            yield return new WaitForEndOfFrame();
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(image, Is.Not.Null);
            try
            {
                Directory.CreateDirectory(output);
                File.WriteAllBytes(Path.Combine(output, filename + ".png"), image.EncodeToPNG());
            }
            finally { UnityEngine.Object.Destroy(image); }
        }

        static object ReadRecord(object archive, string id) => Call(archive, "Get", Enum.Parse(AchievementIdType, id));

        static object Call(object target, string name, params object[] args) =>
            target.GetType().GetMethod(name, Members).Invoke(target, args);

        static T State<T>(object target, string name) =>
            (T)target.GetType().GetProperty(name, Members).GetValue(target);
    }
}
