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
    public sealed class FormationCompendiumPlayModeTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.NonPublic;
        static readonly Type Controller = typeof(FormationBattleController);

        [Test]
        public void FreshTitleCanBrowseBeforeCreatingAChallenge()
        {
            var host = new GameObject("Fresh title controller");
            host.SetActive(false);
            try
            {
                var board = host.AddComponent<FormationBattleController>();
                var previousSession = FormationShopSession.Current;
                var discoveryField = Controller.GetField("formationDiscovery", Instance);
                var discoveryType = discoveryField.FieldType;
                const BindingFlags methods = Instance | BindingFlags.Public;
                var profile = Activator.CreateInstance(discoveryType, methods, binder: null,
                    args: new object[] { null }, culture: null);
                discoveryField.SetValue(board, profile);
                var serialize = discoveryType.GetMethod("Serialize", methods);
                string Snapshot() => (string)serialize.Invoke(profile, null);
                string initialSnapshot = Snapshot();

                Invoke(board, "OpenFormationStart", 1);
                Assert.That(Page(board), Is.EqualTo("Title"));
                Invoke(board, "OpenFormationCompendium");
                Assert.That(Page(board), Is.EqualTo("Compendium"));

                var section = Controller.GetField("formationCompendiumTab", Instance);
                var sections = Enum.GetValues(section.FieldType);
                Assert.That(sections.Length, Is.EqualTo(5));
                Assert.That(section.GetValue(board), Is.EqualTo(sections.GetValue(0)));
                foreach (var tab in sections)
                {
                    Invoke(board, "SelectFormationCompendiumTab", tab);
                    Assert.That(section.GetValue(board), Is.EqualTo(tab));
                    Assert.That(Page(board), Is.EqualTo("Compendium"));
                    var entries = IndexEntries(board).ToArray();
                    Assert.That(entries, Is.Not.Empty, tab.ToString());
                    Assert.That(entries.Select(listed => DiscoveryState(board, listed)),
                        Is.All.EqualTo("Seen"), $"All entries in {tab} are readable on an empty profile.");
                }

                const string unitId = "B01";
                var characters = sections.GetValue(0);
                Invoke(board, "SelectFormationCompendiumTab", characters);
                Controller.GetField("compendiumQuery", Instance).SetValue(board, FormationCampaignRules.Find(unitId).Name);
                Invoke(board, "RefreshCompendiumIndex", (object)null);
                var entry = IndexEntry(board, unitId);
                Assert.That(entry, Is.Not.Null, "An entry without a stored observation is searchable by name.");
                Assert.That(DiscoveryState(board, entry), Is.EqualTo("Seen"));
                Assert.That(Snapshot(), Is.EqualTo(initialSnapshot), "Browsing and search are read-only.");

                var ownership = Controller.GetField("compendiumOwnership", Instance);
                ownership.SetValue(board, Enum.Parse(ownership.FieldType, "Acquired"));
                Invoke(board, "RefreshCompendiumIndex", (object)null);
                Assert.That(IndexEntry(board, unitId), Is.Null,
                    "Default discovery does not include an entry in the acquired filter.");
                Assert.That(Snapshot(), Is.EqualTo(initialSnapshot));

                var observe = discoveryType.GetMethod("Observe", methods);
                var acquired = Enum.Parse(observe.GetParameters()[2].ParameterType, "Acquired");
                Assert.That(observe.Invoke(profile, new[] { characters, unitId, acquired }), Is.True);
                string acquiredSnapshot = Snapshot();
                Invoke(board, "RefreshCompendiumIndex", (object)null);
                entry = IndexEntry(board, unitId);
                Assert.That(entry, Is.Not.Null, "A genuinely acquired entry appears in the acquired filter.");
                Assert.That(DiscoveryState(board, entry), Is.EqualTo("Acquired"));

                Invoke(board, "CloseFormationCompendium");
                Assert.That(Page(board), Is.EqualTo("Title"));
                Assert.That(Snapshot(), Is.EqualTo(acquiredSnapshot));
                Assert.That(board.Ready, Is.False);
                Assert.That(board.Session, Is.Null);
                Assert.That(board.Model, Is.Null);
                Assert.That(FormationShopSession.Current, Is.SameAs(previousSession));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [UnityTest]
        public IEnumerator BrowsingFromTitlePreservesAnActiveChallenge()
        {
            var session = FormationShopSession.StartNew(20261117, fullCampaign: true);
            yield return SceneManager.LoadSceneAsync(FormationBattleController.SceneName);
            var board = UnityEngine.Object.FindAnyObjectByType<FormationBattleController>();
            Assert.That(board, Is.Not.Null);
            double deadline = Time.realtimeSinceStartupAsDouble + 90;
            while (!board.Ready && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(board.Ready, Is.True);
            yield return FormationFullGameSceneTests.WaitForOpeningDelivery(board);

            var model = board.Model;
            var run = board.Campaign;
            var nodeId = run.CurrentNode.Id;
            var gold = board.Shop.Gold;
            var offers = board.Shop.Offers.ToArray();
            var recruits = board.Shop.Bench.Select(piece => (piece.Id, piece.Instance, piece.Star)).ToArray();
            var inventory = run.Inventory.Select(item => (item.Key, item.Instance)).ToArray();
            var choices = run.Choices.Select(choice => choice.Id).ToArray();

            Invoke(board, "OpenFormationStart", 1);
            Invoke(board, "OpenFormationCompendium");
            Assert.That(Page(board), Is.EqualTo("Compendium"));
            var section = Controller.GetField("formationCompendiumTab", Instance);
            foreach (var tab in Enum.GetValues(section.FieldType))
            {
                Invoke(board, "SelectFormationCompendiumTab", tab);
                yield return null;
            }

            Invoke(board, "CloseFormationCompendium");
            Assert.That(Page(board), Is.EqualTo("Title"));
            Assert.That(Controller.GetProperty("CanContinueFormation", Instance).GetValue(board), Is.True);
            Assert.That(board.Session, Is.SameAs(session));
            Assert.That(FormationShopSession.Current, Is.SameAs(session));
            Assert.That(board.Model, Is.SameAs(model));
            Assert.That(board.Campaign, Is.SameAs(run));
            Assert.That(run.CurrentNode.Id, Is.EqualTo(nodeId));
            Assert.That(board.Shop.Gold, Is.EqualTo(gold));
            Assert.That(board.Shop.Offers, Is.EqualTo(offers));
            Assert.That(board.Shop.Bench.Select(piece => (piece.Id, piece.Instance, piece.Star)),
                Is.EqualTo(recruits));
            Assert.That(run.Inventory.Select(item => (item.Key, item.Instance)), Is.EqualTo(inventory));
            Assert.That(run.Choices.Select(choice => choice.Id), Is.EqualTo(choices));
        }

        static string Page(FormationBattleController board) =>
            Controller.GetField("formationStartPage", Instance).GetValue(board).ToString();

        static string DiscoveryState(FormationBattleController board, object entry) =>
            Controller.GetMethod("CompendiumDiscovery", Instance).Invoke(board, new[] { entry }).ToString();

        static object IndexEntry(FormationBattleController board, string id) =>
            IndexEntries(board).FirstOrDefault(entry => (string)entry.GetType().GetProperty("Id").GetValue(entry) == id);

        static IEnumerable<object> IndexEntries(FormationBattleController board)
        {
            var entries = (IEnumerable)Controller.GetField("compendiumEntries", Instance).GetValue(board);
            return entries.Cast<object>();
        }

        static void Invoke(FormationBattleController board, string method, params object[] arguments) =>
            Controller.GetMethod(method, Instance).Invoke(board, arguments);
    }
}
