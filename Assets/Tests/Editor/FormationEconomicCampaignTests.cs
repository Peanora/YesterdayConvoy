using System.Linq;
using NUnit.Framework;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationEconomicCampaignTests
    {
        [Test]
        public void VisionAndMiracleTraitsAreRemovedFromCampaignCatalogAndUnits()
        {
            Assert.That(FormationEconomyV09.Traits, Is.Empty);
            Assert.That(FormationEconomyV09.IsTrait("远见"), Is.False);
            Assert.That(FormationEconomyV09.IsTrait("奇迹"), Is.False);
            Assert.That(FormationCampaignRules.AllStyles.Any(rule => rule.Id is "远见" or "奇迹"), Is.False);
            Assert.That(FormationCampaignRules.AllUnits.Any(unit =>
                FormationCampaignRules.Find(unit.Id).Styles.Any(style => style is "远见" or "奇迹")), Is.False);
        }
    }
}
