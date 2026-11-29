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
    public sealed class FormationLineupGuidePlayModeTests
    {
        const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Type Controller = typeof(FormationBattleController);

        [UnityTest]
        public IEnumerator TitleEditorAndPreparationUseTheSameRecommendations()
        {
            FormationShopSession.StartNew(20261117, fullCampaign: true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            var board = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
            Assert.That(board, Is.Not.Null);
            yield return WaitUntil(() => board.Ready, "The official formation scene did not load.");

            var libraryField = Controller.GetField("lineupGuideLibrary", PrivateInstance);
            string stored = null;
            var library = Activator.CreateInstance(libraryField.FieldType,
                new Func<string>(() => stored), new Action<string>(json => stored = json));
            libraryField.SetValue(board, library);

            Invoke(board, "OpenFormationStart", new object[] { null });
            Invoke(board, "OpenFormationLineupGuide", true);
            Assert.That(ReadProperty<bool>(board, "FormationStartOverlayVisible"), Is.True);
            Assert.That(ReadField<string>(board, "lineupGuideViewed"), Is.EqualTo("snow-control"));
            yield return Capture("01-title-guide");
            var section = Controller.GetField("lineupGuideSection", PrivateInstance);
            foreach (var (index, name) in new[] { (1, "01a-equipment"), (2, "01b-transition"), (3, "01c-operation") })
            {
                section.SetValue(board, index);
                yield return Capture(name);
            }
            section.SetValue(board, 0);

            var guideDraft = CallLibrary(library, "CreateDraft", (object)null);
            var draftType = guideDraft.GetType();
            draftType.GetField("Name").SetValue(guideDraft, "攻略回归演示");
            draftType.GetField("FinalCards").SetValue(guideDraft, new[] { "SLUG" });
            draftType.GetField("TransitionCards").SetValue(guideDraft, new[] { "M03" });
            draftType.GetField("Equipment").SetValue(guideDraft, "成型主C使用远征行囊。");
            draftType.GetField("Operation").SetValue(guideDraft, "等待足够的人口再切换。");
            Controller.GetField("lineupGuideDraft", PrivateInstance).SetValue(board, guideDraft);
            yield return Capture("02-title-editor");

            Assert.That(CallLibrary(library, "SaveCustom", guideDraft), Is.True);
            var guideId = (string)draftType.GetField("Id").GetValue(guideDraft);
            Invoke(board, "CloseLineupGuideEditor", guideId);
            Assert.That(ReadField<bool>(board, "lineupGuideShowCustom"), Is.True);
            Assert.That(ReadField<string>(board, "lineupGuideViewed"), Is.EqualTo(guideId));
            Assert.That(CallLibrary(library, "Select", guideId), Is.True);
            yield return Capture("03-saved-custom-guide");

            Invoke(board, "BackFromFormationLineupGuide");
            Assert.That(Invoke(board, "LaunchFormationDifficulty", 1), Is.True);
            yield return WaitUntil(() => !ReadProperty<bool>(board, "FormationBoardUnfoldActive") &&
                !board.Campaign.OpeningRewardsPending && board.Campaign.Choices.Count > 0,
                "The official opening never reached the preplan choice.");
            for (int choice = 0; choice < 8 && board.Campaign.Choices.Count > 0; choice++)
            {
                Assert.That(board.ChooseCampaignOption(0).Success, Is.True);
                yield return null;
            }
            yield return WaitUntil(() => ReadProperty<bool>(board, "FormationGuideAvailable"),
                "The official preparation guide did not become available.");

            var offers = board.Shop.Offers.Where(id => id != null).Distinct().ToArray();
            Assert.That(offers.Length, Is.GreaterThanOrEqualTo(2));
            draftType.GetField("FinalCards").SetValue(guideDraft, new[] { offers[0] });
            draftType.GetField("TransitionCards").SetValue(guideDraft, new[] { offers[1] });
            Assert.That(CallLibrary(library, "SaveCustom", guideDraft), Is.True);
            Assert.That(CallLibrary(library, "Recommendation", offers[0]), Is.EqualTo(2));
            Assert.That(CallLibrary(library, "Recommendation", offers[1]), Is.EqualTo(1));

            board.SetMarketVisible(true);
            yield return WaitUntil(() => !board.ShopPanelTransitioning,
                "The shop drawer did not finish opening.");
            Invoke(board, "OpenFormationLineupGuide", false);
            Assert.That(ReadField<bool>(board, "formationLineupGuideOpen"), Is.True);
            Assert.That(ReadField<string>(board, "lineupGuideViewed"), Is.EqualTo(guideId));
            Assert.That(ReadProperty<bool>(board, "CampaignInteractionBlocked"), Is.True);
            var firstOffer = FormationBattleController.FormationOfferRect(0).center;
            int gold = board.Shop.Gold;
            board.ProcessPointer(EventType.MouseDown, firstOffer);
            board.ProcessPointer(EventType.MouseUp, firstOffer);
            Assert.That(board.Shop.Gold, Is.EqualTo(gold));
            yield return Capture("04-preparation-guide");

            Invoke(board, "BackFromFormationLineupGuide");
            Assert.That(ReadField<bool>(board, "formationLineupGuideOpen"), Is.False);
            Assert.That(ReadProperty<bool>(board, "CampaignInteractionBlocked"), Is.False);
            Assert.That(board.MarketVisible, Is.True);
            yield return Capture("05-shop-two-recommendation-colors");
            Assert.That(board.BuyOffer(0).Success, Is.True, "The normal offer must remain purchasable after closing the guide.");
        }

        static object Invoke(FormationBattleController board, string method, params object[] args) =>
            Controller.GetMethod(method, PrivateInstance).Invoke(board, args);

        static T ReadField<T>(FormationBattleController board, string field) =>
            (T)Controller.GetField(field, PrivateInstance).GetValue(board);

        static T ReadProperty<T>(FormationBattleController board, string property) =>
            (T)Controller.GetProperty(property, PrivateInstance).GetValue(board);

        static object CallLibrary(object library, string method, params object[] args) =>
            library.GetType().GetMethod(method).Invoke(library, args);

        static IEnumerator WaitUntil(Func<bool> predicate, string failMessage)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 90;
            while (!predicate() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(predicate(), Is.True, failMessage);
        }

        static IEnumerator Capture(string name)
        {
            string folder = Environment.GetEnvironmentVariable("YESTERDAY_CONVOY_GUIDE_CAPTURE");
            if (string.IsNullOrEmpty(folder)) yield break;
            yield return new WaitForEndOfFrame();
            var capture = ScreenCapture.CaptureScreenshotAsTexture();
            Assert.That(capture, Is.Not.Null);
            try
            {
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), capture.EncodeToPNG());
            }
            finally { UnityEngine.Object.Destroy(capture); }
        }
    }
}
