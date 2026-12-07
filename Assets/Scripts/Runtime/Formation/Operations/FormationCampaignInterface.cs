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
            var style=new GUIStyle(approvedShop.LoopText(size,align,FormationHudChrome.IvoryText,bold?650:400));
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
            var parts = new List<string>(3);
            if (Campaign.SynergyTrial?.Trait.Id == "泥岩") parts.Add($"巨像经验 {Campaign.MudrockXP}");
            if (Campaign.FreeRefreshes > 0) parts.Add($"免费刷新券 ×{Campaign.FreeRefreshes}");
            if (Campaign.PendingDeliveries > 0) parts.Add($"待领奖励 ×{Campaign.PendingDeliveries}");
            if (parts.Count == 0) return;
            float left = showHope ? ReunionHopePanelRect.xMax + 8 : 117;
            string barText = string.Join("  ·  ", parts);
            var barRect = new Rect(left, FormationExperienceRect.yMin - 21, 1131 - left, 18);
            OperationsLabel(new Rect(barRect.x, barRect.y + 1, barRect.width, barRect.height), barText,
                11, new Color(0.02f, 0.04f, 0.08f, 0.85f), true);
            OperationsLabel(barRect, barText, 11, FormationHudChrome.TechCyan, true);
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
            Fill(new Rect(0,64,1280,656),new Color(.02f,.03f,.07f,.72f));
            var r=CampaignWindowRect;
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("campaign-modal-bezel", 936, 525, 6f, 18f, 6f, 18f);
                FormationHudChrome.DrawTinted(r, bezel, Color.white);
                FormationHudChrome.DrawDiamond(new Vector2(r.x + 24, r.y + 33), 5f, FormationHudChrome.WarmGold);
                FormationHudChrome.DrawDivider(r.x + 22, r.y + 62, r.width - 44);
            }
            OperationsLabel(new Rect(r.x+36,r.y+17,r.width-100,32),title,22,FormationHudChrome.IvoryText,true);
            if (!string.IsNullOrEmpty(subtitle))
                OperationsLabel(new Rect(r.x+36,r.y+46,r.width-90,18),subtitle,12,FormationHudChrome.MutedText);
            if(close&&Button(new Rect(r.xMax-57,r.y+15,38,30),"×"))CloseCampaignPanels();
            return r;
        }
        void DrawCampaignFinished()
        {
            bool won = Campaign.Won;
            var r=CampaignWindow(won ? "全线突破 · 挑战通关" : "挑战结束",
                won ? "OPERATION COMPLETE  ·  THREE PLANES CLEARED" : "CAMPAIGN CONCLUDED", AwaitingOptionalRewards);
            if (Event.current.type == EventType.Repaint)
            {
                if (won)
                {
                    FormationHudChrome.DrawTinted(new Rect(r.center.x - 420, r.y - 40, 840, 220),
                        SettlementVictoryAura(), new Color(1f, 1f, 1f, .65f));
                }
                Fill(new Rect(r.x + 2, r.y + 1, r.width - 4, 3),
                    won ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.CrimsonAccent);
            }
            if (Campaign.DifficultyResult is { } result)
            {
                float x = r.x + 28f, w = r.width - 56f;
                // Hero summary cards row
                var summaryWell = new Rect(x, r.y + 82, w, 148);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(summaryWell,
                        FormationHudChrome.RecessedWell("campaign-finish-well", 880, 148, 6f, 14f, 6f, 14f,
                            won ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonAccent), Color.white);
                    Fill(new Rect(summaryWell.x + 1, summaryWell.y + 10, 3, summaryWell.height - 20),
                        won ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonAccent);
                }

                // Grade emblem on left
                var emblem = new Rect(summaryWell.x + 22, summaryWell.y + 20, 108, 108);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(emblem, won ? new Color(.22f, .17f, .06f, .92f) : new Color(.20f, .07f, .09f, .90f));
                    ApprovedUi.Border(emblem, won ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.CrimsonAccent, 2f);
                    ApprovedUi.Border(new Rect(emblem.x + 4, emblem.y + 4, emblem.width - 8, emblem.height - 8),
                        won ? (Color)FormationHudChrome.MutedGold : FormationHudChrome.CrimsonLip, 1f);
                }
                OperationsLabel(new Rect(emblem.x, emblem.y + 8, emblem.width, 20), won ? "综合评级" : "结算状态",
                    11, FormationHudChrome.MutedText, true, TextAnchor.MiddleCenter);
                OperationsLabel(new Rect(emblem.x, emblem.y + 26, emblem.width, 72),
                    result.Won ? result.Grade : "—", result.Won ? 48 : 34,
                    result.Won ? FormationHudChrome.WarmGoldLight : FormationHudChrome.CrimsonAccent, true, TextAnchor.MiddleCenter);

                float mx = emblem.xMax + 26f;
                OperationsLabel(new Rect(mx, summaryWell.y + 20, 180, 22), "挑战难度", 12, FormationHudChrome.MutedText, true);
                OperationsLabel(new Rect(mx, summaryWell.y + 44, 180, 40), $"难度 {result.Difficulty:00}", 28, FormationHudChrome.IvoryText, true);

                OperationsLabel(new Rect(mx + 200, summaryWell.y + 20, 200, 22), "剩余队伍生命", 12, FormationHudChrome.MutedText, true);
                OperationsLabel(new Rect(mx + 200, summaryWell.y + 44, 220, 40), $"{result.SquadHP} / 100", 28,
                    result.SquadHP >= 80 ? SettlementEmerald : FormationHudChrome.TechCyan, true);

                OperationsLabel(new Rect(mx + 440, summaryWell.y + 20, 240, 22), "本局收获", 12, FormationHudChrome.MutedText, true);
                string reward = $"属性点 +{result.PointsAwarded}";
                OperationsLabel(new Rect(mx + 440, summaryWell.y + 44, 240, 40), reward, 26, FormationHudChrome.WarmGoldLight, true);

                if (result.UnlockedDifficulty is int unlocked)
                {
                    var unlockPill = new Rect(mx, summaryWell.y + 98, 232, 28);
                    if (Event.current.type == EventType.Repaint)
                    {
                        Fill(unlockPill, new Color(.22f, .17f, .06f, .92f));
                        ApprovedUi.Border(unlockPill, FormationHudChrome.WarmGold, 1.4f);
                    }
                    OperationsLabel(unlockPill, $"◆ 已解锁新难度 · 难度 {unlocked:00}", 13,
                        FormationHudChrome.WarmGoldLight, true, TextAnchor.MiddleCenter);
                }

                // Tags & build summary card
                var detailWell = new Rect(x, summaryWell.yMax + 16, w, 152);
                if (Event.current.type == EventType.Repaint)
                    FormationHudChrome.DrawTinted(detailWell,
                        FormationHudChrome.RecessedWell("campaign-finish-detail", 880, 152, 4f, 12f, 4f, 12f), Color.white);
                OperationsLabel(new Rect(detailWell.x + 18, detailWell.y + 12, 200, 22), "本局作战档案", 14,
                    FormationHudChrome.WarmGold, true);
                string preplan = FormationCampaignRules.FindRecord(Campaign.PreplanId)?.Name ?? "无";
                CampaignLabel(new Rect(detailWell.x + 18, detailWell.y + 40, detailWell.width - 36, 30),
                    $"最终节点 {Campaign.CurrentNode.Id}  ·  军团等级 {Shop.Level} 级  ·  结余 {Shop.Gold} 金  ·  战略预案：{preplan}", 14, true);
                CampaignLabel(new Rect(detailWell.x + 18, detailWell.y + 76, detailWell.width - 36, 62),
                    result.Tags.Count == 0 ? "环境标签：无负面标签" : "环境标签：" + string.Join("、", result.Tags.Select(tag => tag.Name)), 14);

                int next = result.Difficulty + 1;
                bool canAdvance = result.Won && FormationProgress.CanPlay(next);
                FormationHudChrome.DrawDivider(x, r.yMax - 94, w);
                if (Button(new Rect(x, r.yMax - 74, 210, 46), "返回主页"))
                { OpenFormationStart(canAdvance ? next : result.Difficulty); return; }
                if (Button(new Rect(r.xMax - 266, r.yMax - 74, 238, 46),
                    canAdvance ? $"挑战难度 {next:00}  ›" : "再来一局  ›", true, true))
                    LaunchFormationDifficulty(canAdvance ? next : result.Difficulty);
                return;
            }
            CampaignLabel(new Rect(r.x+25,r.y+110,r.width-50,90),$"进度 {Campaign.CurrentNode.Id}  ·  {Shop.Level}级  ·  {Shop.Gold}金  ·  希望 {Campaign.Hope}\n预案：{FormationCampaignRules.FindRecord(Campaign.PreplanId)?.Name??"无"}",17,true);
            CampaignLabel(new Rect(r.x+25,r.y+210,r.width-50,110),"战备：\n"+string.Join("、",Campaign.AugmentIds.Select(id=>FormationCampaignRules.FindRecord(id)?.Name??id)),15);
            if(Button(new Rect(r.center.x-137.5f,r.yMax-80,275,45),"重新开始",true,true))ResetDemo();
        }
        void DrawPracticeResult()
        {
            var trial=Campaign.SynergyTrial;
            bool riftbeastTrial=trial?.IsRiftbeastTrial==true;
            bool won = Model.Phase == FormationPhase.Won;
            string progress=Campaign.LastTrialProgress;
            if(riftbeastTrial)
            {
                var stats=Model.RiftbeastTrialReadout();
                double dps=Model.Clock>0?stats.PersonalDamage/Model.Clock:0;
                progress=$"场均 {dps:N0}/秒\n"+
                    $"狂躁切割 {stats.SkillCasts} 次  ·  连击 {stats.ComboTriggers} 次  ·  重斩 {stats.HeavyStrikes} 次";
            }
            bool showProgress=!string.IsNullOrEmpty(progress);
            var rows = FormationDamageRankingRows();
            float totalDamage = rows.Sum(row => row.Damage);
            var mvp = rows.FirstOrDefault(row => row.Damage > 0);
            bool showMvp = mvp != null && !riftbeastTrial;
            float panelH = 236f + (showMvp ? 92f : 0f) + (showProgress ? 62f : 0f);
            var r=new Rect(330, Mathf.Round((720f - panelH) * .5f), 620, panelH);

            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(BattleRect, SettlementBackdropVignette(), new Color(1f, 1f, 1f, .78f));
                if (won)
                    FormationHudChrome.DrawTinted(new Rect(r.center.x - 380, r.y - 72, 760, 240),
                        SettlementVictoryAura(), new Color(1f, 1f, 1f, .75f));
                Fill(new Rect(r.x + 4, r.y + 8, r.width, r.height), new Color(.01f, .02f, .05f, .62f));
                FormationHudChrome.DrawTinted(r,
                    FormationHudChrome.NavyConsoleBezel("practice-result-bezel-v2", 620, 390, 6f, 16f, 6f, 16f), Color.white);
                FormationHudChrome.DrawTinted(new Rect(r.x + 2, r.y + 2, r.width - 4, 88),
                    SettlementHeaderBanner(won || riftbeastTrial), Color.white);
            }

            string outcome=riftbeastTrial?"测伤完成":won?"蓝门突破":"挑战失利";
            string title=Campaign.GuardTrialArt is { } guardArt ? FormationCampaignRules.DefenderByArtId(guardArt).Name :
                Campaign.IsMapTrial ? FormationBattleMaps.DisplayName(Campaign.CurrentBoard) :
                Campaign.BossTrialName ?? trial?.Title ?? Campaign.CurrentNode.Id;

            OperationsLabel(new Rect(r.x+24,r.y+12,r.width-160,18),
                won || riftbeastTrial ? "TRIAL CLEARED  ·  演练结算" : "TRIAL FAILED  ·  演练结算",
                11, won || riftbeastTrial ? FormationHudChrome.WarmGold : FormationHudChrome.CrimsonAccent, true);
            OperationsLabel(new Rect(r.x+24,r.y+32,r.width-160,40),$"{title} · {outcome}",25,
                won || riftbeastTrial ? FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText, true);

            if (won && Event.current.type == EventType.Repaint)
            {
                var stamp = new Rect(r.xMax - 120, r.y + 26, 94, 34);
                var prevMatrix = GUI.matrix;
                GUIUtility.RotateAroundPivot(-5f, stamp.center);
                Fill(stamp, new Color(.14f, .09f, .06f, .86f));
                ApprovedUi.Border(stamp, FormationHudChrome.WarmGold, 1.8f);
                OperationsLabel(stamp, "作战胜利", 14, FormationHudChrome.WarmGoldLight, true, TextAnchor.MiddleCenter);
                GUI.matrix = prevMatrix;
            }

            float cy = r.y + 100f;
            string summary=riftbeastTrial ? $"用时 {Model.Clock:0.0}秒  ·  成长 {Campaign.RiftbeastGrowthLayers}/12" :
                $"用时 {Model.Clock:0.0}秒  ·  剩余守军 {Model.RemainingDefenders}/{Model.InitialDefenderCount}  ·  削减 {Model.EncounterProgress:P0}";
            OperationsLabel(new Rect(r.x+24,cy,r.width-48,26),summary,14,FormationHudChrome.TechCyan,true);
            cy += 34f;

            if (showMvp)
            {
                var mvpCard = new Rect(r.x + 24, cy, r.width - 48, 78);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(mvpCard,
                        FormationHudChrome.RecessedWell("practice-mvp-well", 572, 78, 4f, 10f, 4f, 10f, FormationHudChrome.MutedGold), Color.white);
                    Fill(new Rect(mvpCard.x + 1, mvpCard.y + 8, 3, mvpCard.height - 16), FormationHudChrome.WarmGold);
                    var portraitRect = new Rect(mvpCard.x + 14, mvpCard.y + 11, 56, 56);
                    int cost = Shop?.Definition(mvp.CardId)?.Cost ?? 1;
                    FormationHudChrome.DrawTinted(portraitRect, FormationHudChrome.BenchOccupiedBackdrop(cost, 56, 56), Color.white);
                    ApprovedShopPresentation.DrawTestPortrait(new Rect(portraitRect.x + 2, portraitRect.y + 2, 52, 52), mvp.Portrait);
                    ApprovedUi.Border(portraitRect, FormationHudChrome.WarmGold, 1.5f);
                }
                float share = totalDamage > .01f ? mvp.Damage / totalDamage : 0f;
                int deaths = Model.Units.Sum(u => u.Deaths);
                OperationsLabel(new Rect(mvpCard.x + 82, mvpCard.y + 10, 260, 22), $"◆ 本场 MVP  ·  {mvp.Name}", 15,
                    FormationHudChrome.WarmGoldLight, true);
                OperationsLabel(new Rect(mvpCard.x + 82, mvpCard.y + 38, 280, 24),
                    $"总伤害 {mvp.Damage:N0}（占比 {share:P0}）", 14, FormationHudChrome.IvoryText, true);
                OperationsLabel(new Rect(mvpCard.xMax - 154, mvpCard.y + 26, 140, 26),
                    deaths == 0 ? "◆ 零阵亡" : $"全队阵亡 {deaths} 次", 13,
                    deaths == 0 ? SettlementEmerald : FormationHudChrome.MutedText, true, TextAnchor.MiddleRight);
                cy += 90f;
            }

            if(showProgress)
            {
                CampaignLabel(new Rect(r.x+24,cy,r.width-48,54),progress,14,true);
            }

            if(Button(new Rect(r.x+24,r.yMax-68,274,46),"重试本关",true,true)){ResetDemo();return;}
            bool guardTrial = Campaign.GuardTrialArt != null;
            string back = Campaign.IsMapTrial ? "换地图" : guardTrial ? "换守军" :
                Campaign.IsBossTrial ? "返回菜单" : trial == null ? "换关卡" : "换羁绊";
            if (Button(new Rect(r.x+314,r.yMax-68,282,46), back))
                OpenFormationTrialPicker(Campaign.IsMapTrial ? FormationMenuPage.MapTrials : guardTrial ? FormationMenuPage.GuardTrials :
                    Campaign.IsBossTrial ? FormationMenuPage.Actions :
                    trial == null ? FormationMenuPage.DifficultyTrials : FormationMenuPage.SynergyTrials);
        }
        void DrawCampaignInventory()
        {
            var r=CampaignWindow("装备与合成", null);
            var view=new Rect(r.x+20,r.y+80,425,347);var inventory=Campaign.Inventory.ToArray();
            campaignItemScroll=ApprovedUi.BeginDragScrollView(view,campaignItemScroll,new Rect(0,0,403,Mathf.Max(347,inventory.Length*48)));
            for(int i=0;i<inventory.Length;i++)
            {
                var item=inventory[i];var row=new Rect(0,i*48,396,43);
                bool sel = campaignSelectedItem==item.Instance||campaignCombineItem==item.Instance;
                Fill(row,sel ? new Color(0.16f, 0.28f, 0.44f, 0.94f) : new Color(0.08f, 0.12f, 0.20f, 0.86f));
                ApprovedUi.Border(row, sel ? (Color)FormationHudChrome.WarmGold : new Color(0.32f, 0.40f, 0.56f, 0.45f));
                DrawSupplyItem(new Rect(6,row.y+3,36,36),item.Key);
                CampaignLabel(new Rect(51,row.y+10,223,29),item.Name,13,true);
                if(Button(new Rect(280,row.y+6,107,30),campaignSelectedItem==item.Instance?"已选":"选择",true,sel))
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
            var targetView=new Rect(r.x+465,r.y+80,448,347);
            campaignUnitScroll=ApprovedUi.BeginDragScrollView(targetView,campaignUnitScroll,new Rect(0,0,428,Mathf.Max(347,units.Length*77)));
            for(int i=0;i<units.Length;i++)
            {
                var piece=units[i];var equipment=Campaign.Equipment(piece.Instance).ToArray();var row=new Rect(0,i*77,421,71);
                Fill(row,campaignSelectedPiece==piece.Instance ? new Color(0.16f, 0.28f, 0.44f, 0.94f) : new Color(0.08f, 0.12f, 0.20f, 0.86f));
                ApprovedUi.Border(row, new Color(0.32f, 0.40f, 0.56f, 0.45f));
                CampaignLabel(new Rect(8,row.y+5,225,24),Shop.Definition(piece.Id).Name+" "+new string('★',piece.Star)+(Session.Seats.InLineup(piece.Instance)?" · 上阵":" · 备战"),12,true);
                var chosen=inventory.FirstOrDefault(x=>x.Instance==campaignSelectedItem);
                string action = chosen?.Key switch
                {
                    FormationCampaignRun.CopierKey => "复制",
                    FormationCampaignRun.RemoverKey => "卸下装备",
                    FormationCampaignRun.ReforgerKey => "重铸装备",
                    _ => "装备"
                };
                if(Button(new Rect(292,row.y+5,119,26),action,campaignSelectedItem>0))
                {campaignSelectedPiece=piece.Instance;if(UseFormationItem(campaignSelectedItem,piece.Instance,new Vector2(r.x+465+350,r.y+80+i*77+18)).Success)campaignSelectedItem=campaignCombineItem=0;}
                for(int j=0;j<equipment.Length;j++)
                {
                    var slot=new Rect(8+j*134,row.y+35,129,28);
                    Fill(slot, new Color(0.11f, 0.16f, 0.26f, 0.92f));
                    ApprovedUi.Border(slot, new Color(0.38f, 0.48f, 0.66f, 0.55f));
                    DrawSupplyItem(new Rect(slot.x+2,slot.y+2,24,24),equipment[j].Key);
                    TraitLabel(new Rect(slot.x+30,slot.y,95,28),equipment[j].Name+" ⤴",11,FormationHudChrome.IvoryText);
                    if(TraitHit(slot,"卸下全部装备"))
                    {var tool=Campaign.Inventory.FirstOrDefault(x=>x.Key==FormationCampaignRun.RemoverKey);if(tool!=null)UseFormationItem(tool.Instance,piece.Instance,slot.center);else notice="需要装备拆卸器";break;}
                }
            }
            GUI.EndScrollView();
            var first=inventory.FirstOrDefault(x=>x.Instance==campaignSelectedItem);
            var second=inventory.FirstOrDefault(x=>x.Instance==campaignCombineItem);
            if (first != null)
                CampaignLabel(new Rect(r.x+22,r.yMax-84,670,62),first.Name+"："+CampaignItemDescription(first.Key)+(second==null?"":"\n+ "+second.Name),12);
            var recommended = campaignInventoryRecommendedCraft is { } pending &&
                pending.First == campaignSelectedItem && pending.Second == campaignCombineItem
                ? campaignInventoryRecommendedCraft : null;
            bool reforge = first?.Key == FormationCampaignRun.ReforgerKey || second?.Key == FormationCampaignRun.ReforgerKey;
            var label = reforge ? "重铸装备" : recommended is { } craft ? "合成并装备 · " + craft.OwnerName : "合成";
            var apply = new Rect(r.xMax - 226, r.yMax - 78, 198, 34);
            if (Button(apply, label, first != null && second != null, true))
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
            if(Button(new Rect(r.xMax-218,r.yMax-39,190,25),"取消选择"))campaignSelectedItem=campaignCombineItem=0;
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
                var rules = CampaignWindow(Campaign.BossTrialName + " · 首领试玩", $"限时 {Campaign.CurrentNode.TimeLimit:0} 秒");
                CampaignLabel(new Rect(rules.x + 22, rules.y + 84, rules.width - 44, 120), boss.Effect, 15, true);
                return;
            }
            var r=CampaignWindow("路线与记录", null);
            var viewport=new Rect(r.x+22,r.y+78,r.width-44,418);
            campaignRouteScroll=ApprovedUi.BeginDragScrollView(viewport,campaignRouteScroll,new Rect(0,0,viewport.width-18,860));
            CampaignLabel(new Rect(0,0,850,45),"战略预案："+(FormationCampaignRules.FindRecord(Campaign.PreplanId)?.Name??"未选择")+"\n"+FormationCampaignRules.FindRecord(Campaign.PreplanId)?.Effect,13,true);
            float y=58;
            foreach(string id in Campaign.AugmentIds)
            {var a=FormationCampaignRules.FindRecord(id);CampaignLabel(new Rect(0,y,850,53),$"{a?.Tier}档 · {a?.Name}　{a?.Effect}",12);y+=58;}
            y+=10;
            for(int i=0;i<FormationCampaignRules.Nodes.Length;i++)
            {
                var n = FormationCampaignRules.Nodes[i];
                string state = i < Campaign.NodeIndex ? "✓" : i == Campaign.NodeIndex ? "▶" : "·";
                string formation = i == Campaign.NodeIndex ? Model.GuardFormationName : null;
                string details = n.Kind == "补给" ? "补给五选一" : $"{Campaign.DefenseCount(n)} 名守军";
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
            string time=double.IsPositiveInfinity(limit)?"不限时":$"{limit:0}秒";
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 &&
                !CampaignWindowRect.Contains(Event.current.mousePosition))
            {
                CloseCampaignPanels();
                Event.current.Use();
                return;
            }
            var r=CampaignWindow("守军信息",title+" · "+time);
            if(Button(new Rect(r.x+22,r.y+74,112,29),"本关守军",true,!campaignScoutOwn))
            {campaignScoutOwn=false;campaignScoutScroll=Vector2.zero;}
            if(Button(new Rect(r.x+140,r.y+74,112,29),"我方阵容",true,campaignScoutOwn))
            {campaignScoutOwn=true;campaignScoutScroll=Vector2.zero;}
            if(Model.Phase==FormationPhase.Preparation&&Button(new Rect(r.xMax-170,r.y+74,148,29),
                ViewingDefenders?"返回布阵":"查看布防 [V]"))
            {CloseCampaignPanels();ToggleFormationView();return;}
            if(campaignScoutOwn)
            {
                var lineup=Model.Units.Where(unit=>unit.Enabled).ToArray();
                var area=new Rect(r.x+22,r.y+114,r.width-44,r.height-134);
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
                    if(Button(new Rect(r.x+22+(i-1)*219,r.y+112,207,34),$"{i}档 · 生命×{FormationCampaignRules.EncounterHealthScale(i):0.##}",true,Campaign.CurrentEncounterTier==i))
                    {Campaign.CurrentEncounterTier=i;RefreshCampaignPreparation();}
                int tier=Campaign.CurrentEncounterTier;
                string reward=new[]{"蓝球","2蓝球","金球+蓝球","2金球+彩球"}[tier-1];
                OperationsLabel(new Rect(r.x+22,r.y+151,r.width-44,24),$"攻击×{FormationCampaignRules.EncounterAttackScale(tier):0.##}  ·  额外奖励：{reward}",12,FormationHudChrome.WarmGold,true);
            }
            float top=encounter?182:114;
            var view=new Rect(r.x+22,r.y+top,r.width-44,r.height-top-18);
            campaignScoutScroll=ApprovedUi.BeginDragScrollView(view,campaignScoutScroll,new Rect(0,0,view.width-18,Mathf.Max(view.height,Model.Defenders.Count*110)));
            int row=0;
            foreach(var d in Model.Defenders)
            {
                float y = row++ * 110;
                if (y + 102 < campaignScoutScroll.y || y > campaignScoutScroll.y + view.height) continue;
                var card = new Rect(0,y,view.width-18,102);
                Fill(card, new Color(0.08f, 0.12f, 0.21f, 0.92f));
                ApprovedUi.Border(card, new Color(0.32f, 0.42f, 0.58f, 0.50f));
                var guard=FormationCampaignRules.DefenderByArtId(d.ArtId);
                bool front=d.FrontGuardPost ?? (guard != null && guard.Role<=2);
                string role=guard==null?"":(front?"前排":"后排")+(guard.Rarity==6?" · 六星":"");
                Color accent=front ? (Color)FormationHudChrome.TechCyan : FormationHudChrome.CrimsonAccent;
                Fill(new Rect(0,y,3,102),accent);
                OperationsLabel(new Rect(12,y+6,80,25),role,12,accent,true);
                OperationsLabel(new Rect(94,y+4,210,31),d.Name,17,FormationHudChrome.IvoryText,true);
                string life = d.HasBossHealthPhases
                    ? $"总生命 {d.MaxHealth + Model.GuardFutureHealth(d):0}（{d.BossHealthPhaseCount}段）"
                    : $"生命 {d.MaxHealth:0}";
                OperationsLabel(new Rect(300,y+4,card.width-398,30),$"{life}　攻击 {d.Attack:0}　护甲 {d.Armor:0}　法抗 {d.MagicResistance:0}　射程 {d.Range:0.0}",
                    12,FormationHudChrome.IvoryText,true);
                FormationHudChrome.DrawDivider(12,y+36,card.width-120);
                OperationsLabel(new Rect(12,y+42,card.width-115,20),$"技力 {d.SkillCharge:0}/{d.SkillRequired:0}　攻速 {d.Interval:0.00}s　格位 {d.Position}",11,FormationHudChrome.MutedText);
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
