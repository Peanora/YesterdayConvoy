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
            string SelectedGuide() => (string)library.GetType().GetProperty("SelectedId").GetValue(library);

            Invoke(board, "OpenFormationStart", new object[] { null });
            Invoke(board, "OpenFormationLineupGuide", true);
            Assert.That(ReadProperty<bool>(board, "FormationStartOverlayVisible"), Is.True);
            Assert.That(ReadProperty<bool>(board, "FormationGuideAvailable"), Is.False);
            Assert.That(ReadField<string>(board, "lineupGuideViewed"), Is.EqualTo("snow-control"));
            Invoke(board, "OpenFormationLineupGuide", false);
            Assert.That(ReadField<bool>(board, "formationLineupGuideOpen"), Is.False);
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", "snow-control"), Is.False);
            Assert.That(SelectedGuide(), Is.Empty);
            yield return Capture("01-title-guide");
            Assert.That(ReadField<IList>(board, "lineupBookEntries").Count, Is.EqualTo(20));
            Invoke(board, "TurnLineupBookPage", 1);
            Assert.That(ReadField<int>(board, "lineupBookPage"), Is.EqualTo(1));
            Invoke(board, "SetLineupBookPopulation", 8);
            Assert.That(ReadField<IList>(board, "lineupBookEntries").Count, Is.EqualTo(10));
            Invoke(board, "SetLineupBookPopulation", 9);
            Assert.That(ReadField<IList>(board, "lineupBookEntries").Count, Is.EqualTo(10));
            Invoke(board, "TurnLineupBookPage", 3);
            Assert.That(ReadField<int>(board, "lineupBookPage"), Is.EqualTo(3), "The last partial page must remain reachable.");
            Invoke(board, "TurnLineupBookPage", 1);
            Assert.That(ReadField<int>(board, "lineupBookPage"), Is.EqualTo(3));
            Invoke(board, "SetLineupBookPopulation", 0);
            Invoke(board, "FocusLineupGuide", "snow-control");
            var section = Controller.GetField("lineupGuideSection", PrivateInstance);
            foreach (var (index, name) in new[] { (1, "01a-transition"), (2, "01b-operation") })
            {
                section.SetValue(board, index);
                yield return Capture(name);
            }
            section.SetValue(board, 0);
            Invoke(board, "OpenLineupGuideCharacter", "M14");
            Assert.That(ReadField<string>(board, "lineupGuideCharacter"), Is.EqualTo("M14"));
            yield return Capture("01c-character-detail");
            Controller.GetField("lineupGuideItem", PrivateInstance).SetValue(board, "CF");
            yield return Capture("01c-item-detail");
            Invoke(board, "BackFromFormationLineupGuide");
            Assert.That(ReadField<string>(board, "lineupGuideItem"), Is.Null);
            Assert.That(ReadField<string>(board, "lineupGuideCharacter"), Is.EqualTo("M14"),
                "Returning from an equipped item should reopen its character.");
            Invoke(board, "BackFromFormationLineupGuide");
            Assert.That(ReadProperty<bool>(board, "FormationStartOverlayVisible"), Is.True);
            Assert.That(ReadField<string>(board, "lineupGuideCharacter"), Is.Null.Or.Empty);
            Invoke(board, "FocusLineupGuide", "endgame-amiya-prompts");
            var late = CallLibrary(library, "Find", "endgame-amiya-prompts");
            var lateRoster = (string[])late.GetType().GetField("FinalCards").GetValue(late);
            Assert.That(lateRoster.Length, Is.EqualTo(9));
            Assert.That(lateRoster[0], Is.EqualTo("B12"));
            var stars = late.GetType().GetMethod("RecommendedStars", PrivateInstance | BindingFlags.Public);
            Assert.That(stars.Invoke(late, new object[] { "B12", true }), Is.EqualTo(2));
            yield return Capture("01d-nine-population");
            Invoke(board, "OpenLineupGuideCharacter", "B12");
            Assert.That(ReadField<string>(board, "lineupGuideCharacter"), Is.EqualTo("B12"));
            yield return Capture("01e-nine-population-character");
            Invoke(board, "BackFromFormationLineupGuide");
            Assert.That(ReadField<string>(board, "lineupGuideCharacter"), Is.Null.Or.Empty);
            Invoke(board, "FocusLineupGuide", "riftbeast-resonance");
            var lowCost = CallLibrary(library, "Find", "riftbeast-resonance");
            Assert.That(((string[])lowCost.GetType().GetField("FinalCards").GetValue(lowCost))[0], Is.EqualTo("B22"));
            Assert.That(stars.Invoke(lowCost, new object[] { "B22", true }), Is.EqualTo(3));
            yield return Capture("01f-three-star-carry");

            var guideDraft = CallLibrary(library, "CreateDraft", (object)null);
            var draftType = guideDraft.GetType();
            draftType.GetField("Name").SetValue(guideDraft, "攻略回归演示");
            draftType.GetField("FinalCards").SetValue(guideDraft, new[] { "SLUG" });
            draftType.GetField("TransitionCards").SetValue(guideDraft, new[] { "M03" });
            draftType.GetField("Equipment").SetValue(guideDraft, "较早写下的配装备忘。");
            SetGuideLoadout(guideDraft, "SLUG", "EE");
            draftType.GetField("Operation").SetValue(guideDraft, "等待足够的人口再切换。");
            Controller.GetField("lineupGuideDraft", PrivateInstance).SetValue(board, guideDraft);
            yield return Capture("02-title-editor");
            Invoke(board, "SelectLineupEditorGearOwner", "SLUG");
            yield return Capture("02b-role-loadout-editor");

            Assert.That(CallLibrary(library, "SaveCustom", guideDraft), Is.True);
            var guideId = (string)draftType.GetField("Id").GetValue(guideDraft);
            Invoke(board, "CloseLineupGuideEditor", guideId);
            Assert.That(ReadField<bool>(board, "lineupGuideShowCustom"), Is.True);
            Assert.That(ReadField<string>(board, "lineupGuideViewed"), Is.EqualTo(guideId));
            string savedCustom = stored;
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", guideId), Is.False);
            Assert.That(SelectedGuide(), Is.Empty);
            Assert.That(stored, Is.EqualTo(savedCustom), "Title browsing and editing cannot write an active guide.");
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
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", guideId), Is.False,
                "A guide must be opened from preparation before it can be applied.");
            var guideButton = (Rect)Controller.GetField("FormationGuideButtonRect", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            Assert.That(guideButton, Is.EqualTo(new Rect(1155, 20, 59, 36)));
            Assert.That(Invoke(board, "OperationsBlocksPoint", guideButton.center), Is.True);
            var badge = (Rect)Controller.GetField("CommanderPrepBadgeRect", BindingFlags.Static | BindingFlags.NonPublic)
                .GetValue(null);
            Assert.That(badge, Is.EqualTo(new Rect(643, 76, 155, 27)));
            Assert.That(Invoke(board, "OperationsBlocksPoint", badge.center), Is.EqualTo(board.Model.HasCommander));
            Assert.That(Invoke(board, "OperationsBlocksPoint", new Vector2(badge.xMax + 2, badge.center.y)), Is.False,
                "The gap next to the commander must pass pointer input to the board.");
            yield return Capture("03b-preparation-guide-entry");

            var offers = board.Shop.Offers.Where(id => id != null).Distinct().ToArray();
            Assert.That(offers.Length, Is.GreaterThanOrEqualTo(2));
            draftType.GetField("FinalCards").SetValue(guideDraft, new[] { offers[0] });
            draftType.GetField("TransitionCards").SetValue(guideDraft, new[] { offers[1] });
            Assert.That(CallLibrary(library, "SaveCustom", guideDraft), Is.True);
            Assert.That(CallLibrary(library, "Recommendation", offers[0]), Is.EqualTo(0));

            board.SetMarketVisible(true);
            yield return WaitUntil(() => !board.ShopPanelTransitioning,
                "The shop drawer did not finish opening.");
            Assert.That(Invoke(board, "OperationsBlocksPoint", badge.center), Is.False,
                "With the commander hidden, the badge must release pointer input.");
            Invoke(board, "OpenFormationLineupGuide", false);
            Assert.That(ReadField<bool>(board, "formationLineupGuideOpen"), Is.True);
            Invoke(board, "SwitchLineupGuideList", true);
            Assert.That(ReadField<string>(board, "lineupGuideViewed"), Is.EqualTo(guideId));
            Assert.That(ReadProperty<bool>(board, "CampaignInteractionBlocked"), Is.True);
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", guideId), Is.True);
            Assert.That(SelectedGuide(), Is.EqualTo(guideId));
            Assert.That(CallLibrary(library, "Recommendation", offers[0]), Is.EqualTo(2));
            Assert.That(CallLibrary(library, "Recommendation", offers[1]), Is.EqualTo(1));
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", string.Empty), Is.True);
            Assert.That(SelectedGuide(), Is.Empty);
            Assert.That(CallLibrary(library, "Recommendation", offers[0]), Is.EqualTo(0));
            Assert.That(CallLibrary(library, "Recommendation", offers[1]), Is.EqualTo(0));
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", guideId), Is.True);
            var firstOffer = FormationBattleController.FormationOfferRect(0).center;
            int gold = board.Shop.Gold;
            board.ProcessPointer(EventType.MouseDown, firstOffer);
            board.ProcessPointer(EventType.MouseUp, firstOffer);
            Assert.That(board.Shop.Gold, Is.EqualTo(gold));
            yield return Capture("04-preparation-guide");

            Invoke(board, "BackFromFormationLineupGuide");
            Assert.That(ReadField<bool>(board, "formationLineupGuideOpen"), Is.False);
            Assert.That(ReadProperty<bool>(board, "CampaignInteractionBlocked"), Is.False);
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", string.Empty), Is.False);
            Assert.That(SelectedGuide(), Is.EqualTo(guideId));
            Assert.That(board.MarketVisible, Is.True);
            yield return Capture("05-shop-two-recommendation-colors");
            Assert.That(board.BuyOffer(0).Success, Is.True, "The normal offer must remain purchasable after closing the guide.");

            var owner = board.Shop.Bench.First(piece => piece.Id == offers[0]);
            int slot = board.Session.Seats.FirstEmpty(true, board.Shop.PopulationCap);
            if (!board.Session.Seats.InLineup(owner.Instance))
                Assert.That(board.MovePiece(owner.Instance, true, slot).Success, Is.True);
            SetGuideLoadout(guideDraft, FormationCampaignRules.Find(owner.Id).Id, "CF");
            Assert.That(CallLibrary(library, "SaveCustom", guideDraft), Is.True);
            board.Campaign.AddItem("C", false);
            board.Campaign.AddItem("F", false);
            int crystalCount = board.Campaign.Inventory.Count(item => item.Key == "C");
            int terminalCount = board.Campaign.Inventory.Count(item => item.Key == "F");

            Assert.That(Invoke(board, "FindFormationGuideCraft", 0, 0), Is.Not.Null, "The selected role has valid ingredients and a free slot.");
            yield return null;
            Assert.That(Invoke(board, "FormationGuideCraftHint"), Is.Not.Null);
            yield return Capture("06-recommended-craft-hint");
            Assert.That(Invoke(board, "OpenFormationGuideCraft"), Is.True);
            Assert.That(ReadProperty<bool>(board, "EquipmentCombinationPending"), Is.True);
            Assert.That(board.Campaign.Equipment(owner.Instance), Is.Empty);
            yield return Capture("07-recommended-craft-confirm");
            Assert.That(Invoke(board, "ConfirmFormationEquipmentCombination"), Is.True);
            Assert.That(board.Campaign.Equipment(owner.Instance).Select(item => item.Key), Is.EqualTo(new[] { "CF" }));
            Assert.That(board.Campaign.Inventory.Count(item => item.Key == "C"), Is.EqualTo(crystalCount - 1));
            Assert.That(board.Campaign.Inventory.Count(item => item.Key == "F"), Is.EqualTo(terminalCount - 1));
            Assert.That(Invoke(board, "ConfirmFormationEquipmentCombination"), Is.False);
            board.Campaign.AddItem("C", false);
            board.Campaign.AddItem("F", false);
            Assert.That(Invoke(board, "FindFormationGuideCraft", 0, 0), Is.Null, "An already worn item must not be recommended a second time.");
            yield return Capture("08-recommended-craft-equipped");

            Invoke(board, "OpenFormationStart", new object[] { null });
            Invoke(board, "OpenFormationLineupGuide", true);
            Assert.That(ReadField<string>(board, "lineupGuideViewed"), Is.EqualTo("snow-control"));
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", string.Empty), Is.False);
            Assert.That(SelectedGuide(), Is.EqualTo(guideId), "Returning to title cannot change the active guide.");
            yield return Capture("09-title-browse-after-preparation-selection");
        }

        [UnityTest]
        public IEnumerator ShopShowsHeldAndGroupedUpgradeCues()
        {
            const string w = "CARD_B01";
            const string hunter = "CARD_M03";
            const string soldier = "CARD_M21";
            const string slug = "CARD_ORIGINIUM_SLUG";
            var session = FormationShopSession.StartNew(20261117, fullCampaign: true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            var board = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
            Assert.That(board, Is.Not.Null);
            yield return WaitUntil(() => board.Ready, "The official formation scene did not load.");
            yield return FormationFullGameSceneTests.WaitForOpeningDelivery(board);
            for (int i = 0; i < 8 && board.Campaign.HasBlockingChoice; i++)
            {
                Assert.That(board.ChooseCampaignOption(0).Success, Is.True);
                yield return null;
            }
            yield return WaitUntil(() => ReadProperty<bool>(board, "FormationGuideAvailable"),
                "The shop did not reach tradeable preparation.");

            // Prepare finite stock deterministically, then use normal card-click transactions.
            board.Shop.Preset(new[]
            {
                new ShopTrialModel.Piece { Id = w, Star = 1 },
                new ShopTrialModel.Piece { Id = slug, Star = 1 },
            }, new[] { hunter, w, soldier, w, slug }, level: 3, xp: 0, gold: 8);
            Invoke(board, "RefreshCampaignPreparation");
            Assert.That(board.Shop.UnlimitedGold, Is.False);
            int originalW = board.Shop.Bench.Single(piece => piece.Id == w).Instance;
            Assert.That(session.Seats.InLineup(originalW), Is.False);

            var libraryField = Controller.GetField("lineupGuideLibrary", PrivateInstance);
            var library = Activator.CreateInstance(libraryField.FieldType,
                new Func<string>(() => null), new Action<string>(_ => { }));
            libraryField.SetValue(board, library);
            var guide = CallLibrary(library, "CreateDraft", (object)null);
            var guideType = guide.GetType();
            guideType.GetField("Name").SetValue(guide, "升星视觉验证");
            guideType.GetField("FinalCards").SetValue(guide, new[] { hunter });
            guideType.GetField("TransitionCards").SetValue(guide, new[] { w });
            Assert.That(CallLibrary(library, "SaveCustom", guide), Is.True);
            Invoke(board, "OpenFormationLineupGuide", false);
            Assert.That(Invoke(board, "ApplyFormationLineupGuide", guideType.GetField("Id").GetValue(guide)), Is.True);
            Invoke(board, "BackFromFormationLineupGuide");

            board.SetMarketVisible(true);
            yield return WaitUntil(() => board.MarketVisible && !board.ShopPanelTransitioning && board.RosterArtReady,
                "The formal shop did not finish opening and warming its art.");
            Assert.That(CallLibrary(library, "Recommendation", hunter), Is.EqualTo(2));
            Assert.That(CallLibrary(library, "Recommendation", w), Is.EqualTo(1));
            Assert.That(CallLibrary(library, "Recommendation", soldier), Is.Zero);
            Assert.That(board.Shop.PreviewPurchase(1).FinalStar, Is.EqualTo(1));
            Assert.That(board.Shop.PreviewPurchase(3).FinalStar, Is.EqualTo(1));
            Assert.That(board.Shop.PreviewOfferUpgrade(w), Is.EqualTo(2));
            Assert.That(board.Shop.PreviewOfferUpgrade(slug), Is.Zero);
            yield return Capture("10-shop-grouped-upgrade");
            yield return CaptureUpgradeCycle();

            ClickOffer(board, 1);
            Assert.That(board.Shop.Offers[1], Is.Null);
            Assert.That(board.Shop.Offers[3], Is.EqualTo(w));
            Assert.That(board.Shop.Gold, Is.EqualTo(7));
            Assert.That(board.Shop.Bench.Where(piece => piece.Id == w).Select(piece => piece.Star),
                Is.EqualTo(new[] { 1, 1 }));
            Assert.That(board.Shop.PreviewPurchase(3).FinalStar, Is.EqualTo(2));
            Assert.That(board.Shop.PreviewOfferUpgrade(w), Is.EqualTo(2));
            yield return WaitUntil(() => board.ShopArrivalCount == 0, "The first purchase animation did not finish.");
            yield return Capture("12-shop-one-copy-remaining");

            ClickOffer(board, 3);
            Assert.That(board.Shop.Offers[3], Is.Null);
            Assert.That(board.Shop.Gold, Is.EqualTo(6));
            var promoted = board.Shop.Bench.Single(piece => piece.Id == w);
            Assert.That(promoted.Instance, Is.EqualTo(originalW));
            Assert.That(promoted.Star, Is.EqualTo(2));
            Assert.That(board.Shop.PreviewOfferUpgrade(w), Is.Zero);
            board.Shop.Validate();
            yield return WaitUntil(() => board.ShopArrivalCount == 0, "The shop promotion animation did not finish.");
            yield return Capture("13-shop-promoted-two-stars");
        }

        static void ClickOffer(FormationBattleController board, int slot)
        {
            var point = FormationBattleController.FormationOfferRect(slot).center;
            board.ProcessPointer(EventType.MouseDown, point);
            board.ProcessPointer(EventType.MouseUp, point);
        }

        static IEnumerator CaptureUpgradeCycle()
        {
            string folder = Environment.GetEnvironmentVariable("YESTERDAY_CONVOY_GUIDE_CAPTURE");
            if (string.IsNullOrEmpty(folder)) yield break;
            const string sequence = "11-shop-upgrade-cycle";
            Directory.CreateDirectory(Path.Combine(folder, sequence));
            const int frames = 28;
            const double interval = 1d / 12;
            double start = Time.realtimeSinceStartupAsDouble;
            var times = new string[frames];
            for (int frame = 0; frame < frames; frame++)
            {
                while (Time.realtimeSinceStartupAsDouble < start + frame * interval) yield return null;
                yield return Capture(Path.Combine(sequence, $"{frame:D2}"));
                times[frame] = (Time.unscaledTimeAsDouble - start).ToString("F6", System.Globalization.CultureInfo.InvariantCulture);
            }
            File.WriteAllLines(Path.Combine(folder, sequence, "seconds.txt"), times);
        }

        static void SetGuideLoadout(object guide, string id, string item)
        {
            var field = guide.GetType().GetField("Loadouts");
            var elementType = field.FieldType.GetElementType();
            var loadout = Activator.CreateInstance(elementType, nonPublic: true);
            elementType.GetField("CardId").SetValue(loadout, id);
            elementType.GetField("ItemKeys").SetValue(loadout, new[] { item });
            var loadouts = Array.CreateInstance(elementType, 1);
            loadouts.SetValue(loadout, 0);
            field.SetValue(guide, loadouts);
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
