using NUnit.Framework;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationEconomicDistributionTests
    {
        [Test]
        public void VisionAndMiracleMembershipsAreDisabled()
        {
            foreach (string id in new[] { "M17", "M16", "B09", "B26", "B12", "B01", "M38", "B23", "B25", "B13" })
            {
                Assert.That(FormationEconomyV09.Member(id, "远见"), Is.False, id);
                Assert.That(FormationEconomyV09.Member(id, "奇迹"), Is.False, id);
            }
        }
    }
}
