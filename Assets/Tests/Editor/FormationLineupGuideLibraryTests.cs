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

        [Test]
        public void CatalogHasFifteenOrMoreDistinctGuidesWithActiveCardIds()
        {
            var guides = BuiltInGuides();
            Assert.That(guides.Length, Is.GreaterThanOrEqualTo(15));
            Assert.That(guides.Select(guide => Read<string>(guide, "Id")), Is.Unique);

            foreach (var guide in guides)
            {
                string id = Read<string>(guide, "Id");
                Assert.That(id, Is.Not.Empty);
                foreach (string field in new[] { "Name", "Equipment", "Transition", "Operation", "Positioning" })
                    Assert.That(Read<string>(guide, field), Is.Not.Null.And.Not.Empty, $"{id} · {field}");

                var final = Read<string[]>(guide, "FinalCards");
                var transition = Read<string[]>(guide, "TransitionCards");
                Assert.That(final.Length, Is.InRange(1, 14), id);
                Assert.That(transition.Length, Is.InRange(1, 14), id);
                Assert.That(final, Is.Unique, id);
                Assert.That(transition, Is.Unique, id);
                foreach (string card in final.Concat(transition))
                    Assert.That(FormationCampaignRules.Find(card)?.Id, Is.EqualTo(card), id);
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
