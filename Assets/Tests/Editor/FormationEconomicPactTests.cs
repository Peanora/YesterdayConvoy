using System.Linq;
using NUnit.Framework;

namespace YesterdayConvoy.Tests
{
    public sealed class FormationEconomicPactTests
    {
        [Test]
        public void VisionAndMiracleEconomyControllerStaysInactive()
        {
            var shop = new ShopTrialModel(FormationCampaignRules.AllUnits.Select(unit =>
                new ShopTrialModel.Role { Id = unit.CardId, Name = unit.Name, Cost = unit.Cost }), 17);
            shop.EnableFormationEconomy();
            var economy = new FormationEconomyV09(shop, 17);
            Assert.That(economy.Enabled, Is.False);
            Assert.That(economy.GlobalDiscountReady, Is.False);
            Assert.That(economy.MemberDiscountReady, Is.False);
            Assert.That(economy.MiracleChainReady, Is.False);
            Assert.That(economy.FreeChance, Is.Zero);
        }
    }
}
