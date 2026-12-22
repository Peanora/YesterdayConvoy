using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        FormationShopSession beforeTutorial;
        FormationBattleModel beforeTutorialModel;
        bool tutorialTraitRead;

        internal void BeginFirstBattleTutorial()
        {
            if (PvpModeActive) return;
            if (Campaign?.IsTutorial != true)
            {
                beforeTutorial = Session;
                beforeTutorialModel = Model;
            }
            tutorialTraitRead = false;
            CloseFormationMenu();
            CancelFormationDrag();
            CancelFormationEquipmentInteraction();
            CloseFormationEquipmentDetails();
            SetNewFormationSession(FormationShopSession.CreateTutorial(), true);
            formationStartPage = FormationStartPage.Closed;
        }

        internal void EndFirstBattleTutorial()
        {
            CancelFormationBattleOpening();
            EndFormationBoardUnfold();
            CloseCampaignPanels();
            CloseFormationTraitDetails();
            CloseFormationInspection();
            CancelFormationEquipmentInteraction();
            CloseFormationEquipmentDetails();
            SetMarketVisible(false);
            OpenFormationStart();
            Session = beforeTutorial;
            Model = beforeTutorialModel;
            beforeTutorial = null;
            beforeTutorialModel = null;
            if (Model == null || Session == null) return;
            seed = Session.Seed;
            SelectFormationTerrain(Session.Run);
            approvedShop?.ResetShopPresentation();
            approvedShop?.SyncShopBenchModels();
            EnsureFormationArt();
            SyncActors();
            SetFormationView(false, true);
        }

        void TickFirstBattleTutorial()
        {
            if (!Ready || Campaign?.IsTutorial != true || FormationStartOverlayVisible ||
                Model.Phase != FormationPhase.Preparation) return;
            if (SelectedFormationTraitId == "迅攻" && Campaign.TraitCount("迅攻") >= 2)
                tutorialTraitRead = true;
        }

        internal int TutorialStep()
        {
            var dog = Shop.Bench.FirstOrDefault(p => p.Id == "CARD_M03" && p.Star >= 2);
            if (dog == null) return 0;
            if (!Session.Seats.InLineup(dog.Instance)) return 1;
            if (Campaign.TraitCount("迅攻") < 2) return 2;
            if (!tutorialTraitRead) return 3;
            var ammo = Campaign.AllEquipment.FirstOrDefault(i => i.Key == "AD");
            if (ammo == null) return 4;
            bool tool = Campaign.AllEquipment.Any(i => i.Key == FormationCampaignRun.RemoverKey);
            if (ammo.Owner == 0) return tool ? 5 : 7;
            return tool ? 6 : 8;
        }

        void DrawFirstBattleTutorial()
        {
            if (Campaign?.IsTutorial != true || Model.Phase != FormationPhase.Preparation ||
                formationMenuOpen || formationExitOpen || CampaignInteractionBlocked || shopOddsVisible) return;
            int step = TutorialStep();
            Rect source = default, target = default;
            Rect Piece(string id) => FormationPieceRect(Shop.Bench.First(p => p.Id == id).Instance);
            Rect Item(string key)
            {
                var item = Campaign.Inventory.FirstOrDefault(i => i.Key == key);
                return item != null && TryEquipmentTilePoint(item.Instance, out var point)
                    ? new Rect(point.x - 24, point.y - 22, 48, 44) : default;
            }
            string title, hint;
            if (ViewingDefenders)
            {
                title = "返回布阵";
                hint = "按 V 切回己方棋盘，继续教学。";
            }
            else if (marketVisible && step != 0)
            {
                title = "关闭商店";
                hint = "按 Tab 收起商店，查看己方棋盘和备战席。";
                source = FormationCoinRect;
            }
            else if (FormationTraitDetailsOpen && tutorialTraitRead)
            {
                title = "迅攻已激活";
                hint = "两人攻速提高。再点左侧「迅攻」收起详情。";
            }
            else switch (step)
            {
                case 0:
                    title = "招募与升星";
                    hint = marketVisible ? "点击第一张游击队猎犬。三只一星猎犬会自动合成一只二星。" :
                        "按 Tab 或点击右下金币打开商店。备战席里已有两只一星猎犬。";
                    source = marketVisible ? FormationOfferRect(0) : FormationCoinRect;
                    break;
                case 1:
                    title = "近战上阵";
                    hint = "把二星猎犬从备战席拖到己方可部署格，靠前放置，让它先接敌。";
                    source = Piece("CARD_M03");
                    break;
                case 2:
                    title = "布置后排";
                    hint = "把游击队狙击手拖到猎犬后方。两种不同的迅攻角色可激活羁绊。";
                    source = Piece("CARD_M16");
                    break;
                case 3:
                    title = "查看羁绊";
                    hint = "点击左侧「迅攻」，查看已激活的两人效果。同名角色只计一次。";
                    source = FormationTraitSidebarRect;
                    break;
                case 4:
                    title = "合成破阵弹";
                    hint = "把右侧的钢刃拖到护甲板上，在弹窗中确认合成。";
                    source = Item("A");
                    target = Item("D");
                    break;
                case 5:
                case 6:
                    var owner = Campaign.AllEquipment.First(i => i.Key == "AD").Owner;
                    title = owner == 0 ? "装备破阵弹" : "拆卸装备";
                    hint = owner == 0 ? "把右侧破阵弹拖给猎犬。命中能降低敌方护甲。" :
                        "把右上角的拆卸器拖给佩戴者。会消耗一次，全部装备退回物品栏。";
                    source = owner == 0 ? Item("AD") : FormationEquipmentToolRect(FormationCampaignRun.RemoverKey);
                    target = owner == 0 ? Piece("CARD_M03") : FormationPieceRect(owner);
                    break;
                case 7:
                    title = "重新配装";
                    hint = "破阵弹已退回。把它拖给后排狙击手，让远程攻击也能破甲。";
                    source = Item("AD");
                    target = Piece("CARD_M16");
                    break;
                default:
                    title = "开始进攻";
                    hint = "点击「开始进攻」。击败守军后，至少一名己方本体要在限时内进入蓝门。";
                    source = FormationStartRect;
                    break;
            }
            if (Event.current.type != EventType.Repaint) return;
            var gold = FormationHudChrome.WarmGoldLight;
            if (source.width > 0) ApprovedUi.Border(source, gold, 3);
            if (target.width > 0) ApprovedUi.Border(target, FormationHudChrome.TechCyan, 3);
            float y = marketVisible ? FormationMarketRect.yMax + 8 : 80;
            var r = FormationTraitDetailsOpen ? new Rect(624, y, 566, 54) : new Rect(261, y, 758, 54);
            Fill(r, new Color(.035f,.075f,.105f,.96f));
            Fill(new Rect(r.x,r.y,4,54),gold);
            OperationsLabel(new Rect(r.x+15,y+5,154,44), $"教学 {step+1}/9  {title}", 15,gold,true);
            OperationsLabel(new Rect(r.x+176,y+5,r.width-180,44),hint,14,Color.white);
        }
    }
}
