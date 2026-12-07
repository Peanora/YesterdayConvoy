using System;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationCampaignEvidence
    {
        const string ShopRefreshEvidenceFlag = "-formationShopRefreshEvidence";
        static bool ShopRefreshRequested => Array.IndexOf(Environment.GetCommandLineArgs(), ShopRefreshEvidenceFlag) >= 0;

        IEnumerator VerifyShopRefresh()
        {
            result.scope = "Standalone Windows Player visual and functional verification of Scheme 2 Ivory-Gold recruitment shop UI, Preset C masked vertical slide refresh animation, spam-interrupt refresh, high-cost reveal, locked state, and untouched original UI SFX.";

            // Enter a high-level practice node (level 9) so 1-5 cost cards appear naturally!
            controller.SelectPracticeBattle(20);
            yield return ReadyArt();
            yield return ResolveChoices();
            yield return WaitForStrategyUi(() => !controller.FormationBoardUnfoldActive, "Board unfold settles", 6);
            yield return null;
            yield return Frame("01-wallet-closed");

            // Open recruitment shop and verify steady Scheme 2 layout
            controller.ClearFormationUiPlayLog();
            controller.SetMarketVisible(true);
            yield return WaitForStrategyUi(() => controller.MarketVisible && !controller.ShopPanelTransitioning,
                "Shop drawer finishes opening", 3);
            Assert(controller.FormationUiPlayLog.Contains(FormationUiSound.DrawerOpen), "Opening shop keeps original DrawerOpen SFX");
            yield return Frame("02-shop-open-steady");

            // Trigger RefreshMarket() and capture Preset C mid-slide frames!
            controller.ClearFormationUiPlayLog();
            var r1 = controller.RefreshMarket();
            Assert(r1.Success, "First shop refresh succeeds");
            Assert(controller.ShopRefreshAnimating, "Shop refresh enters Preset C slide animation");
            Assert(controller.FormationUiPlayLog.Contains(FormationUiSound.ShopRefresh), "Shop refresh keeps original ShopRefresh SFX");

            yield return new WaitForSecondsRealtime(0.055f);
            yield return Frame("03-refresh-slide-early");
            yield return new WaitForSecondsRealtime(0.065f);
            yield return Frame("04-refresh-slide-mid");
            yield return new WaitForSecondsRealtime(0.095f);
            yield return Frame("05-refresh-slide-landing");
            yield return WaitForStrategyUi(() => !controller.ShopRefreshAnimating, "Refresh animation completes cleanly", 2);
            yield return Frame("06-refresh-settled");

            // Test spam-interrupt double refresh
            var r2 = controller.RefreshMarket();
            Assert(r2.Success && controller.ShopRefreshAnimating, "Second refresh starts cleanly");
            yield return new WaitForSecondsRealtime(0.08f);
            var r3 = controller.RefreshMarket();
            Assert(r3.Success && controller.ShopRefreshAnimating, "Spam-interrupted third refresh restarts cleanly without blocking");
            yield return new WaitForSecondsRealtime(0.06f);
            yield return Frame("07-spam-interrupt-mid");
            yield return WaitForStrategyUi(() => !controller.ShopRefreshAnimating, "Spam-interrupted refresh settles cleanly", 2);

            // Buy one card to show empty slot ("已招募"), then refresh until a 4/5-cost card appears, and capture locked state
            int buySlot = Enumerable.Range(0, 5).FirstOrDefault(s => controller.Shop.Offers[s] != null);
            var buy = controller.BuyOffer(buySlot);
            Assert(buy.Success && controller.FormationUiPlayLog.Contains(FormationUiSound.ShopBuy), "Buying offer succeeds with original ShopBuy SFX");
            yield return null;
            yield return Frame("08-bought-empty-slot");

            // Level up to 9 in practice mode (unlimited gold) and roll for a 5-cost showcase frame
            for (int lv = 0; lv < 80 && controller.Shop.Level < 9; lv++)
                controller.BuyExperience();
            bool sawFiveCost = false;
            for (int tries = 0; tries < 40; tries++)
            {
                if (controller.Shop.Offers.Any(id => id != null && controller.Shop.Definition(id).Cost >= 5))
                {
                    sawFiveCost = true;
                    break;
                }
                controller.RefreshMarket();
            }
            Assert(sawFiveCost, "Level 9 practice shop naturally rolls a 5-cost prestige card");
            yield return new WaitForSecondsRealtime(0.16f);
            yield return Frame("09-five-cost-reveal");
            yield return WaitForStrategyUi(() => !controller.ShopRefreshAnimating, "Five-cost reveal settles", 2);
            controller.Session.SetLocked(true);
            yield return null;
            yield return Frame("10-five-cost-and-locked");
            controller.Session.SetLocked(false);
        }
    }
}
