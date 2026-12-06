using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationLineupGuideLibraryTests
    {
        static readonly Assembly RuntimeAssembly = typeof(FormationCampaignRules).Assembly;
        static readonly Type Library = RuntimeAssembly.GetType("YesterdayConvoy.FormationLineupGuideLibrary", true);
        static readonly Type Catalog = RuntimeAssembly.GetType("YesterdayConvoy.FormationLineupGuideCatalog", true);

        sealed class MemorySave
        {
            public string Json;

            public object Open()
            {
                Func<string> load = () => Json;
                Action<string> save = json => Json = json;
                return Activator.CreateInstance(Library, load, save);
            }
        }

        static object[] BuiltInGuides() => ((IEnumerable)Catalog.GetField("All",
            BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public).GetValue(null)).Cast<object>().ToArray();
        static T Read<T>(object guide, string field) => (T)guide.GetType().GetField(field).GetValue(guide);
        static void Write(object guide, string field, object value) => guide.GetType().GetField(field).SetValue(guide, value);
        static object Call(object library, string method, params object[] args) => Library.GetMethod(method).Invoke(library, args);
        static string Selected(object library) => (string)Library.GetProperty("SelectedId").GetValue(library);
        static int CustomCount(object library) => ((IEnumerable)Library.GetProperty("Custom").GetValue(library)).Cast<object>().Count();
        static int Stars(object guide, string card, bool final) =>
            (int)guide.GetType().GetMethod("RecommendedStars", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Invoke(guide, new object[] { card, final });
        static void SetStars(object guide, string card, bool final, int stars) =>
            guide.GetType().GetMethod("SetRecommendedStars", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Invoke(guide, new object[] { card, final, stars });

        [Test]
        public void CatalogPreservesNineteenGuidesAndAlternatesTenEightAndNinePopulationLineups()
        {
            var guides = BuiltInGuides();
            var ids = guides.Select(guide => Read<string>(guide, "Id")).ToArray();
            Assert.That(guides.Length, Is.EqualTo(20));
            Assert.That(ids, Is.Unique);
            foreach (string existing in new[]
            {
                "snow-control", "mudrock-colossus", "deep-pool", "riftbeast-resonance", "degenbrecher-rapid-strike",
                "cadejo-hitchhike", "seaborn-reaper", "crownslayer-theater", "iberia-penance", "black-snake-trenches",
                "steam-drivers", "wisadel-sarkaz", "all-fires-renewal", "amiya-true-damage", "sui-painted-world",
                "endgame-amiya-prompts", "endgame-wisadel-combo", "endgame-all-fires-relay", "endgame-talulah-hope"
            })
                Assert.That(ids, Does.Contain(existing));

            var populations = guides.Select(guide => Read<string[]>(guide, "FinalCards").Length).ToArray();
            Assert.That(populations.Count(count => count == 8), Is.EqualTo(10));
            Assert.That(populations.Count(count => count == 9), Is.EqualTo(10));
            for (int index = 1; index < populations.Length; index++)
                Assert.That(populations[index], Is.Not.EqualTo(populations[index - 1]), ids[index]);
        }

        [Test]
        public void CatalogUsesActiveCardsAndPracticalStarsForBothStages()
        {
            var guides = BuiltInGuides();
            int threeStarCarries = 0;
            foreach (var guide in guides)
            {
                string id = Read<string>(guide, "Id");
                Assert.That(id, Is.Not.Empty);
                foreach (string field in new[] { "Name", "Equipment", "Transition", "Operation", "Positioning" })
                    Assert.That(Read<string>(guide, field), Is.Not.Null.And.Not.Empty, $"{id} · {field}");
                Assert.That(Read<string>(guide, "Name"), Does.Not.Match(@"^\s*(?:95|[1-5一二三四五]\s*费)"), id);

                var final = Read<string[]>(guide, "FinalCards");
                var transition = Read<string[]>(guide, "TransitionCards");
                Assert.That(transition.Length, Is.InRange(1, 14), id);
                Assert.That(final, Is.Unique, id);
                Assert.That(transition, Is.Unique, id);
                foreach (string card in final.Concat(transition))
                    Assert.That(FormationCampaignRules.Find(card)?.Id, Is.EqualTo(card), id);
                foreach (string card in final)
                {
                    int stars = Stars(guide, card, final: true);
                    Assert.That(stars, Is.InRange(1, 3), $"{id} · {card}");
                    if (FormationCampaignRules.Find(card).Cost >= 4)
                        Assert.That(stars, Is.EqualTo(2), $"{id} · {card}");
                    if (stars == 3)
                    {
                        Assert.That(card, Is.EqualTo(final[0]), id);
                        threeStarCarries++;
                    }
                }
                foreach (string card in transition)
                    Assert.That(Stars(guide, card, final: false), Is.InRange(1, 2), $"{id} · {card}");
            }
            Assert.That(threeStarCarries, Is.GreaterThan(0));
        }

        [TestCase("endgame-amiya-prompts", "炉芯四提词队")]
        [TestCase("iberia-penance", "伊比利亚连击队")]
        [TestCase("endgame-saint-blessing", "圣徒赐福连段队")]
        public void UpdatedGuidesDoNotReferenceRemovedEconomicTraits(string id, string expectedName)
        {
            var guide = BuiltInGuides().Single(entry => Read<string>(entry, "Id") == id);
            Assert.That(Read<string>(guide, "Name"), Is.EqualTo(expectedName));
            foreach (string field in new[] { "Name", "Transition", "Operation", "NextSteps", "Positioning" })
            {
                string text = Read<string>(guide, field) ?? "";
                Assert.That(text, Does.Not.Contain("远见").And.Not.Contain("奇迹"), $"{id}.{field}");
            }
        }

        [Test]
        public void CopyFromBuiltInAndEditCustomPreserveCardsAndIdentityAcrossReload()
        {
            var save = new MemorySave();
            var library = save.Open();
            var builtIn = BuiltInGuides().First();
            var draft = Call(library, "CreateDraft", builtIn);
            string id = Read<string>(draft, "Id");

            Assert.That(Guid.TryParseExact(id, "N", out _), Is.True);
            Assert.That(id, Is.Not.EqualTo(Read<string>(builtIn, "Id")));
            Assert.That(Read<string[]>(draft, "FinalCards"), Is.Not.SameAs(Read<string[]>(builtIn, "FinalCards")));
            Write(draft, "Name", "测试阵容");
            Assert.That(Call(library, "SaveCustom", draft), Is.True);

            library = save.Open();
            var saved = Call(library, "Find", id);
            Assert.That(Read<string[]>(saved, "TransitionCards"), Is.EqualTo(Read<string[]>(builtIn, "TransitionCards")));
            var edit = Call(library, "CreateDraft", saved);
            Assert.That(Read<string>(edit, "Id"), Is.EqualTo(id));
            Write(edit, "Name", "  更新后的阵容  ");
            Write(edit, "Operation", "第二位面升八级。");
            Assert.That(Call(library, "SaveCustom", edit), Is.True);

            library = save.Open();
            Assert.That(CustomCount(library), Is.EqualTo(1));
            saved = Call(library, "Find", id);
            Assert.That(Read<string>(saved, "Name"), Is.EqualTo("更新后的阵容"));
            Assert.That(Read<string>(saved, "Operation"), Is.EqualTo("第二位面升八级。"));
        }

        [Test]
        public void LegacyNotesAndStructuredRoleLoadoutsRoundTripTogether()
        {
            var save = new MemorySave
            {
                Json = "{\"SelectedId\":\"legacy\",\"Custom\":[{\"Id\":\"legacy\",\"Name\":\"早期自编\"," +
                    "\"FinalCards\":[\"CARD_M11\"],\"TransitionCards\":[\"B01\"],\"Equipment\":\"保留旧配装备忘\"}]}"
            };
            var library = save.Open();
            var draft = Call(library, "CreateDraft", Call(library, "Find", "legacy"));
            Assert.That(Read<string>(draft, "Equipment"), Is.EqualTo("保留旧配装备忘"));

            var gearField = draft.GetType().GetField("Loadouts");
            var elementType = gearField.FieldType.GetElementType();
            var items = Array.CreateInstance(elementType, 2);
            var active = Activator.CreateInstance(elementType, nonPublic: true);
            Write(active, "CardId", "CARD_M11");
            Write(active, "ItemKeys", new[] { "读秒手册", "CF", "徽章:同频:E", "徽章:连击", "AA" });
            Write(active, "Note", "角色自己的装备说明");
            items.SetValue(active, 0);
            var removed = Activator.CreateInstance(elementType, nonPublic: true);
            Write(removed, "CardId", "M14");
            Write(removed, "ItemKeys", new[] { "AF" });
            items.SetValue(removed, 1);
            gearField.SetValue(draft, items);

            Assert.That(Call(library, "SaveCustom", draft), Is.True);
            library = save.Open();
            var restored = Call(library, "Find", "legacy");
            var loadout = Read<Array>(restored, "Loadouts").Cast<object>().Single();
            Assert.That(Selected(library), Is.EqualTo("legacy"));
            Assert.That(Read<string>(restored, "Equipment"), Is.EqualTo("保留旧配装备忘"));
            Assert.That(Read<string>(loadout, "CardId"), Is.EqualTo("M11"));
            Assert.That(Read<string[]>(loadout, "ItemKeys"), Is.EqualTo(new[] { "CF", "CF", "徽章:同频" }));
            Assert.That(Read<string>(loadout, "Note"), Is.EqualTo("角色自己的装备说明"));
        }

        [Test]
        public void LegacyGuideDefaultsToTwoStarsAndSavedStageTargetsStayIndependent()
        {
            var save = new MemorySave
            {
                Json = "{\"SelectedId\":\"legacy\",\"Custom\":[{\"Id\":\"legacy\",\"Name\":\"星级说明\"," +
                    "\"FinalCards\":[\"CARD_M11\",\"M17\",\"M14\"],\"TransitionCards\":[\"M11\",\"CARD_B01\"]}]}"
            };
            var library = save.Open();
            var guide = Call(library, "Find", "legacy");
            Assert.That(Stars(guide, "M11", final: true), Is.EqualTo(2));
            Assert.That(Stars(guide, "M11", final: false), Is.EqualTo(2));

            var draft = Call(library, "CreateDraft", guide);
            Write(draft, "ThreeStarCards", new[] { "CARD_M11" });
            Write(draft, "OneStarCards", new[] { "CARD_M17" });
            Write(draft, "TransitionOneStarCards", new[] { "CARD_M11" });
            SetStars(draft, "B01", final: false, stars: 1);
            SetStars(draft, "B01", final: false, stars: 3);
            Assert.That(Read<string[]>(draft, "TransitionOneStarCards"), Does.Not.Contain("B01"));
            Assert.That(Call(library, "SaveCustom", draft), Is.True);

            library = save.Open();
            guide = Call(library, "Find", "legacy");
            Assert.That(Selected(library), Is.EqualTo("legacy"));
            Assert.That(Stars(guide, "M11", final: true), Is.EqualTo(3));
            Assert.That(Stars(guide, "M11", final: false), Is.EqualTo(1));
            Assert.That(Stars(guide, "M17", final: true), Is.EqualTo(1));
            Assert.That(Stars(guide, "M14", final: true), Is.EqualTo(2));
            Assert.That(Stars(guide, "B01", final: false), Is.EqualTo(3));

            var independentDraft = Call(library, "CreateDraft", guide);
            Read<string[]>(independentDraft, "ThreeStarCards")[0] = "M17";
            SetStars(independentDraft, "M11", final: false, stars: 2);
            Assert.That(Stars(independentDraft, "M11", final: false), Is.EqualTo(2));
            Assert.That(Stars(guide, "M11", final: false), Is.EqualTo(1));
            Assert.That(Stars(guide, "M11", final: true), Is.EqualTo(3));
        }

        [Test]
        public void RecommendationsResolveAliasesPreferFinalAndStayDisabledAfterReload()
        {
            var save = new MemorySave();
            var library = save.Open();
            var draft = Call(library, "CreateDraft", (object)null);
            Write(draft, "Name", "推荐测试");
            Write(draft, "FinalCards", new[] { "TAL", "CARD_TALULAH_TRIAL", "missing" });
            Write(draft, "TransitionCards", new[] { "塔露拉", "WIS", "CARD_WISADEL_APRIL" });
            Assert.That(Call(library, "SaveCustom", draft), Is.True);
            string id = Read<string>(draft, "Id");
            Assert.That(Call(library, "Select", id), Is.True);

            library = save.Open();
            Assert.That(Selected(library), Is.EqualTo(id));
            var saved = Call(library, "Find", id);
            Assert.That(Read<string[]>(saved, "FinalCards"), Is.EqualTo(new[] { "TAL" }));
            Assert.That(Read<string[]>(saved, "TransitionCards"), Is.EqualTo(new[] { "TAL", "WIS" }));
            Assert.That(Call(library, "Recommendation", "CARD_TALULAH_TRIAL"), Is.EqualTo(2));
            Assert.That(Call(library, "Recommendation", "CARD_WISADEL_APRIL"), Is.EqualTo(1));
            Assert.That(Call(library, "Recommendation", "B01"), Is.Zero);
            Assert.That(Call(library, "Select", (object)null), Is.True);

            library = save.Open();
            Assert.That(Selected(library), Is.Empty);
            Assert.That(Call(library, "Recommendation", "CARD_TALULAH_TRIAL"), Is.Zero);
        }

        [Test]
        public void DeletingTheSelectedCustomGuideClearsSelectionAndPreservesBuiltIns()
        {
            var save = new MemorySave();
            var library = save.Open();
            var builtIn = BuiltInGuides().First();
            string builtInId = Read<string>(builtIn, "Id");
            var draft = Call(library, "CreateDraft", builtIn);
            string id = Read<string>(draft, "Id");
            Assert.That(Call(library, "SaveCustom", draft), Is.True);
            Assert.That(Call(library, "Select", id), Is.True);
            Assert.That(Call(library, "DeleteCustom", builtInId), Is.False);
            Assert.That(Call(library, "DeleteCustom", id), Is.True);

            library = save.Open();
            Assert.That(CustomCount(library), Is.Zero);
            Assert.That(Selected(library), Is.Empty);
            Assert.That(Call(library, "Find", id), Is.Null);
            Assert.That(Call(library, "Find", builtInId), Is.SameAs(builtIn));
        }

        [Test]
        public void RestoreDiscardsInvalidRecordsAndMissingSelection()
        {
            const string json = "{\"SelectedId\":\"gone\",\"Custom\":[{\"Id\":\"gone\",\"Name\":\"旧阵容\",\"FinalCards\":[\"retired\"]}," +
                "{\"Id\":\"valid\",\"Name\":\"可恢复阵容\",\"FinalCards\":[\"CARD_TALULAH_TRIAL\"]}]}";
            var library = new MemorySave { Json = json }.Open();
            Assert.That(CustomCount(library), Is.EqualTo(1));
            Assert.That(Selected(library), Is.Empty);
            Assert.That(Call(library, "Find", "gone"), Is.Null);
            Assert.That(Read<string[]>(Call(library, "Find", "valid"), "FinalCards"), Is.EqualTo(new[] { "TAL" }));
        }

        [Test]
        public void MalformedSaveLeavesAnEmptyWorkingLibrary()
        {
            LogAssert.Expect(LogType.Warning, new Regex("无法读取阵容攻略存档"));
            var save = new MemorySave { Json = "{this is not JSON" };
            var library = save.Open();
            Assert.That(Selected(library), Is.Empty);
            Assert.That(CustomCount(library), Is.Zero);
            Assert.That(Call(library, "Select", Read<string>(BuiltInGuides().First(), "Id")), Is.True);
        }
    }
}
