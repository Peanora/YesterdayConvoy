using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        bool campaignInventoryOpen,campaignFormationOpen,campaignRouteOpen,campaignScoutingOpen,campaignResultSettled,campaignSeaPainting;
        bool campaignRewardChoiceOpen,campaignResultSummaryOpen;
        int campaignSelectedItem,campaignCombineItem,campaignSelectedPiece;
        Vector2 campaignItemScroll,campaignUnitScroll,campaignRouteScroll,campaignScoutScroll,campaignTraitScroll;
        public FormationCampaignRun Campaign=>Session?.Run;
        bool AwaitingOptionalRewards=>HasGroundRewards||Campaign?.PendingRewardChoices>0;
        bool CampaignModalOpen=>campaignInventoryOpen||campaignFormationOpen||campaignRouteOpen||campaignScoutingOpen||
            campaignRewardChoiceOpen||campaignResultSummaryOpen||formationExitOpen||FormationStrategyHistoryOpen||formationLineupGuideOpen;
        bool CampaignInteractionBlocked=>Campaign!=null&&(CampaignSettlementKeepsBattleView||Campaign.OpeningRewardsPending||
            Campaign.HasBlockingChoice||FormationDecisionClosing||Campaign.Finished&&!AwaitingOptionalRewards||CampaignModalOpen);

        GUIStyle CampaignText(int size=13,bool bold=false,TextAnchor align=TextAnchor.UpperLeft)
        {
            var style=new GUIStyle(approvedShop.LoopText(size,align,FormationPrint.Ink,bold?650:400));
            style.wordWrap=true;style.clipping=TextClipping.Clip;return style;
        }
        void CampaignLabel(Rect rect,string value,int size=13,bool bold=false)=>GUI.Label(rect,value??"",CampaignText(size,bold));
        void TickCampaignSettlement()
        {
            if (campaignResultSettled)
            {
                TickCampaignSettlementPresentation();
                return;
            }
            if(Campaign==null||(Campaign.IsPractice&&Campaign.SynergyTrial==null)||
                (Model.Phase!=FormationPhase.Won&&Model.Phase!=FormationPhase.Lost))return;
            campaignResultSettled=true;
            var receipt = Session.SettleBattle(Model.Phase==FormationPhase.Won,Model.EncounterProgress,
                Model.InitialDefenderCount,Model.RemainingDefenders,Model.BossAlive);
            if (Campaign.LastBattleSettlement is { } result && result.NodeId == Campaign.CurrentNode.Id)
            {
                int battleGold = receipt == null ? 0 : Shop.Gold - receipt.GoldBefore - result.Gold;
                StartCampaignSettlementPresentation(battleGold);
            }
            notice=Campaign.LastTrialProgress??Campaign.LastSummary;
        }
        public ShopTrialModel.Result ChooseCampaignOption(int index)
        {
            if(Campaign==null)return new ShopTrialModel.Result{Message="当前为旧试玩模式"};
            var result=Session.Choose(index);notice=result.Message;
            if(result.Success)RefreshCampaignPreparation();
            return result;
        }
        public bool ContinueCampaign()
        {
            if(Campaign==null||Campaign.HasBlockingChoice||FormationDecisionClosing||Campaign.Finished||openingGroundBall!=null)return false;
            Session.SavePositions(Model);
            if(!Session.AdvanceNode(SelectFormationTerrain))return false;
            FormationStrategyHistoryOpen=false;
            campaignResultSettled=false;lastSoundAt=-10;selectedPiece=0;formationInspectedTag=null;
            RefreshCampaignPreparation();SetMarketVisible(false);SetFormationView(false);
            notice=Campaign.CurrentNode.Kind=="补给"?"选择补给。":"新防线已经公开。";
            return true;
        }
        void TickCampaignSupplyAdvance()
        {
            if (!formationMenuOpen && !formationExitOpen && Model.Phase == FormationPhase.Preparation &&
                Campaign is { NodeSettled: true } run && run.CurrentNode.Kind == "补给")
                ContinueCampaign();
        }
        void RefreshCampaignPreparation()
        {
            if(Model.Phase==FormationPhase.Preparation)
            {
                Session.ApplyTo(Model);Model.BindCampaign(Campaign);
                SelectFirstLineup();SyncActors();approvedShop?.SyncShopBenchModels();
            }
        }
        void CampaignAction(ShopTrialModel.Result result)
        {notice=result.Message;if(result.Success)RefreshCampaignPreparation();}
        internal bool OpenGroundRewardChoices()
        {
            if(Campaign?.PendingRewardChoices>0&&!CombatViewActive&&!CampaignInteractionBlocked)
            {
                CloseCampaignPanels(); SetMarketVisible(false); CloseFormationTraitDetails();
                campaignRewardChoiceOpen=true;
                return true;
            }
            return false;
        }
        internal ShopTrialModel.Result ChooseGroundRewardOption(int index)
        {
            var result=Campaign.ChooseReward(index);
            CampaignAction(result);
            if(Campaign.PendingRewardChoices==0)campaignRewardChoiceOpen=false;
            return result;
        }
        void CloseCampaignPanels()
        {
            CloseFormationLineupGuide();
            campaignInventoryRecommendedCraft = null;
            campaignInventoryOpen=campaignRouteOpen=campaignScoutingOpen=campaignRewardChoiceOpen=campaignResultSummaryOpen=false;
            CloseFormationTacticalDecisions();
            FormationStrategyHistoryOpen=false;
            rewardHistoryOpen=false;formationExitOpen=false;
            CloseFormationInspection();CloseFormationRouteDetails();CloseFormationEquipmentDetails();CancelFormationEquipmentInteraction();CancelFormationDrag();
        }

        bool FormationSeaControlsVisible => Model.Phase == FormationPhase.Preparation &&
            !MarketVisible && !ShopPanelTransitioning && Campaign.TraitCount("海嗣") >= 2;

        float FormationSeaControlsTop => ReunionHopePanelVisible ? ReunionHopePanelRect.yMin - 50 : 575;

        void EnterFormationSeaPaintingFromDecision()
        {
            CloseCampaignPanels();
            SetMarketVisible(false);
            campaignSeaPainting = true;
            SetFormationView(true);
        }

        void DrawCampaignToolbar()
        {
            if(Campaign==null)return;
            if(FormationSeaControlsVisible)
            {
                float controlsTop = FormationSeaControlsTop;
                if(OperationsButton(new Rect(16,controlsTop,145,21),campaignSeaPainting?"完成溟痕布置":"布置溟痕",campaignSeaPainting))
                {
                    if (campaignSeaPainting) campaignSeaPainting = false;
                    else EnterFormationSeaPaintingFromDecision();
                }
                if(campaignSeaPainting&&OperationsButton(new Rect(16,controlsTop+25,145,21),"恢复推荐"))
                {Campaign.SeaCellIds.Clear();Model.RefreshSeaPreview();}
            }
            bool showHope = ReunionHopePanelVisible;
            if (showHope) DrawReunionHopePanel();
            string resources=$"刷新券 {Campaign.FreeRefreshes}";
            if(Campaign.SynergyTrial?.Trait.Id=="泥岩")resources=$"巨像培育经验 {Campaign.MudrockXP} · "+resources;
            if(!string.IsNullOrEmpty(notice)&&notice!=Campaign.SynergyTrial?.Hint&&
                !(Campaign.ShowsHopeRewards&&notice==Campaign.LastTrialProgress))resources+="  ·  "+notice;
            float left = showHope ? ReunionHopePanelRect.xMax + 8 : 117;
            string barText = resources + (Campaign.PendingDeliveries > 0 ? "  ·  库存待领 " + Campaign.PendingDeliveries + " 份" : "");
            var barRect = new Rect(left, FormationExperienceRect.yMin - 20, 1131 - left, 17);
            OperationsLabel(new Rect(barRect.x, barRect.y + 1, barRect.width, barRect.height), barText,
                10, new Color(0.02f, 0.04f, 0.08f, 0.85f));
            OperationsLabel(barRect, barText, 10, new Color(0.86f, 0.90f, 0.96f, 0.95f));
        }
        void DrawCampaignOverlays()
        {
            if(Campaign==null || CampaignSettlementKeepsBattleView)return;
            if (DrawSupplyChoice())
            {
                ResetFormationDecisionPresentation();
                return;
            }
            if (DrawFormationDecision()) return;
            if(Campaign.Finished&&(campaignResultSummaryOpen||!CampaignSettlementResultVisible&&!AwaitingOptionalRewards))
            {DrawCampaignFinished();return;}
            if(FormationStrategyHistoryOpen)DrawFormationStrategyHistory();
            else if(campaignInventoryOpen)DrawCampaignInventory();
            else if(campaignRouteOpen)DrawCampaignRoute();
            else if(campaignScoutingOpen)DrawCampaignScouting();
        }
        static Rect CampaignWindowRect => new Rect(172, 82, 936, 525);
        Rect CampaignWindow(string title,string subtitle,bool close=true)
        {
            Fill(new Rect(0,64,1280,650),new Color(.04f,.07f,.10f,.65f));
            var r=CampaignWindowRect;
            FormationPrint.Panel(r);
            Fill(new Rect(r.x+1,r.y+1,r.width-2,3),FormationPrint.Blue);
            FormationPrint.Text(new Rect(r.x+22,r.y+18,r.width-90,30),title,24,FormationPrint.Ink,true);
            FormationPrint.Text(new Rect(r.x+22,r.y+49,r.width-48,32),subtitle,13,FormationPrint.Muted,false,TextAnchor.MiddleLeft,true);
            if(close&&Button(new Rect(r.xMax-57,r.y+15,38,30),"×"))CloseCampaignPanels();
            return r;
        }
        void DrawCampaignFinished()
        {
            var r=CampaignWindow(Campaign.Won?"三个位面突破 · 挑战完成":"挑战结束",Campaign.Won?"你的军阵已突破最终防线。":Campaign.SquadHP<=0?"队伍生命已耗尽，本局构筑到此结束。":"未能突破最终防线，本局挑战结束。",AwaitingOptionalRewards);
            if (Campaign.DifficultyResult is { } result)
            {
                string grade = result.Won ? $"评级 {result.Grade}" : "本局未通关";
                FormationPrint.RuleLine(r.x+25,r.y+95,r.width-50);
                FormationPrint.Text(new Rect(r.x+25,r.y+110,131,49),$"难度 {result.Difficulty:00}",25,FormationPrint.Ink,true);
                FormationPrint.Text(new Rect(r.x+170,r.y+110,180,49),grade,25,FormationPrint.Red,true);
                FormationPrint.Text(new Rect(r.x+354,r.y+110,r.width-379,49),$"队伍生命 {result.SquadHP}/100",25,FormationPrint.Blue,true);
                string reward = $"本次获得 {result.PointsAwarded} 点属性点";
                if (result.UnlockedDifficulty is int unlocked) reward += $"   ·   已解锁难度 {unlocked:00}";
                FormationPrint.Text(new Rect(r.x+25,r.y+174,r.width-50,37),reward,19,FormationPrint.Blue,true);
                CampaignLabel(new Rect(r.x+25,r.y+234,r.width-50,77), result.Tags.Count == 0 ? "本局无负面标签" :
                    "本局标签    " + string.Join("、", result.Tags.Select(tag => tag.Name)), 16);
                int next = result.Difficulty + 1;
                bool canAdvance = result.Won && FormationProgress.CanPlay(next);
                FormationPrint.RuleLine(r.x+25,r.yMax-103,r.width-50);
                if (Button(new Rect(r.x + 25, r.yMax - 80, 204, 45), "返回开始页"))
                { OpenFormationStart(canAdvance ? next : result.Difficulty); return; }
                if (Button(new Rect(r.xMax - 255, r.yMax - 80, 230, 45),
                    canAdvance ? $"挑战难度 {next:00}" : "再挑战本档", true, true))
                    LaunchFormationDifficulty(canAdvance ? next : result.Difficulty);
                return;
            }
            CampaignLabel(new Rect(r.x+25,r.y+120,r.width-50,90),$"抵达 {Campaign.CurrentNode.Id}  ·  等级 {Shop.Level}  ·  金币 {Shop.Gold}  ·  希望 {Campaign.Hope}\n战略预案：{FormationCampaignRules.FindRecord(Campaign.PreplanId)?.Name??"未选择"}",18,true);
            CampaignLabel(new Rect(r.x+25,r.y+220,r.width-50,110),"本局战略战备：\n"+string.Join("、",Campaign.AugmentIds.Select(id=>FormationCampaignRules.FindRecord(id)?.Name??id)),15);
            if(Button(new Rect(r.center.x-137.5f,r.yMax-80,275,45),"重新开始完整挑战",true,true))ResetDemo();
        }
        void DrawPracticeResult()
        {
            var trial=Campaign.SynergyTrial;
            bool riftbeastTrial=trial?.IsRiftbeastTrial==true;
            string progress=Campaign.LastTrialProgress;
            if(riftbeastTrial)
            {
                var stats=Model.RiftbeastTrialReadout();
                double dps=Model.Clock>0?stats.PersonalDamage/Model.Clock:0;
                progress=$"裂兽场均 {dps:N0}/秒\n"+
                    $"狂躁切割 {stats.SkillCasts} 次  ·  连击补击 {stats.ComboTriggers} 次  ·  重斩 {stats.HeavyStrikes} 次";
            }
            bool showProgress=!string.IsNullOrEmpty(progress);
            var r=new Rect(350,198,580,showProgress?270:234);FormationPrint.Panel(r);
            string outcome=riftbeastTrial?"测伤完成":Model.Phase==FormationPhase.Won?"蓝门突破":"本关失利";
            string title=Campaign.GuardTrialArt is { } guardArt ? FormationCampaignRules.DefenderByArtId(guardArt).Name :
                Campaign.IsMapTrial ? FormationBattleMaps.DisplayName(Campaign.CurrentBoard) :
                Campaign.BossTrialName ?? trial?.Title ?? Campaign.CurrentNode.Id;
            CampaignLabel(new Rect(r.x+25,r.y+20,r.width-50,40),$"{title}  ·  {outcome}",25,true);
            string summary=riftbeastTrial ? $"用时 {Model.Clock:0.0} 秒  ·  本局成长 {Campaign.RiftbeastGrowthLayers}/12 层" :
                $"用时 {Model.Clock:0.0} 秒  ·  剩余守军 {Model.RemainingDefenders}/{Model.InitialDefenderCount}  ·  守军生命削减 {Model.EncounterProgress:P0}";
            CampaignLabel(new Rect(r.x+25,r.y+84,r.width-50,35),summary,15);
            if(showProgress)CampaignLabel(new Rect(r.x+25,r.y+122,r.width-50,67),progress,14,true);
            if(Button(new Rect(r.x+25,r.yMax-72,254,46),"重试本关",true,true)){ResetDemo();return;}
            bool guardTrial = Campaign.GuardTrialArt != null;
            string back = Campaign.IsMapTrial ? "选择其他地图" : guardTrial ? "选择其他守军" :
                Campaign.IsBossTrial ? "返回系统菜单" : trial == null ? "选择其他关卡" : "选择其他羁绊";
            if (Button(new Rect(r.x+296,r.yMax-72,259,46), back))
                OpenFormationTrialPicker(Campaign.IsMapTrial ? FormationMenuPage.MapTrials : guardTrial ? FormationMenuPage.GuardTrials :
                    Campaign.IsBossTrial ? FormationMenuPage.Actions :
                    trial == null ? FormationMenuPage.DifficultyTrials : FormationMenuPage.SynergyTrials);
        }
        void DrawCampaignInventory()
        {
            var r=CampaignWindow("装备与合成","选择物品后对角色使用，也可选两件物品合成，或选择重铸炉与装备进行重铸。");
            var view=new Rect(r.x+20,r.y+97,425,330);var inventory=Campaign.Inventory.ToArray();
            campaignItemScroll=ApprovedUi.BeginDragScrollView(view,campaignItemScroll,new Rect(0,0,403,Mathf.Max(330,inventory.Length*48)));
            for(int i=0;i<inventory.Length;i++)
            {
                var item=inventory[i];var row=new Rect(0,i*48,396,43);
                Fill(row,campaignSelectedItem==item.Instance||campaignCombineItem==item.Instance?FormationPrint.Paper:FormationPrint.PanelPaper);
                ApprovedUi.Border(row,FormationPrint.Hairline);
                DrawSupplyItem(new Rect(6,row.y+3,36,36),item.Key);
                CampaignLabel(new Rect(51,row.y+10,223,29),item.Name,13,true);
                if(Button(new Rect(280,row.y+6,107,30),campaignSelectedItem==item.Instance?"已选第一件":"选择"))
                {
                    if (campaignSelectedItem == 0 || campaignSelectedItem == item.Instance)
                    {
                        campaignSelectedItem = item.Instance;
                        campaignCombineItem = 0;
                        campaignInventoryRecommendedCraft = null;
                    }
                    else
                    {
                        campaignCombineItem = item.Instance;
                        campaignInventoryRecommendedCraft = FindFormationGuideCraft(campaignSelectedItem, campaignCombineItem);
                    }
                }
            }
            GUI.EndScrollView();
            var units=Shop.Bench.OrderByDescending(p=>Session.Seats.InLineup(p.Instance)).ThenBy(p=>p.Instance).ToArray();
            var targetView=new Rect(r.x+465,r.y+97,448,330);
            campaignUnitScroll=ApprovedUi.BeginDragScrollView(targetView,campaignUnitScroll,new Rect(0,0,428,Mathf.Max(330,units.Length*77)));
            for(int i=0;i<units.Length;i++)
            {
                var piece=units[i];var equipment=Campaign.Equipment(piece.Instance).ToArray();var row=new Rect(0,i*77,421,71);
                Fill(row,campaignSelectedPiece==piece.Instance?FormationPrint.Paper:FormationPrint.PanelPaper);
                ApprovedUi.Border(row,FormationPrint.Hairline);
                CampaignLabel(new Rect(8,row.y+5,225,24),Shop.Definition(piece.Id).Name+" "+new string('★',piece.Star)+(Session.Seats.InLineup(piece.Instance)?" · 上阵":" · 备战"),12,true);
                var chosen=inventory.FirstOrDefault(x=>x.Instance==campaignSelectedItem);
                string action = chosen?.Key switch
                {
                    FormationCampaignRun.CopierKey => "复制1张",
                    FormationCampaignRun.RemoverKey => "卸下全部装备",
                    FormationCampaignRun.ReforgerKey => "重铸普通装备",
                    _ => "装备所选物品"
                };
                if(Button(new Rect(292,row.y+5,119,26),action,campaignSelectedItem>0))
                {campaignSelectedPiece=piece.Instance;if(UseFormationItem(campaignSelectedItem,piece.Instance,new Vector2(r.x+465+350,r.y+97+i*77+18)).Success)campaignSelectedItem=campaignCombineItem=0;}
                for(int j=0;j<equipment.Length;j++)
                {
                    var slot=new Rect(8+j*134,row.y+35,129,28);
                    Fill(slot,TraitCard);DrawSupplyItem(new Rect(slot.x+2,slot.y+2,24,24),equipment[j].Key);
                    TraitLabel(new Rect(slot.x+30,slot.y,95,28),equipment[j].Name+" ⤴",11,TraitInk);
                    if(TraitHit(slot,"消耗1个拆卸器，卸下此角色全部装备"))
                    {var tool=Campaign.Inventory.FirstOrDefault(x=>x.Key==FormationCampaignRun.RemoverKey);if(tool!=null)UseFormationItem(tool.Instance,piece.Instance,slot.center);else notice="需要装备拆卸器，可在开局和首次进入 2-1 时获得";break;}
                }
            }
            GUI.EndScrollView();
            var first=inventory.FirstOrDefault(x=>x.Instance==campaignSelectedItem);
            var second=inventory.FirstOrDefault(x=>x.Instance==campaignCombineItem);
            CampaignLabel(new Rect(r.x+22,r.yMax-84,670,62),first==null?"基础件：A 钢刃 / B 弹簧 / C 晶片 / D 护甲板 / E 生命核心 / F 战术终端":first.Name+"："+CampaignItemDescription(first.Key)+(second==null?"":"\n第二件："+second.Name),12);
            var recommended = campaignInventoryRecommendedCraft is { } pending &&
                pending.First == campaignSelectedItem && pending.Second == campaignCombineItem
                ? campaignInventoryRecommendedCraft : null;
            bool reforge = first?.Key == FormationCampaignRun.ReforgerKey || second?.Key == FormationCampaignRun.ReforgerKey;
            var label = reforge ? "重铸所选装备" : recommended is { } craft ? "合成并装备 · " + craft.OwnerName : "合成所选两件";
            var apply = new Rect(r.xMax - 226, r.yMax - 78, 198, 34);
            if (Button(apply, label, first != null && second != null))
            {
                if (reforge)
                {
                    bool furnaceFirst = first.Key == FormationCampaignRun.ReforgerKey;
                    UseFormationReforger(furnaceFirst ? first.Instance : second.Instance,
                        furnaceFirst ? second.Instance : first.Instance, apply.center);
                }
                else
                {
                    var combineResult = recommended is { } chosen ? ApplyFormationGuideCraft(chosen, out _) :
                        Campaign.Combine(first.Instance, second.Instance);
                    CampaignAction(combineResult);
                    PlayFormationUiSound(combineResult.Success ? FormationUiSound.EquipCraft : FormationUiSound.Reject);
                }
                campaignSelectedItem = campaignCombineItem = 0;
                campaignInventoryRecommendedCraft = null;
                guideCraftFrame = -1;
            }
            if(Button(new Rect(r.xMax-218,r.yMax-39,190,25),"清空选择"))campaignSelectedItem=campaignCombineItem=0;
        }
        string CampaignItemDescription(string key)
        {
            var data=FormationCampaignRules.FindRecord(key);
            if(data==null)
            {
                var badge = FormationCampaignRun.BadgeTrait(key);
                if (badge != null)
                {
                    var parts = key.Split(':');
                    return "增加「" + badge + "」羁绊标签，占一格装备。每名角色最多携带一枚徽章。\n" +
                        (parts.Length > 2 ? CampaignItemDescription(parts[2]) : "无额外基础属性。");
                }
                return key switch
                {
                    "赤宝石" => "与指定基础装备合成阵营徽章，成品继承该基础装备的属性。",
                    "蓝宝石" => "与指定基础装备合成流派徽章，成品继承该基础装备的属性。",
                    "复制器" => "获得一张目标角色当前形态的一星卡，占用对应卡池库存。",
                    FormationCampaignRun.RemoverKey => "整备时对角色使用，将其全部装备原样退回物品栏。成功卸装才消耗。开局发放 1 个，首次进入 2-1 再补给 1 个。",
                    FormationCampaignRun.ReforgerKey => "拖到普通装备上，随机替换为同档不同装备。对角色使用会重铸并退回其全部普通装备，保留已穿戴的特殊装备。首次进入 2-1 时补给 1 个。",
                    _ => string.Empty
                };
            }
            if (key.Length == 1 && !string.IsNullOrWhiteSpace(data.Effect)) return data.Effect;
            var names=new Dictionary<string,string>{{"attack_pct","攻击"},{"attack_speed","攻速"},{"hp_pct","最大生命"},{"power","能力强度"},{"armor","护甲"},{"mr","法抗"},{"sp_per_second","自然技力/秒"}};
            string stats=string.Join(" / ",data.Stats.Select(p=>(names.TryGetValue(p.Key,out var name)?name:p.Key)+"+"+(p.Key=="attack_pct"||p.Key=="attack_speed"||p.Key=="hp_pct"||p.Key=="power"?(p.Value*100).ToString("0.#")+"%":p.Value.ToString("0.##"))));
            return string.IsNullOrWhiteSpace(stats) ? data.Effect :
                string.IsNullOrWhiteSpace(data.Effect) ? stats : stats + "\n" + data.Effect;
        }
        string CampaignPieceName(int instance)
        {var p=Shop.Bench.FirstOrDefault(x=>x.Instance==instance);return p==null?"自动推荐":Shop.Definition(p.Id).Name;}
        void DrawCampaignRoute()
        {
            if (Campaign.StandaloneBoss is { } boss)
            {
                var rules = CampaignWindow(Campaign.BossTrialName + " · 首领试玩",
                    $"限时 {Campaign.CurrentNode.TimeLimit:0} 秒，清空守军后由存活的进攻方本体进入蓝门。");
                CampaignLabel(new Rect(rules.x + 22, rules.y + 110, rules.width - 44, 100), boss.Effect, 15, true);
                return;
            }
            var r=CampaignWindow("行动记录与发展路线","本次挑战的环境、战略战备和三个位面节点。战斗结束统一结算，补给不发基础收入。");
            var viewport=new Rect(r.x+22,r.y+96,r.width-44,400);
            campaignRouteScroll=ApprovedUi.BeginDragScrollView(viewport,campaignRouteScroll,new Rect(0,0,viewport.width-18,860));
            CampaignLabel(new Rect(0,0,850,45),"战略预案："+(FormationCampaignRules.FindRecord(Campaign.PreplanId)?.Name??"待选择")+"\n"+FormationCampaignRules.FindRecord(Campaign.PreplanId)?.Effect,13,true);
            float y=58;
            foreach(string id in Campaign.AugmentIds)
            {var a=FormationCampaignRules.FindRecord(id);CampaignLabel(new Rect(0,y,850,53),$"{a?.Tier}档 · {a?.Name}　{a?.Effect}",12);y+=58;}
            y+=10;
            for(int i=0;i<FormationCampaignRules.Nodes.Length;i++)
            {
                var n = FormationCampaignRules.Nodes[i];
                string state = i < Campaign.NodeIndex ? "✓" : i == Campaign.NodeIndex ? "▶" : "·";
                string formation = i == Campaign.NodeIndex ? Model.GuardFormationName : null;
                string details = n.Kind == "补给" ? "补给包五选一" : $"{Campaign.DefenseCount(n)} 名守军";
                if (formation != null) details += " · " + formation;
                CampaignLabel(new Rect(0, y, 850, 23), $"{state}  {n.Id}　{n.Kind}　{details}", 12, i == Campaign.NodeIndex);
                y += 25;
            }
            GUI.EndScrollView();
        }
        void DrawCampaignScouting()
        {
            var trial=Campaign.SynergyTrial;
            string title = Campaign.IsStandaloneBossTrial ? Campaign.BossTrialName + " · 首领试玩" :
                trial == null ? $"{Campaign.CurrentNode.Id} · {Campaign.CurrentNode.Kind}" : trial.Title + " · 羁绊试玩";
            if (Model.GuardFormationName is string formation) title += " · " + formation;
            double limit=trial==null?Campaign.CurrentNode.TimeLimit:Model.LimitSeconds;
            string time=double.IsPositiveInfinity(limit)?"不限时":$"{limit:0} 秒";
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                !CampaignWindowRect.Contains(Event.current.mousePosition))
            {
                CloseCampaignPanels();
                Event.current.Use();
                return;
            }
            var r=CampaignWindow("怪物信息",title+" · "+time);
            if(Button(new Rect(r.x+22,r.y+86,112,29),"本关守军",true,!campaignScoutOwn))
            {campaignScoutOwn=false;campaignScoutScroll=Vector2.zero;}
            if(Button(new Rect(r.x+140,r.y+86,112,29),"我方阵容",true,campaignScoutOwn))
            {campaignScoutOwn=true;campaignScoutScroll=Vector2.zero;}
            if(Model.Phase==FormationPhase.Preparation&&Button(new Rect(r.xMax-194,r.y+86,170,29),
                ViewingDefenders?"返回我方布阵":"查看守军部署 [V]"))
            {CloseCampaignPanels();ToggleFormationView();return;}
            if(campaignScoutOwn)
            {
                var lineup=Model.Units.Where(unit=>unit.Enabled).ToArray();
                var area=new Rect(r.x+22,r.y+128,r.width-44,r.height-149);
                campaignScoutScroll=ApprovedUi.BeginDragScrollView(area,campaignScoutScroll,
                    new Rect(0,0,area.width-18,Mathf.Max(area.height,lineup.Length*72)));
                for(int i=0;i<lineup.Length;i++)
                {
                    var unit=lineup[i];float y=i*72;
                    DrawFormationPortrait(new Rect(0,y,57,62),"CARD_"+unit.ArtId);
                    CampaignLabel(new Rect(69,y+3,area.width-101,25),unit.Name+"  "+new string('★',unit.Star),15,true);
                    CampaignLabel(new Rect(69,y+32,area.width-101,22),
                        $"生命 {unit.MaxHealth:0}　攻击 {unit.Attack:0}　护甲 {unit.Armor:0}　法抗 {unit.MagicResistance:0}",12);
                }
                GUI.EndScrollView();return;
            }
            bool encounter=trial==null&&Campaign.CurrentNode.Kind=="遭遇"&&Model.Phase==FormationPhase.Preparation;
            if(encounter)
            {
                for(int i=1;i<=4;i++)
                    if(Button(new Rect(r.x+22+(i-1)*219,r.y+123,207,34),$"{i}档 · HP×{FormationCampaignRules.EncounterHealthScale(i):0.##}",true,Campaign.CurrentEncounterTier==i))
                    {Campaign.CurrentEncounterTier=i;RefreshCampaignPreparation();}
                int tier=Campaign.CurrentEncounterTier;
                string reward=new[]{"蓝球","2个蓝球","金球＋蓝球","2个金球＋彩球"}[tier-1];
                CampaignLabel(new Rect(r.x+22,r.y+163,r.width-44,32),$"当前档攻击×{FormationCampaignRules.EncounterAttackScale(tier):0.##}，额外奖励：{reward}。削减进度严格＞25%才领取；失败照常扣队伍生命并清连胜。",12);
            }
            float top=encounter?199:128;
            var view=new Rect(r.x+22,r.y+top,r.width-44,r.height-top-20);
            campaignScoutScroll=ApprovedUi.BeginDragScrollView(view,campaignScoutScroll,new Rect(0,0,view.width-18,Mathf.Max(view.height,Model.Defenders.Count*110)));
            int row=0;
            foreach(var d in Model.Defenders)
            {
                float y = row++ * 110;
                if (y + 102 < campaignScoutScroll.y || y > campaignScoutScroll.y + view.height) continue;
                var card = new Rect(0,y,view.width-18,102);
                FormationPrint.Panel(card);
                var guard=FormationCampaignRules.DefenderByArtId(d.ArtId);
                bool front=d.FrontGuardPost ?? (guard != null && guard.Role<=2);
                string role=guard==null?"":(front?"前排":"后排")+(guard.Rarity==6?" · 六星":"");
                var accent=front?FormationPrint.Blue:FormationPrint.Red;
                Fill(new Rect(0,y,2,102),accent);
                FormationPrint.Text(new Rect(12,y+6,80,25),role,12,accent,true);
                FormationPrint.Text(new Rect(94,y+4,210,31),d.Name,18,FormationPrint.Ink,true);
                string life = d.HasBossHealthPhases
                    ? $"总生命 {d.MaxHealth + Model.GuardFutureHealth(d):0}（{d.BossHealthPhaseCount}段）"
                    : $"生命 {d.MaxHealth:0}";
                FormationPrint.Text(new Rect(300,y+4,card.width-398,30),$"{life}　攻击 {d.Attack:0}　护甲 {d.Armor:0}　法抗 {d.MagicResistance:0}　射程 {d.Range:0.0}",
                    13,FormationPrint.Ink,true);
                FormationPrint.RuleLine(12,y+36,card.width-120);
                CampaignLabel(new Rect(12,y+42,card.width-115,22),$"技力 {d.SkillCharge:0} / {d.SkillRequired:0}　攻击间隔 {d.Interval:0.00} 秒　部署格 {d.Position}",12);
                string effect = Model.PlaneBossEffect(d) ?? (Campaign.StandaloneBoss is { } boss && d.ArtId == boss.ArtId
                    ? boss.Effect : FormationCampaignRules.DefenderSkillDescription(Campaign.CurrentNode.Id, d.ArtId));
                CampaignLabel(new Rect(12,y+63,card.width-115,37),effect,12);
                if (Event.current.type == EventType.Repaint && art.TryGetValue(d.ArtId,out var source)
                    && !source.Auxiliary && !source.Rear && source.Portrait is Sprite portrait)
                    ApprovedShopPresentation.DrawTestPortrait(new Rect(card.xMax-95,y+5,87,92),portrait);
            }
            GUI.EndScrollView();
        }
        void DrawCampaignSynergies() => DrawFormationTraitSidebar();
        bool ProcessCampaignSeaPointer(EventType type,Vector2 point)
        {
            if(!campaignSeaPainting||Campaign==null)return false;
            if(type!=EventType.MouseUp||CameraTransitioning||!BoardInputRect.Contains(point)||FormationShopBlocksPoint(point))return true;
            var ray=battleCamera.ScreenPointToRay(TacticalViewport.Current.ToScreen(point));
            var plane=new Plane(Vector3.up,new Vector3(0,.12f,0));
            if(!plane.Raycast(ray,out float distance))return true;
            var world=ray.GetPoint(distance);
            int x=Mathf.FloorToInt(world.x+FormationBattleModel.Width*.5f+.0001f),y=Mathf.FloorToInt(world.z+FormationBattleModel.Height*.5f+.0001f);
            if(x<FormationBattleModel.DeploymentColumns+1||x>=FormationBattleModel.Width-1||y<0||y>=FormationBattleModel.Height)
            {notice="溟痕请布置在右侧战场内。";return true;}
            int id=x+y*FormationBattleModel.Width,cap=Campaign.TraitCount("海嗣")>=6?10:Campaign.TraitCount("海嗣")>=4?7:4;
            if(!Campaign.SeaCellIds.Remove(id))
            {if(Campaign.SeaCellIds.Count>=cap){notice="当前羁绊最多布置 "+cap+" 格溟痕。";return true;}Campaign.SeaCellIds.Add(id);}
            Model.RefreshSeaPreview();notice=Model.ValidateSeaPlacement(out string reason)?$"溟痕 {Campaign.SeaCellIds.Count}/{cap} 格；保持上下左右连通。":reason;
            return true;
        }
        void DrawCampaignSeaCells()
        {
            if(Campaign==null||Model.SeaCells.Count==0||Model.Phase!=FormationPhase.Preparation)return;
            lineMaterial.SetPass(0);GL.PushMatrix();GL.MultMatrix(Matrix4x4.identity);GL.Begin(GL.QUADS);
            foreach(var cell in Model.SeaCells)
            {
                if(!FormationPointVisibleInView(cell))continue;
                Vector3 p=ActorWorldPoint(cell)+Vector3.up*.026f;
                GL.Color(new Color(.12f,.60f,.65f,.32f));
                GL.Vertex(p+new Vector3(-.43f,0,-.43f));GL.Vertex(p+new Vector3(-.43f,0,.43f));GL.Vertex(p+new Vector3(.43f,0,.43f));GL.Vertex(p+new Vector3(.43f,0,-.43f));
            }
            GL.End();GL.PopMatrix();
        }
    }
}
