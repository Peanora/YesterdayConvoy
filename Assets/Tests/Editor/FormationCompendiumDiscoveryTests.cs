using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationCompendiumDiscoveryTests
    {
        const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        static readonly Assembly Runtime = typeof(FormationCampaignRules).Assembly;
        static readonly Type Discovery = Runtime.GetType("YesterdayConvoy.FormationCompendiumDiscovery", true);
        static readonly Type Section = Runtime.GetType("YesterdayConvoy.FormationCompendiumSection", true);
        static readonly Type State = Runtime.GetType("YesterdayConvoy.FormationCompendiumDiscoveryState", true);

        [Test]
        public void SightAndAcquisitionPersistWithoutDowngrading()
        {
            var profile = Load(null);
            const string unit = "B01";
            string card = FormationCampaignRules.Find(unit).CardId;
            const string preplan = "P01";

            Assert.That(Status(profile, "Characters", unit), Is.EqualTo("Unknown"));
            Assert.That(Observe(profile, "Characters", card, "Seen"), Is.True);
            Assert.That(Status(profile, "Characters", unit), Is.EqualTo("Seen"));
            Assert.That(Observe(profile, "Characters", unit, "Seen"), Is.False);
            Assert.That(Observe(profile, "Preplans", preplan, "Acquired"), Is.True);

            var saved = Load(Serialize(profile));
            Assert.That(Status(saved, "Characters", card), Is.EqualTo("Seen"));
            Assert.That(Status(saved, "Preplans", preplan), Is.EqualTo("Acquired"));
            Assert.That(Observe(saved, "Characters", card, "Acquired"), Is.True);
            Assert.That(Observe(saved, "Characters", unit, "Seen"), Is.False);
            Assert.That(Observe(saved, "Preplans", preplan, "Seen"), Is.False);
            Assert.That(Status(Load(Serialize(saved)), "Characters", unit), Is.EqualTo("Acquired"));
            Assert.That(Status(profile, "Characters", unit), Is.EqualTo("Seen"),
                "Loading a saved profile must give each instance its own state.");
        }

        [Test]
        public void CraftedBadgesUseTheirCatalogIdentityAndInvalidObservationsAreDiscarded()
        {
            const string badge = "徽章:连击";
            const string crafted = "徽章:连击:A";
            var profile = Load("{ malformed");

            Assert.That(Status(profile, "Equipment", badge), Is.EqualTo("Unknown"));
            Assert.That(Observe(profile, "Equipment", crafted, "Acquired"), Is.True);
            Assert.That(Observe(profile, "Equipment", badge, "Seen"), Is.False);
            Assert.That(Observe(profile, "Characters", badge, "Acquired"), Is.False);
            Assert.That(Observe(profile, "Equipment", "unknown-equipment", "Seen"), Is.False);

            var saved = Load(Serialize(profile));
            Assert.That(Status(saved, "Equipment", badge), Is.EqualTo("Acquired"));
            Assert.That(Status(saved, "Equipment", crafted), Is.EqualTo("Acquired"));
            Assert.That(Status(saved, "Characters", badge), Is.EqualTo("Unknown"));
            Assert.That(Serialize(profile), Does.Not.Contain("unknown-equipment"));
        }

        [Test]
        public void RankedRunRecordsActualRewardsAndActivatedTraits()
        {
            const int seed = 20261117;
            const string trait = "整合";
            var shop = new ShopTrialModel(FormationCampaignRules.AllUnits.Select(unit =>
                new ShopTrialModel.Role { Id = unit.CardId, Name = unit.Name, Cost = unit.Cost }), seed);
            var recruits = new[] { "B01", "M17", "M25" }
                .Select(id => FormationCampaignRules.Find(id).CardId).ToArray();
            string offer = FormationCampaignRules.Find("WIS").CardId;
            shop.Preset(recruits.Select(id => new ShopTrialModel.Piece { Id = id, Star = 1 }),
                new[] { offer }, level: 3, xp: 0, gold: 8);
            var run = new FormationCampaignRun(shop, seed, new FormationDifficultyProgress(), 1);
            var profile = Load(null);

            Call(profile, "ObserveRun", run, shop);
            Assert.That(Status(profile, "Characters", recruits[0]), Is.EqualTo("Acquired"));
            Assert.That(Status(profile, "Characters", offer), Is.EqualTo("Unknown"),
                "An offer reserved by the shop has not been presented to the player yet.");
            Assert.That(Status(profile, "Traits", trait), Is.Not.EqualTo("Acquired"),
                "Reserve members alone cannot activate a trait.");

            Assert.That(run.Choose(0).Success, Is.True);
            string component = run.Inventory.Single().Key;
            var planOptions = run.Choices.ToArray();
            string chosenPlan = planOptions[0].Id;
            foreach (var option in planOptions)
            {
                Assert.That(Call(profile, "ObserveChoice", option), Is.True);
                Assert.That(Status(profile, "Preplans", option.Id), Is.EqualTo("Seen"));
            }
            Assert.That(run.Choose(0).Success, Is.True);
            Assert.That(run.PreplanId, Is.EqualTo(chosenPlan));
            var deployed = shop.Bench.Where(piece => recruits.Contains(piece.Id)).ToArray();
            Assert.That(shop.SetLineup(recruits, deployed.Select(piece => piece.Instance)), Is.True);
            Assert.That(run.TraitCount(trait), Is.EqualTo(3));
            Call(profile, "ObserveRun", run, shop);

            Assert.That(Status(profile, "Equipment", component), Is.EqualTo("Acquired"));
            Assert.That(Status(profile, "Preplans", chosenPlan), Is.EqualTo("Acquired"));
            foreach (var option in planOptions.Skip(1))
                Assert.That(Status(profile, "Preplans", option.Id), Is.EqualTo("Seen"));
            Assert.That(Status(profile, "Traits", trait), Is.EqualTo("Acquired"));
        }

        static object Load(string json) => Activator.CreateInstance(Discovery, Instance,
            binder: null, args: new object[] { json }, culture: null);

        static object Call(object profile, string method, params object[] arguments) =>
            Discovery.GetMethod(method, Instance).Invoke(profile, arguments);

        static string Status(object profile, string section, string id) =>
            Call(profile, "Get", Enum.Parse(Section, section), id).ToString();

        static bool Observe(object profile, string section, string id, string state) =>
            (bool)Call(profile, "Observe", Enum.Parse(Section, section), id, Enum.Parse(State, state));

        static string Serialize(object profile) => (string)Call(profile, "Serialize");
    }
}
