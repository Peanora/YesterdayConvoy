using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Color Dark=new Color(.045f,.075f,.105f,.96f),Panel=ApprovedUi.Paper;
        static readonly Color Cyan=new Color(.28f,.85f,.88f),Gold=new Color(1,.79f,.38f),White=new Color(.9f,.94f,.96f),Muted=new Color(.55f,.67f,.73f);
        static readonly Color DefenderHealthRed = new Color32(226, 53, 58, 255);
        static readonly Color BossHealthRed = new Color32(237, 48, 46, 255);
        const double BossHealthRefillSeconds = .75;
        static readonly Vector2[] DamageNumberOutline =
        {
            new Vector2(-2, 0), new Vector2(2, 0), new Vector2(0, -2), new Vector2(0, 2),
            new Vector2(-1.5f, -1.5f), new Vector2(-1.5f, 1.5f),
            new Vector2(1.5f, -1.5f), new Vector2(1.5f, 1.5f)
        };
        Vector2 formationSynergyScroll,formationRankingScroll;
        GUIStyle formationRankingScrollbar, formationDamageNumberStyle;
        string formationInspectedTag;
        enum FormationMenuPage { Actions, DifficultyTrials, SynergyTrials, GuardTrials, MapTrials, Trials }
        FormationMenuPage formationMenuPage;
        GUIStyle Text(int size,Color color,TextAnchor align=TextAnchor.MiddleLeft)=>ApprovedUi.Text(null,size,align,color,size>=22?650:400);
        static void Fill(Rect rect,Color color)=>ApprovedUi.Fill(rect,color);
        void Label(Rect rect,string text,int size=16,Color? color=null,TextAnchor align=TextAnchor.MiddleLeft)=>GUI.Label(rect,text,Text(size,color??White,align));
        bool Button(Rect rect,string text,bool active=true,bool accent=false) =>
            FormationHudChrome.DarkAction(rect, text, active, accent);
        public static Rect RosterRect(int slot)=>FormationLineupRect(slot);
        void OnGUI()
        {
            var input=Event.current;
            if (input?.type == EventType.KeyDown && input.keyCode == KeyCode.Escape) ApprovedUi.ReleaseScrollDrag();
            if (input?.type == EventType.Layout) TickFormationAchievementNotices();
            if(Ready&&!FormationStartOverlayVisible&&!FormationBoardUnfoldActive&&input!=null&&input.button==0&&(input.type==EventType.MouseDown||input.type==EventType.MouseDrag||input.type==EventType.MouseUp))
            {
                var point=TacticalViewport.Current.FromTopLeft(input.mousePosition);
                if (!CampaignSettlementBlocksPoint(point) && !FormationAchievementToastBlocksPoint(point))
                {
                    if (!ProcessFormationEquipmentPointer(input.type, point) &&
                        !ProcessFormationRewardPointer(input.type, point)) ProcessPointer(input.type,point);
                    else input.Use();
                }
            }
            var previous=GUI.matrix;bool enabled=GUI.enabled;GUI.matrix=TacticalViewport.Current.Matrix;
            BeginFormationUiHoverFrame();
            FormationPrint.OnActionHover = TrackFormationUiHover;
            FormationPrint.OnActionClicked = PlayFormationPrintActionSound;
            try
            {
                if (FormationStartOverlayVisible) { DrawFormationStartOverlay(); return; }
                if (!PvpModeActive) WarmCombatText();
                if(!Ready){DrawFormationStartupLoading(1f);return;}
                if (FormationBoardUnfoldActive)
                {
                    if (StartupLoadingFadeAlpha > 0f) DrawFormationStartupLoading(StartupLoadingFadeAlpha);
                    return;
                }
                if (formationLineupGuideOpen)
                {
                    DrawFormationLineupGuide(outsideRun: false);
                    return;
                }
                GUI.enabled=enabled&&!formationMenuOpen;
                if (DrawStrategyChoice())
                {
                    ResetFormationDecisionPresentation();
                    GUI.enabled=enabled;
                    DrawFormationMenuControls();
                    return;
                }
                if (CampaignSettlementKeepsBattleView)
                {
                    DrawCampaignResult();
                    return;
                }
                if(CombatViewActive)
                {
                    if (PvpModeActive)
                    {
                        if (FormationBattleOpeningActive)
                        {
                            if (FormationOpeningReachedDefenders) DrawPvpCombatWorldLabels();
                            DrawFormationBattleOpening();
                            if (FormationOpeningHudVisible) DrawPvpCombatHudAndRanking();
                            GUI.enabled = enabled;
                            DrawFormationMenuControls();
                            return;
                        }
                        DrawPvpCombatWorldLabels();
                        GUI.enabled = enabled && !formationMenuOpen;
                        DrawPvpCombatHudAndRanking();
                        DrawPvpOverlays();
                        GUI.enabled = enabled;
                        DrawFormationMenuControls();
                        return;
                    }
                    if (FormationBattleOpeningActive)
                    {
                        if (FormationOpeningReachedDefenders) DrawWorldLabels();
                        DrawFormationBattleOpening();
                        if (FormationOpeningHudVisible) DrawFormationCombatHud();
                        else DrawConvoyPauseButton();
                        DrawFormationPauseOverlay();
                        GUI.enabled = enabled;
                        DrawFormationMenuControls();
                        return;
                    }
                    DrawWorldLabels();
                    DrawCommanderWorldLabels();
                    GUI.enabled=enabled&&!formationMenuOpen;
                    DrawFormationCombatHud();
                    DrawFormationCommanderCombatHud();
                    DrawConvoyCombatRanking();
                    DrawFormationPauseOverlay();
                    GUI.enabled=enabled;
                    DrawFormationMenuControls();
                    return;
                }
                GUI.enabled=enabled&&!shopOddsVisible&&!formationMenuOpen&&!CampaignInteractionBlocked&&shopInputBlockedFrame!=Time.frameCount &&
                    !FormationInspectionBlocksPoint(input.mousePosition) && !FormationEquipmentDetailsRect.Contains(input.mousePosition) &&
                    !(EquipmentCombinationPending && EquipmentCombinationRect.Contains(input.mousePosition));
                DrawWorldLabels();DrawFormationTraitActivation();DrawFormationHeader();DrawFormationSidebars();
                DrawCampaignToolbar();
                if (!CampaignSettlementResultVisible) DrawFormationSupplies();
                bool preparing=Model.Phase==FormationPhase.Preparation;
                DrawFormationPreparation();
                DrawFormationResources(preparing);
                DrawFormationScoutControl();
                approvedShop.DrawShopFlows();
                if (preparing && Campaign?.HasBlockingChoice != true && !FormationDecisionClosing)
                    DrawFormationMarket();
                if(!PvpModeActive&&!FormationStrategyHistoryOpen)DrawFormationStrategyHistoryToggle();
                if(!PvpModeActive)DrawFormationCommanderPrepBadge();
                DrawTrialLineupGuideButton();
                if(pointerHeld&&shopDragInstance>0&&Vector2.Distance(formationShopPointer,pointerStart)>6)DrawFormationSaleTargets();
                if(Model.Phase==FormationPhase.Won||Model.Phase==FormationPhase.Lost)
                {
                    if (CampaignSettlementResultVisible)
                        GUI.enabled=enabled&&!shopOddsVisible&&!formationMenuOpen&&!CampaignModalOpen&&
                            shopInputBlockedFrame!=Time.frameCount&&!FormationEquipmentDetailsRect.Contains(input.mousePosition);
                    DrawSettlement();
                }
                GUI.enabled=enabled&&!formationMenuOpen;
                if(shopOddsVisible)DrawFormationOdds();
                bool showingSupply = Campaign?.SupplyPicksRemaining > 0;
                DrawCampaignOverlays();
                if(!CampaignInteractionBlocked&&!formationMenuOpen&&!shopOddsVisible)
                {
                    DrawCampaignTraitOverlay();
                    DrawFormationRouteDetails();
                    bool overlaysEnabled = GUI.enabled;
                    GUI.enabled = overlaysEnabled && !FormationEquipmentDetailsRect.Contains(input.mousePosition);
                    DrawFormationInspection();
                    GUI.enabled = overlaysEnabled;
                    DrawFormationEquipmentOverlay();
                }
                if (!showingSupply && !FormationDecisionVisible && !FormationDecisionClosing) DrawFormationRewardFlights();
                DrawHeldFormationActor();
                DrawFormationOpeningDelivery();
                DrawFormationReunionFeedbackOverlay();
                DrawFormationExitConfirmation();
                GUI.enabled=enabled;
                if (PvpModeActive) DrawPvpOverlays();
                if (!formationExitOpen && !CampaignFinishedSummaryVisible) DrawFormationMenuControls();
                DrawFirstBattleTutorial();
                DrawFormationAchievementToast();
                if (StartupLoadingFadeAlpha > 0f) DrawFormationStartupLoading(StartupLoadingFadeAlpha);
            }
            finally
            {
                CommitFormationUiHoverFrame();
                FormationPrint.OnActionHover = null;
                FormationPrint.OnActionClicked = null;
                if (input?.rawType == EventType.MouseUp && input.button == 0) ApprovedUi.ReleaseScrollDrag();
                GUI.enabled=enabled;GUI.matrix=previous;TacticalViewport.Current.DrawBars();
            }
        }
        void DrawFormationHeader()
        {
            if (PvpModeActive) { DrawPvpTopHeader(); return; }
            if (Campaign != null) { DrawFormationOperationsHeader(); return; }
            bool prep=Model.Phase==FormationPhase.Preparation;
            string phase=prep?"整备阶段":Model.Paused?"已暂停":Model.Phase==FormationPhase.Fighting?"战斗进行中":Model.Phase==FormationPhase.Exiting?"前往蓝门":"本关结束";
            Fill(new Rect(16,8,185,46),ApprovedUi.Paper);Fill(new Rect(16,8,3,46),new Color(.29f,.44f,.55f));
            GUI.Label(new Rect(28,11,165,24),Campaign==null?$"{Model.Round}/5 · 矩形攻坚":$"{Campaign.CurrentNode.Id} · {Campaign.CurrentNode.Kind}",approvedShop.LoopText(17,TextAnchor.MiddleLeft,null,700));
            GUI.Label(new Rect(28,36,165,15),(Campaign?.IsPractice==true?"难度试玩 / ":"军阵行动 / ")+phase,approvedShop.LoopText(10,TextAnchor.MiddleLeft,ApprovedUi.Muted));
            Fill(new Rect(578,8,151,46),ApprovedUi.Paper);ApprovedShopPresentation.DrawLoopShield(new Vector2(589,20),new Color(.40f,.56f,.67f));
            GUI.Label(new Rect(613,14,76,21),"守军防线",approvedShop.LoopText(12));
            GUI.Label(new Rect(613,34,87,14),"存活干员",approvedShop.LoopText(9,TextAnchor.MiddleLeft,ApprovedUi.Muted));
            GUI.Label(new Rect(690,12,32,33),Model.RemainingDefenders.ToString(),approvedShop.LoopText(26,TextAnchor.MiddleCenter,null,700));
            Fill(new Rect(1008,8,110,46),ApprovedUi.Paper);
            GUI.Label(new Rect(1016,10,94,17),"剩余时间",approvedShop.LoopText(10,TextAnchor.MiddleLeft,ApprovedUi.Muted));
            GUI.Label(new Rect(1016,27,94,23),double.IsInfinity(Model.TimeRemaining)?"不限时":Model.TimeRemaining.ToString("0.0")+" 秒",approvedShop.LoopText(20,TextAnchor.MiddleLeft,null,700));
            if(Button(new Rect(1174,8,42,42),Model.Paused?"继续":"暂停",Model.Phase==FormationPhase.Fighting||Model.Phase==FormationPhase.Exiting))Model.Paused=!Model.Paused;
        }
        void DrawFormationSidebars()
        {
            if(Campaign!=null){DrawCampaignSynergies();DrawFormationRanking();return;}
            var ids=Session.Seats.Lineup(Shop.Bench).Select(piece=>piece.Id).ToArray();var summaries=SynergySummary.From(ids);
            ApprovedShopWidgets.DrawSynergies(summaries,Model.Phase==FormationPhase.Preparation,ApprovedUi.Font(null),ref formationSynergyScroll,
                s=>{formationInspectedTag=formationInspectedTag==s.Name?null:s.Name;CancelFormationDrag();},
                (r,s)=>GUI.Label(new Rect(r.x+58,r.y+35,r.width-64,12),"仅标签 · 未启用增益",approvedShop.LoopText(9,TextAnchor.MiddleLeft,new Color(.77f,.88f,.82f))),
                s=>s.Name,false);
            if(formationInspectedTag!=null)
            {
                var rect=new Rect(200,244,380,112);Fill(rect,ApprovedUi.Paper);ApprovedUi.Border(rect,ApprovedUi.Rule);
                GUI.Label(new Rect(rect.x+14,rect.y+10,350,26),formationInspectedTag+" · 编队标签",approvedShop.LoopText(17,TextAnchor.MiddleLeft,null,600));
                var style=approvedShop.LoopText(12,TextAnchor.UpperLeft,ApprovedUi.Muted);style.wordWrap=true;
                GUI.Label(new Rect(rect.x+14,rect.y+46,350,58),"现有角色已适配布阵与占地；战斗采用简化自动技能，原羁绊效果尚未接入。这里只显示真实编队的种类标签。",style);
            }
            DrawFormationRanking();
        }
        void DrawFormationRanking()
        {
            if (battleReviewOpen && CampaignSettlementResultVisible) return;
            if (Model.Phase == FormationPhase.Preparation)
            {
                formationRankingScroll = Vector2.zero;
                return;
            }
            var rows = FormationDamageRankingRows();
            bool combat = CombatViewActive;
            string state = combat ? (Model.Paused ? "已暂停" : "实时统计") : "本场结算";
            Vector2? panelPosition = combat ? new Vector2(ApprovedUi.RecruitList.x, 72) : null;
            ApprovedShopWidgets.DrawPrintedRanking(rows, rows.Sum(row => row.Damage), state, ApprovedUi.Font(null),
                ref formationRankingScroll, ref formationRankingScrollbar, panelPosition);
        }

        const string CommanderRankingPrefix = "COMMANDER_";

        // Commander contributions use a stable ranking id, never an entry in shop inventory.
        static bool IsCommanderRanking(string id) =>
            id?.StartsWith(CommanderRankingPrefix, StringComparison.Ordinal) == true;

        int DamageRowCost(string cardId) => IsCommanderRanking(cardId) ? 0 :
            Shop?.Roles.FirstOrDefault(role => role.Id == cardId)?.Cost ?? 1;

        internal ApprovedShopWidgets.RankingRow[] FormationDamageRankingRows()
        {
            bool separateBlessing = Campaign?.SynergyTrial?.IsRiftbeastTrial == true;
            var rows = new List<ApprovedShopWidgets.RankingRow>();
            float blessingDamage = 0;
            foreach (var unit in Model.Units.Where(unit => unit.Enabled))
            {
                float personal = separateBlessing ? Model.RiftbeastTrialPersonalDamage(unit) : unit.DamageDone;
                blessingDamage += unit.DamageDone - personal;
                rows.Add(new ApprovedShopWidgets.RankingRow
                {
                    CardId = FormationUnitCatalog.Find(unit.ArtId)?.CardId ?? "CARD_" + unit.ArtId,
                    Name = unit.Name,
                    Damage = personal,
                    Portrait = FormationUnitArt.For(unit.ArtId)?.Portrait
                });
            }
            if (blessingDamage > 0)
            {
                rows.Add(new ApprovedShopWidgets.RankingRow
                {
                    CardId = FormationSynergyTrial.SaintCardId,
                    Name = "圣徒 · 赐福",
                    Damage = blessingDamage,
                    Portrait = FormationUnitArt.For("B13")?.Portrait,
                    Shared = true
                });
            }
            if (!PvpModeActive && Model?.HasCommander == true && Model.CommanderDamageDone > 0f)
            {
                var cmdDef = Model.CommanderDef;
                rows.Add(new ApprovedShopWidgets.RankingRow
                {
                    CardId = CommanderRankingPrefix + cmdDef.Key,
                    Name = "执棋者 · " + cmdDef.Name,
                    Damage = Model.CommanderDamageDone,
                    Portrait = FormationCommanderArt.HudSprite(cmdDef.Id),
                    Shared = true
                });
            }
            return rows.OrderByDescending(row => row.Damage).ThenBy(row => row.CardId, StringComparer.Ordinal).ToArray();
        }
        void DrawFormationCombatRoster()
        {
            for(int i=0;i<Model.Units.Count;i++)
            {
                float step=928f/Mathf.Max(10,Model.Units.Count);
                var u=Model.Units[i];var r=new Rect(188+i*step,581,step-4,124);
                approvedShop.DrawLoopCostBackground(r,Shop.Definition("CARD_"+u.ArtId).Cost);
                DrawFormationPortrait(new Rect(r.x+2,r.y+2,r.width-4,96),"CARD_"+u.ArtId);
                approvedShop.DrawShopStars(new Rect(r.xMax-8-u.Star*12,r.y+2,u.Star*12,12),u.Star,new Color(1,.94f,.72f));
                Fill(new Rect(r.x+1,r.y+48,r.width-2,48),new Color(.06f,.11f,.16f,.82f));
                GUI.Label(new Rect(r.x+5,r.y+50,r.width-10,17),u.Name,approvedShop.LoopText(u.Name.Length>6?9:11,TextAnchor.MiddleLeft,Color.white,600));
                GUI.Label(new Rect(r.x+5,r.y+72,r.width-10,18),u.Alive?$"生命 {u.Health:0}":$"复活 {u.RespawnRemaining:0.0}s",approvedShop.LoopText(10,TextAnchor.MiddleLeft,Color.white));
                GUI.Label(new Rect(r.x+5,r.y+100,r.width-10,17),$"伤害 {u.DamageDone:0}",approvedShop.LoopText(10,TextAnchor.MiddleLeft,Color.white));
            }
            Fill(new Rect(1128,581,135,124),ApprovedUi.Paper);
            GUI.Label(new Rect(1138,590,113,23),"剩余时间",approvedShop.LoopText(12,TextAnchor.MiddleLeft,ApprovedUi.Muted));
            GUI.Label(new Rect(1136,612,113,54),Model.TimeRemaining.ToString("0.0"),approvedShop.LoopText(34,TextAnchor.MiddleLeft,null,700));
            if(Campaign==null&&Button(new Rect(1138,673,113,25),"返回整备"))Retry();
        }
        void CloseFormationMenu(){formationMenuOpen=false;formationMenuPage=FormationMenuPage.Actions;}

        void OpenFormationTrialPicker(FormationMenuPage page)
        {
            formationMenuOpen=true;
            formationMenuPage=page;
            CancelFormationDrag();
        }

        internal void SetFormationSoundEnabled(bool enabled)
        {
            soundEnabled = enabled;
            SyncFormationBackgroundMusicMute();
        }

        void DrawFormationMenuControls()
        {
            bool operations = Ready && Campaign != null && !CombatViewActive;
            Rect toggle = operations ? OperationsMenuRect :
                CombatViewActive && !PvpModeActive ? new Rect(1220, 16, 38, 38) :
                new Rect(1222, CombatViewActive ? 12 : 8, 42, CombatViewActive ? 38 : 42);
            bool compact = !PvpModeActive && (operations || CombatViewActive);
            if (compact ? ConvoyHud.RoundButton(toggle, "menu", "菜单") :
                operations ? PrintedOperationsButton(toggle, "菜单", formationMenuOpen) :
                Button(toggle, "菜单", true, formationMenuOpen))
            {
                if(formationMenuOpen)CloseFormationMenu();
                else
                {
                    if (!CampaignInteractionBlocked) CloseCampaignPanels();
                    CloseFormationTraitDetails();
                    CloseFormationInspection();
                    CloseFormationRouteDetails();
                    CancelFormationEquipmentInteraction();
                    CloseFormationEquipmentDetails();
                    formationMenuOpen=true;CancelFormationDrag();
                }
            }
            if(!formationMenuOpen)return;
            if(formationMenuPage==FormationMenuPage.DifficultyTrials){DrawPracticePicker();return;}
            if(formationMenuPage==FormationMenuPage.SynergyTrials){DrawSynergyTrialPicker();return;}
            if(formationMenuPage==FormationMenuPage.GuardTrials){DrawGuardTrialPicker();return;}
            if(formationMenuPage==FormationMenuPage.MapTrials){DrawMapTrialPicker();return;}
            if (formationMenuPage == FormationMenuPage.Trials) { DrawDevelopmentTrials(); return; }
            bool practice=Campaign?.IsPractice==true;
            var r=ApprovedUi.Menu;r.y=operations?83:r.y;
            bool preparation = operations && Model.Phase == FormationPhase.Preparation && !CampaignInteractionBlocked;
            bool history = operations && Campaign.BallRewards.Count > 0;
            bool trials = (Application.isEditor || Debug.isDebugBuild) && preparation && !PvpModeActive && !Campaign.IsTutorial;
            r.height = 130 + (PvpModeActive ? 0 : 37) + (preparation ? (PvpModeActive || Campaign?.IsTutorial == true ? 37 : 74) : 0) + (history ? 37 : 0);
            if (trials) r.height += 37;
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(r,
                    FormationHudChrome.NavyConsoleBezel("system-menu-panel", 252, 494, 4f, 12f, 4f, 12f), Color.white);
            OperationsLabel(new Rect(r.x+14,r.y+9,r.width-60,27),"菜单",18,FormationHudChrome.IvoryText,true);
            FormationHudChrome.DrawDivider(r.x+12,r.y+38,r.width-24);
            if(Button(new Rect(r.xMax-36,r.y+9,24,24),"×"))CloseFormationMenu();
            float itemWidth = (r.width - 36) / 3;
            Rect Setting(int slot) => new(r.x + 12 + slot * (itemWidth + 6), r.y + 44, itemWidth, 30);
            if (Button(Setting(0), soundEnabled ? "关闭音效" : "开启音效"))
                SetFormationSoundEnabled(!soundEnabled);
            if (Button(Setting(1), bloomEnabled ? "关闭泛光" : "开启泛光"))
                SetFormationBloomEnabled(!bloomEnabled);
            if (Button(Setting(2), skillCameraEnabled ? "关闭运镜" : "开启运镜"))
                skillCameraEnabled = !skillCameraEnabled;
            float next = r.y + 81;
            Rect Row()
            {
                var row = new Rect(r.x + 12, next, r.width - 24, 30);
                next += 37;
                return row;
            }
            if (preparation && !PvpModeActive && Campaign?.IsTutorial != true && Button(Row(), "新手教程"))
            { BeginFirstBattleTutorial(); return; }
            if (!PvpModeActive && Button(Row(), practice ? "重试本关" : "重新开始"))
            { ResetDemo(); return; }
            if (Button(Row(), PvpModeActive ? "退出对战（不保存）" : Campaign?.IsTutorial == true ? "结束教程" : "返回开始页"))
            {
                if (PvpModeActive) { LeavePvpMatchToLobby(); GUIUtility.ExitGUI(); }
                else if (Campaign?.IsTutorial == true)
                {
                    EndFirstBattleTutorial();
                    GUIUtility.ExitGUI();
                }
                else OpenFormationStart();
                return;
            }
            if (preparation)
            {
                if (Button(new Rect(r.x + 12, next, r.width - 24, 30), "装备与合成"))
                { CloseFormationMenu(); OpenFormationInventory(); return; }
                next += 37;
            }
            if (trials && Button(Row(), "专项试玩")) { OpenFormationTrialPicker(FormationMenuPage.Trials); return; }
            if (history && Button(Row(), "战利品记录"))
            { CloseFormationMenu(); OpenFormationRewardHistory(); }
        }

        void DrawDevelopmentTrials()
        {
            var r = CampaignWindow("专项试玩", null, false);
            if (Button(new Rect(r.xMax - 96, r.y + 15, 76, 30), "返回"))
            { formationMenuPage = FormationMenuPage.Actions; return; }
            Rect Slot(int i) => new(r.x + 24 + i % 2 * 444, r.y + 82 + i / 2 * 56, 416, 42);
            if (Button(Slot(0), "关卡试玩")) OpenFormationTrialPicker(FormationMenuPage.DifficultyTrials);
            if (Button(Slot(1), "羁绊试玩")) OpenFormationTrialPicker(FormationMenuPage.SynergyTrials);
            if (Button(Slot(2), "六星守军试玩")) OpenFormationTrialPicker(FormationMenuPage.GuardTrials);
            if (Button(Slot(3), "地图试玩")) OpenFormationTrialPicker(FormationMenuPage.MapTrials);
            if (Button(Slot(4), "首领试玩 · 圣聆初雪")) SelectPramanixBossTrial();
            if (Button(Slot(5), "首领试玩 · 维什戴尔·超新星")) SelectSupernovaBossTrial();
            if (Button(Slot(6), "首领试玩 · 结城理")) SelectMakotoBossTrial();
        }

        void DrawMapTrialPicker()
        {
            var r = CampaignWindow("地图试玩", null, false);
            if (Button(new Rect(r.xMax - 57, r.y + 15, 38, 30), "×")) { CloseFormationMenu(); return; }
            var boards = (FormationBattleMaps.Board[])Enum.GetValues(typeof(FormationBattleMaps.Board));
            var thumbnails = FormationPrint.Asset("board-index");
            for (int i = 0; i < boards.Length; i++)
            {
                var board = boards[i];
                var button = new Rect(r.x + 24 + i % 2 * 444, r.y + 82 + i / 2 * 56, 416, 42);
                bool current = Campaign?.IsMapTrial == true && Campaign.CurrentBoard == board;
                bool clicked = Button(button, string.Empty, true, current);
                if (Event.current.type == EventType.Repaint && thumbnails != null && (int)board < 10)
                {
                    int index = (int)board;
                    var uv = new Rect(index % 2 * .5f, (4 - index / 2) * .2f, .5f, .2f);
                    GUI.DrawTextureWithTexCoords(new Rect(button.x+4,button.y+4,102,34), thumbnails, uv);
                }
                Color ink = current ? (Color)FormationHudChrome.WarmGoldLight : (Color)FormationHudChrome.IvoryText;
                OperationsLabel(new Rect(button.x+120,button.y,button.width-154,button.height),
                    FormationBattleMaps.DisplayName(board),15,ink,true);
                OperationsLabel(new Rect(button.xMax-29,button.y,20,button.height),"›",18,ink,true,TextAnchor.MiddleCenter);
                if (clicked) { SelectMapPractice(board); return; }
            }
        }

        void DrawPracticePicker()
        {
            bool practice = Campaign?.IsDifficultyTrial == true;
            var r=CampaignWindow("关卡试玩", null, false);
            if(Button(new Rect(r.xMax-57,r.y+15,38,30),"×")){CloseFormationMenu();return;}
            for(int plane=1;plane<=3;plane++)
            {
                float x=r.x+22+(plane-1)*300,y=r.y+78;
                OperationsLabel(new Rect(x,y,280,24),$"位面 {plane}",16,FormationHudChrome.WarmGold,true);
                y+=27;
                for(int i=0;i<FormationCampaignRules.Nodes.Length;i++)
                {
                    var node=FormationCampaignRules.Nodes[i];
                    if(node.Plane!=plane||node.DefenderCount==0)continue;
                    bool current=practice&&i==Campaign.NodeIndex;
                    string time=float.IsPositiveInfinity(node.TimeLimit)?"不限时":$"{node.TimeLimit:0}秒";
                    var board = FormationBattleMaps.DisplayName(FormationBattleMaps.ForNode(node.Id, node.Plane));
                    if(Button(new Rect(x,y,284,39),$"{node.Id} {node.Kind} · {board} · {node.DefenderCount}敌 · {time}",true,current))
                    {SelectPracticeBattle(i);return;}
                    y+=47;
                }
            }
        }

        void DrawGuardTrialPicker()
        {
            var r = CampaignWindow("六星守军试玩", null, false);
            if (Button(new Rect(r.xMax - 57, r.y + 15, 38, 30), "×")) { CloseFormationMenu(); return; }
            for (int i = 0; i < 15; i++)
            {
                string id = "D" + (21 + i);
                var guard = FormationCampaignRules.DefenderByArtId(id);
                if (guard == null) continue;
                var button = new Rect(r.x + 24 + i / 8 * 444, r.y + 78 + i % 8 * 45, 416, 37);
                if (Button(button, guard.Name, true, Campaign?.GuardTrialArt == id)) { SelectGuardTrial(id); return; }
            }
        }

        void DrawSynergyTrialPicker()
        {
            var r=CampaignWindow("羁绊试玩", null, false);
            if(Button(new Rect(r.xMax-57,r.y+15,38,30),"×")){CloseFormationMenu();return;}
            int i=0;
            foreach(var trial in FormationSynergyTrial.All.Concat(FormationSynergyTrial.RiftbeastTrials))
            {
                var card=new Rect(r.x+22+i%3*300,r.y+78+i/3*62,287,55);
                bool current=Campaign?.SynergyTrial?.Id==trial.Id;
                bool clicked=Button(card,string.Empty,true,current);
                string subtitle=trial.Id==FormationSynergyTrial.RiftbeastLinkId ? "四星 · 12层 · 6连击 2同频" :
                    trial.IsRiftbeastTrial ? "四星 · 单人" : "档位 " + string.Join("/",trial.Trait.Levels);
                Color ink = current ? (Color)FormationHudChrome.WarmGoldLight : (Color)FormationHudChrome.IvoryText;
                OperationsLabel(new Rect(card.x+12,card.y+6,card.width-24,20),trial.Title,15,ink,true);
                OperationsLabel(new Rect(card.x+12,card.y+30,card.width-24,18),subtitle,11,current ? FormationHudChrome.WarmGold : FormationHudChrome.MutedText);
                if(clicked){SelectSynergyTrial(trial.Id);return;}
                i++;
            }
        }
        struct HealthGhostState
        {
            bool ready;
            float fraction, previousHealth;
            double holdUntil, updatedAt, previousRefill;

            public float Sample(double now, double refillAt, float health)
            {
                if (!ready || updatedAt > now + .0001 || previousRefill != refillAt ||
                    health > previousHealth + .001f || health >= fraction - .001f)
                {
                    fraction = health;
                    holdUntil = now;
                }
                else
                {
                    // Start a hold on the edge of a new hit. Re-testing the remaining gap each
                    // frame would keep resetting the timer and leave a full white bar forever.
                    if (previousHealth - health >= .015f && fraction <= previousHealth + .001f)
                        holdUntil = now + .16;
                    double elapsed = now - Math.Max(updatedAt, holdUntil);
                    if (elapsed > 0)
                        fraction = Mathf.MoveTowards(fraction, health, (float)elapsed * 1.35f);
                }
                ready = true;
                previousHealth = health;
                previousRefill = refillAt;
                updatedAt = now;
                return fraction;
            }
        }

        struct WorldLabelEntry
        {
            public FormationActor Actor;
            public FormationDefender Guard;
            public bool IsBoss;
            public Vector2 Anchor;
            public Vector2 Point;
            public bool Crowded;
        }

        readonly Dictionary<int, HealthGhostState> formationHealthGhost = new Dictionary<int, HealthGhostState>();
        readonly List<WorldLabelEntry> formationWorldLabels = new List<WorldLabelEntry>(32);
        object formationHealthGhostModel;

        float ResolveDelayedHealthGhost(FormationActor actor, FormationDefender guard, float currentFraction)
        {
            if (!ActiveFeedbackInBattle) return currentFraction;
            object battle = (object)ActivePvpFxBattle ?? Model;
            if (formationHealthGhostModel != battle)
            {
                formationHealthGhostModel = battle;
                formationHealthGhost.Clear();
            }
            double now = ActiveFeedbackClock;
            double refillAt = guard != null ? guard.BossHealthRefillAt : double.NegativeInfinity;
            formationHealthGhost.TryGetValue(actor.Id, out var state);
            float visible = state.Sample(now, refillAt, currentFraction);
            formationHealthGhost[actor.Id] = state;
            return visible;
        }

        Vector2 FormationWorldLabelPoint(FormationActor actor)
        {
            float top = formationLabelHeights.TryGetValue(actor.Id, out var labelTop) ? labelTop : ActorPresentationHeight(actor);
            var anchor = FormationDisplayPoint(actor) + battleCamera.transform.up * (top + .12f);
            return TacticalViewport.Current.FromScreen(battleCamera.WorldToScreenPoint(anchor));
        }

        readonly List<Rect> visibleNameAreas = new(20);
        readonly Dictionary<int, Rect> battleNameByActor = new(20);

        // Resolve the full name widths against all bars, then reserve those spaces for hit text.
        // A crowded unit keeps its bar even when its name cannot fit.
        void PlaceBattleNames(Rect frame)
        {
            visibleNameAreas.Clear();
            battleNameByActor.Clear();
            if (!CombatViewActive || PvpModeActive || Model.Campaign == null) return;
            var last = Model.LastPost;
            // Keep only the current threat and key casts labelled while fighting.
            // Pausing restores the wider roster. A hovered bar can be read without pausing.
            Vector2 pointer = Event.current.mousePosition;
            for (int priority = 3; priority >= 0; --priority)
            {
                foreach (var label in formationWorldLabels)
                {
                    var actor = label.Actor;
                    bool named = actor == focusCaster && focusCast != null && Model.Clock - focusCast.At < focusDuration ||
                        actor is FormationFighter f && f.Instance == Campaign.MainCarryInstance;
                    bool cast = actor.LastSkillAt >= 0 && Model.Clock - actor.LastSkillAt < .65;
                    bool phase = label.Guard is { HasBossHealthPhases: true };
                    bool hovered = Mathf.Abs(pointer.x - label.Point.x) < 24f &&
                        pointer.y >= label.Point.y - 4 && pointer.y <= label.Point.y + 15;
                    int rank = label.IsBoss || phase || actor == last ? 3 : hovered || named ? 2 : cast ? 1 : 0;
                    if (rank == 0 && !Model.Paused) continue;
                    if (priority != rank || rank == 0 && label.Crowded) continue;
                    float width = phase ? 162 : Mathf.Clamp((actor.Name?.Length ?? 0) * 12 + 9, 29, 136);
                    var rect = new Rect(label.Point.x - width * .5f, label.Point.y - 19, width, 18);
                    if (rect.yMin < frame.yMin || rect.xMin < 0 || rect.xMax > frame.xMax) continue;
                    bool fits = true;
                    foreach (var other in formationWorldLabels)
                    {
                        if (other.Actor == actor) continue;
                        var half = other.IsBoss ? 132 : 25;
                        if (!rect.Overlaps(new Rect(other.Point.x - half, other.Point.y - 3, half * 2, other.IsBoss ? 20 : 14))) continue;
                        fits = false;
                        break;
                    }
                    if (!fits && !label.IsBoss) continue;
                    foreach (var taken in visibleNameAreas)
                        if (rect.Overlaps(taken)) { fits = false; break; }
                    if (!fits && !label.IsBoss) continue;
                    visibleNameAreas.Add(rect);
                    battleNameByActor[actor.Id] = rect;
                }
            }
        }

        // A guard's bar stays on its body during scouting. Offset only the name in dense rows.
        // Draw leaders underneath all text so the front and medic can be picked out at a glance.
        readonly Dictionary<FormationDefender, (Vector2 anchor, Rect rect)> scoutPlacements = new(12);

        bool ScoutPositionsChanged()
        {
            int count = 0;
            foreach (var entry in formationWorldLabels)
            {
                if (entry.Guard == null) continue;
                if (!scoutPlacements.TryGetValue(entry.Guard, out var last) ||
                    (entry.Point - last.anchor).sqrMagnitude > 4) return true;
                ++count;
            }
            return count != scoutPlacements.Count;
        }

        void PlaceScoutNames(Rect frame)
        {
            scoutPlacements.Clear();
            const float height = 21;
            for (int priority = 1; priority >= 0; --priority)
            foreach (var entry in formationWorldLabels)
            {
                var guard = entry.Guard;
                if (guard == null || priority != (guard.ExposedPost || guard.Healer ? 1 : 0)) continue;
                float width = Mathf.Max(38, guard.Name.Length * 12 + 14 + priority * 39);
                Vector2 anchor = entry.Point;
                float best = float.MaxValue;
                Rect chosen = default;
                for (int row = 0; row < 5; ++row)
                for (int col = -5; col <= 5; ++col)
                {
                    float dx = col * 27;
                    float score = Mathf.Abs(dx) + row * 33;
                    if (score >= best) continue;
                    var line = new Rect(anchor.x + dx - width * .5f, Mathf.Max(104, anchor.y - 25 - row * 24), width, height);
                    if (line.xMin < frame.xMin || line.xMax > frame.xMax || line.yMax > anchor.y - 2) continue;
                    bool free = true;
                    var room = new Rect(line.x - 2, line.y - 1, width + 4, height + 2);
                    // Prefer a side label over a long stem crossing a second unit in the same column.
                    var stem = new Rect(anchor.x - 2, line.yMax, 4, anchor.y - line.yMax);
                    foreach (var other in formationWorldLabels)
                    {
                        if (other.Guard == null || other.Actor == guard) continue;
                        var body = new Rect(other.Point.x - 25, other.Point.y - 1, 50, 54);
                        if (row > 0 && stem.Overlaps(body)) score += 120;
                        if (!room.Overlaps(body)) continue;
                        free = false;
                        break;
                    }
                    if (free)
                        foreach (var taken in visibleNameAreas)
                        {
                            if (taken.Overlaps(stem)) score += 120;
                            if (taken.Overlaps(room)) { free = false; break; }
                        }
                    if (!free || score >= best) continue;
                    chosen = line;
                    best = score;
                }
                if (best == float.MaxValue) continue;
                visibleNameAreas.Add(chosen);
                scoutPlacements.Add(guard, (anchor, chosen));
            }
        }

        void DrawScoutNames(Rect frame)
        {
            // Subpixel animation and supersampled camera jitter must not switch label lanes.
            if (ScoutPositionsChanged()) PlaceScoutNames(frame);
            visibleNameAreas.Clear();
            foreach (var entry in formationWorldLabels)
            {
                var guard = entry.Guard;
                if (guard == null || !scoutPlacements.TryGetValue(guard, out var slot)) continue;
                var chosen = slot.rect;
                visibleNameAreas.Add(chosen);
                battleNameByActor.Add(guard.Id, chosen);
                var anchor = entry.Point;
                if (Mathf.Abs(chosen.center.x - anchor.x) < 3 && anchor.y - chosen.yMax < 8) continue;
                var color = guard.ExposedPost ? (Color)FormationHudChrome.WarmGoldLight :
                    guard.Healer ? BattleMint : new Color(.82f, .90f, 1, .85f);
                float start = Mathf.Clamp(anchor.x, chosen.xMin + 6, chosen.xMax - 6);
                float y = chosen.yMax + 1;
                Fill(new Rect(Mathf.Min(start, anchor.x), y, Mathf.Abs(start - anchor.x), 1.4f), color);
                Fill(new Rect(anchor.x - .7f, y, 1.4f, anchor.y - y), color);
                Fill(new Rect(anchor.x - 1.6f, anchor.y - 3.2f, 3.2f, 3.2f), color);
            }
            foreach (var entry in formationWorldLabels)
            {
                var guard = entry.Guard;
                if (guard == null || !battleNameByActor.TryGetValue(guard.Id, out var rect)) continue;
                string role = guard.ExposedPost ? "前哨 · " : guard.Healer ? "医疗 · " : "";
                Color ink = guard.ExposedPost ? (Color)FormationHudChrome.WarmGoldLight :
                    guard.Healer ? BattleMint : FormationHudChrome.IvoryText;
                Fill(rect, new Color(.025f, .055f, .09f, .89f));
                if (role.Length > 0) Fill(new Rect(rect.x, rect.y + 1, 2, rect.height - 2), ink);
                Label(rect, role + guard.Name, 12, ink, TextAnchor.MiddleCenter);
            }
        }

        void DrawWorldLabels()
        {
            var labelFrame = CombatViewActive
                ? (PvpModeActive ? new Rect(0, 64, 1280, 656) : new Rect(0, 85, 1280, 635))
                : BoardInputRect;
            if (Model.Phase == FormationPhase.Preparation) formationHealthGhost.Clear();
            formationWorldLabels.Clear();
            foreach(var actor in Model.Units.Where(u=>u.Enabled).Cast<FormationActor>().Concat(Model.Defenders).Concat(Model.Summons))
            {
                if(!actor.Alive||!FormationActorVisibleInView(actor))continue;
                var guard = actor as FormationDefender;
                bool isBoss = guard != null && Model.IsBossDefender(guard);
                var p = FormationWorldLabelPoint(actor);
                // The feet can still be well inside the board when a giant's head meets the
                // HUD during a zoom. Reserve space for its name, HP and skill charge together.
                if (CombatViewActive && isBoss) p.y = Mathf.Max(labelFrame.yMin + 20, p.y);
                else if (CombatViewActive && !PvpModeActive && p.y >= 64f)
                    p.y = Mathf.Max(labelFrame.yMin + 6, p.y);
                if(p.y<labelFrame.yMin+5||p.y>labelFrame.yMax-3)continue;
                formationWorldLabels.Add(new WorldLabelEntry
                {
                    Actor = actor,
                    Guard = guard,
                    IsBoss = isBoss,
                    Anchor = p,
                    Point = p
                });
            }
            if (CombatViewActive && formationWorldLabels.Count > 1)
            {
                // Anti-overlap pass for combat health bars: keep Boss bars pinned, gently spread crowded regular bars vertically.
                formationWorldLabels.Sort((a, b) => a.Point.y.CompareTo(b.Point.y));
                const float barHorizontalSpan = 50f;
                const float barVerticalMinSep = 13f;
                const float maxVerticalDrift = 28f;
                for (int pass = 0; pass < 2; pass++)
                {
                    for (int i = 0; i < formationWorldLabels.Count; i++)
                    {
                        var a = formationWorldLabels[i];
                        if (a.IsBoss) continue;
                        for (int j = i + 1; j < formationWorldLabels.Count; j++)
                        {
                            var b = formationWorldLabels[j];
                            if (b.IsBoss) continue;
                            float dx = Mathf.Abs(a.Point.x - b.Point.x);
                            if (dx >= barHorizontalSpan) continue;
                            float dy = b.Point.y - a.Point.y;
                            if (dy >= barVerticalMinSep) continue;
                            a.Crowded = true;
                            b.Crowded = true;
                            float push = (barVerticalMinSep - dy) * .52f;
                            a.Point.y = Mathf.Clamp(a.Point.y - push,
                                Mathf.Max(labelFrame.yMin + 8f, a.Anchor.y - maxVerticalDrift),
                                Mathf.Min(labelFrame.yMax - 12f, a.Anchor.y + maxVerticalDrift));
                            b.Point.y = Mathf.Clamp(b.Point.y + push,
                                Mathf.Max(labelFrame.yMin + 8f, b.Anchor.y - maxVerticalDrift),
                                Mathf.Min(labelFrame.yMax - 12f, b.Anchor.y + maxVerticalDrift));
                            formationWorldLabels[j] = b;
                        }
                        formationWorldLabels[i] = a;
                    }
                }
            }
            PlaceBattleNames(labelFrame);
            bool scouting = Model.Phase == FormationPhase.Preparation && ViewingDefenders &&
                !PvpModeActive && Model.Campaign != null && Model.Defenders.Count > 1 && !CameraTransitioning;
            bool placeNames = CombatViewActive && !PvpModeActive && Model.Campaign != null;
            var lastPost = placeNames ? Model.LastPost : null;
            for (int index = 0; index < formationWorldLabels.Count; index++)
            {
                var entry = formationWorldLabels[index];
                var actor = entry.Actor;
                var guard = entry.Guard;
                bool isBoss = entry.IsBoss;
                var p = entry.Point;
                int barHitTier = 0;
                float hitPulse = CombatViewActive ? FormationHealthBarHitPulse(actor.Id, out barHitTier) : 0f;
                float popScaleW = 1f + hitPulse * (barHitTier >= 2 ? .14f : .06f);
                float popScaleH = 1f + hitPulse * (barHitTier >= 2 ? .32f : .14f);
                float popLift = hitPulse * (barHitTier >= 2 ? 3.5f : 1.5f);
                float width = (isBoss ? 260 : 46) * popScaleW;
                float height = (isBoss ? 12 : placeNames ? 6 : 5) * popScaleH;
                var bar = new Rect(p.x - width * .5f, p.y - popLift, width, height);
                if (actor == lastPost)
                {
                    Color rim = Model.EncircledAt(lastPost) >= 0 ? FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText;
                    Fill(new Rect(bar.xMin - 4, bar.yMin - 1, 2, bar.height + 3), rim);
                    Fill(new Rect(bar.xMax + 2, bar.yMin - 1, 2, bar.height + 3), rim);
                }
                float fraction = Mathf.Clamp01(actor.Health / actor.MaxHealth);
                if (hitPulse > 0.15f && barHitTier >= 1)
                    Fill(new Rect(bar.x - 1, bar.y - 1, bar.width + 2, bar.height + 2),
                        new Color(1f, .96f, .82f, hitPulse * (barHitTier >= 2 ? .95f : .55f)));
                Fill(bar, new Color(.015f, .025f, .03f, .9f));
                if (isBoss)
                {
                    float refill = (float)((Model.Clock - guard.BossHealthRefillAt) / BossHealthRefillSeconds);
                    fraction = Mathf.Min(fraction, Mathf.SmoothStep(0, 1, refill));
                    Fill(new Rect(bar.x + 1, bar.y + 1, bar.width - 2, bar.height - 2), new Color32(54, 17, 21, 255));
                }
                float ghostFraction = ResolveDelayedHealthGhost(actor, guard, fraction);
                if (ghostFraction > fraction + .004f)
                    Fill(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * ghostFraction, bar.height - 2),
                        new Color(1f, .96f, .84f, .96f));
                Color hpCol = isBoss ? BossHealthRed : guard != null ? DefenderHealthRed :
                    placeNames ? new Color32(109, 222, 238, 255) : Cyan;
                if (hitPulse > 0.05f)
                    hpCol = Color.Lerp(hpCol, Color.white, hitPulse * (barHitTier >= 2 ? .72f : .38f));
                Fill(new Rect(bar.x + 1, bar.y + 1, (bar.width - 2) * fraction, bar.height - 2), hpCol);
                if (actor.Shield > .5f)
                {
                    float shieldFraction = Mathf.Clamp01(actor.Shield / actor.MaxHealth);
                    float shieldWidth = Mathf.Min(bar.width - 2, (bar.width - 2) * shieldFraction);
                    Fill(new Rect(bar.x + 1, bar.y + 1, shieldWidth, Mathf.Max(2f, (bar.height - 2) * .45f)),
                        new Color(.68f, .92f, 1f, .88f));
                }
                if (actor.SkillRequired > 0 && !float.IsInfinity(actor.SkillRequired))
                {
                    float spHeight = isBoss ? 5 : 3;
                    var spBar = new Rect(bar.x, bar.yMax + 1, bar.width, spHeight);
                    float spFraction = Mathf.Clamp01(actor.SkillCharge / actor.SkillRequired);
                    Fill(spBar, new Color(.02f, .025f, .04f, .86f));
                    if (spFraction > 0)
                        Fill(new Rect(spBar.x + 1, spBar.y + 1, (spBar.width - 2) * spFraction, Mathf.Max(1, spBar.height - 2)),
                            spFraction >= .999f ? new Color(1f, .92f, .35f, .98f) : new Color(.94f, .72f, .16f, .96f));
                }
                bool showPhase = guard is { HasBossHealthPhases: true } && !isBoss && CombatViewActive;
                bool recentlyCasting = CombatViewActive && actor.LastSkillAt >= 0 && Model.Clock - actor.LastSkillAt < .65;
                bool showName = placeNames ? battleNameByActor.ContainsKey(actor.Id) :
                    !CombatViewActive || isBoss || showPhase || recentlyCasting || !entry.Crowded;
                if (showName && !(scouting && guard != null))
                {
                    bool point = !CombatViewActive && guard is { ExposedPost: true };
                    string name = point ? $"前哨 · {actor.Name}" :
                        showPhase ? $"{actor.Name} {guard.BossHealthPhase}/{guard.BossHealthPhaseCount}" : actor.Name;
                    float nameWidth = showPhase ? 164 : 130;
                    var nameRect = placeNames ? battleNameByActor[actor.Id] :
                        new Rect(p.x - nameWidth * .5f, p.y - 18, nameWidth, 18);
                    int nameSize = isBoss ? 13 : placeNames ? 12 : 11;
                    float nameAlpha = CombatViewActive && !isBoss && !showPhase && !recentlyCasting ? .84f : 1f;
                    if (placeNames)
                        ConvoyHud.Disc(new Rect(nameRect.x - 4, nameRect.y + 1, nameRect.width + 8, 16),
                            new Color(.06f, .06f, .13f, .72f), Color.clear);
                    Label(new Rect(nameRect.x + 1, nameRect.y + 1, nameRect.width, nameRect.height), name, nameSize, new Color(0.02f, 0.03f, 0.06f, 0.92f * nameAlpha), TextAnchor.MiddleCenter);
                    Label(new Rect(nameRect.x - 1, nameRect.y + 1, nameRect.width, nameRect.height), name, nameSize, new Color(0.02f, 0.03f, 0.06f, 0.72f * nameAlpha), TextAnchor.MiddleCenter);
                    Color ink = isBoss || point || actor == lastPost ? (Color)FormationHudChrome.WarmGoldLight : recentlyCasting ? new Color(1f, .93f, .62f, 1f) : FormationHudChrome.IvoryText;
                    ink.a *= nameAlpha;
                    Label(nameRect, name, nameSize, ink, TextAnchor.MiddleCenter);
                }
                if (Model.Phase == FormationPhase.Preparation && actor is FormationFighter fighter)
                    DrawEquippedItemStrip(fighter.Instance, BoardEquipmentStrip(p));
            }
            if (scouting) DrawScoutNames(labelFrame);
            else if (scoutPlacements.Count > 0) scoutPlacements.Clear();
            if(Model.Phase==FormationPhase.Preparation)
                foreach(var u in Model.Units.Where(u=>u.Enabled))
                {
                    if(!FormationActorVisibleInView(u))continue;
                    var p=CellScreen(u.SpawnCenter);
                    for (int star = 0; star < u.Star; ++star)
                        ConvoyHud.Icon(new Rect(p.x - 6 * u.Star + star * 12, p.y - 1, 12, 12), "five", ConvoyHud.Gold);
                }
            if(Event.current.type!=EventType.Repaint)return;
            if (Model.Campaign != null && !PvpModeActive)
            {
                DrawBattlePopups(labelFrame);
                return;
            }
            for(int i=0;i<Model.Hits.Count;i++)
            {
                var h=Model.Hits[i];
                double age=Model.Clock-h.At;if(age<0||age>.82)continue;
                if(!FormationPointVisibleInView(h.To))continue;
                if(h.ShowDamageNumber||h.Heal)DrawFormationHealthPopup(h,(float)age,labelFrame,i);
            }
        }

        internal struct BattlePopup
        {
            internal FormationHit Sample, First;
            internal int Bucket, Tier, Count;
            internal float Total;
            internal double Start;
        }

        readonly List<BattlePopup> battlePopups = new(40);
        readonly List<Rect> busyPopupAreas = new(48);
        int firstPopupArea;
        Rect bossLabelArea;

        // Group in fixed simulation-time windows. An expiring earlier hit never changes the lane
        // or groups of unrelated damage. Keep the lethal amount separate from the preceding hits.
        internal static void GroupBattleHits(IReadOnlyList<FormationHit> hits, double now, List<BattlePopup> groups)
        {
            groups.Clear();
            for (int i = hits.Count - 1; i >= 0; --i)
            {
                var h = hits[i];
                if (h.At > now || h.Amount <= 0) continue;
                if (now - h.At > 1.05) break;
                if (!h.ShowDamageNumber && !h.Heal) continue;
                int tier = h.Heal ? 1 : FormationImpactTier(h);
                int bucket = (int)Math.Floor((h.At + .00001) * 5);
                bool grouped = false;
                for (int j = groups.Count - 1; !h.Killed && j >= 0; --j)
                {
                    var g = groups[j];
                    if (g.Bucket != bucket) break;
                    var other = g.Sample;
                    if (other.Killed || h.ToId != other.ToId || other.Heal != h.Heal ||
                        h.DamageType != other.DamageType || other.IsOutgoingDamage != h.IsOutgoingDamage) continue;
                    if (tier > g.Tier || tier == g.Tier && h.Amount > other.Amount) g.Sample = h;
                    g.Total += h.Amount;
                    g.Count++;
                    g.Start = h.At;
                    g.First = h;
                    g.Tier = Mathf.Max(g.Tier, tier);
                    groups[j] = g;
                    grouped = true;
                    break;
                }
                if (!grouped)
                    groups.Add(new BattlePopup { Sample = h, First = h, Total = h.Amount, Count = 1, Bucket = bucket, Tier = tier, Start = h.At });
            }
            groups.Sort((a, b) =>
            {
                int rank = b.Tier.CompareTo(a.Tier);
                if (rank != 0) return rank;
                int time = a.Start.CompareTo(b.Start);
                return time != 0 ? time : a.Sample.ToId.CompareTo(b.Sample.ToId);
            });
        }

        Dictionary<FormationHit, Vector2> popupOffsets = new(32), nextPopupOffsets = new(32);

        void DrawBattlePopups(Rect frame)
        {
            GroupBattleHits(ActiveFeedbackHits, ActiveFeedbackClock, battlePopups);
            nextPopupOffsets.Clear();
            busyPopupAreas.Clear();
            busyPopupAreas.AddRange(visibleNameAreas);
            bossLabelArea = default;
            foreach (var label in formationWorldLabels)
            {
                if (label.IsBoss)
                {
                    // Include the widest possible hit pulse, name and secondary bar.
                    bossLabelArea = new Rect(label.Point.x - 151, label.Point.y - 19, 302, 42);
                    busyPopupAreas.Add(bossLabelArea);
                }
                else busyPopupAreas.Add(new Rect(label.Point.x - 24, label.Point.y - 2, 48, 11));
            }
            firstPopupArea = busyPopupAreas.Count;
            foreach (var g in battlePopups)
            {
                if (!FormationPointVisibleInView(g.Sample.To)) continue;
                int lane = (g.Sample.ToId * 7 + g.Bucket * 3 + g.Sample.DamageType + (g.Sample.Heal ? 2 : 0)) & 31;
                DrawFormationHealthPopup(g.Sample, (float)(ActiveFeedbackClock - g.Start), frame, lane, g.Total, g.Count, g.First);
            }
            (popupOffsets, nextPopupOffsets) = (nextPopupOffsets, popupOffsets);
        }

        bool PopupLaneClear(Rect area)
        {
            if (bossLabelArea.Overlaps(area)) return false;
            for (int i = firstPopupArea; i < busyPopupAreas.Count; i++)
                if (area.Overlaps(busyPopupAreas[i])) return false;
            return true;
        }

        // A faster hit can catch an older one halfway through its arc. Prefer the nearest
        // open edge in this column. Carry the adjustment forward so text never snaps back.
        bool SeparateRisingPopup(ref Rect area, Rect frame)
        {
            var start = area;
            var best = start;
            float distance = start.height + 8;
            void TryEdge(float y)
            {
                float delta = Mathf.Abs(y - start.y);
                if (delta >= distance || y < frame.yMin || y + start.height > frame.yMax) return;
                var moved = start;
                moved.y = y;
                if (!PopupLaneClear(moved)) return;
                distance = delta;
                best = moved;
            }

            for (int i = firstPopupArea; i < busyPopupAreas.Count; i++)
            {
                var used = busyPopupAreas[i];
                if (used.xMax <= start.xMin || used.xMin >= start.xMax) continue;
                TryEdge(used.yMax + 2);
                TryEdge(used.yMin - start.height - 2);
            }
            if (best.y == start.y) return false;
            area = best;
            return true;
        }

        bool ReservePopupArea(ref Rect rect, Rect frame, float font, int digits, int tier, bool heal,
            FormationHit first, float rise)
        {
            float w = Mathf.Clamp(font * .67f * digits + 7, 29, rect.width);
            float h = font + 6;
            // Once a number has launched it rises in screen space. Neither a new sample in the
            // group nor a camera push should pull it sideways into a neighbouring column.
            if (popupOffsets.TryGetValue(first, out var offset))
            {
                nextPopupOffsets[first] = offset;
                if (offset.x < 0) return false;
                rect.center = new Vector2(offset.x, Mathf.Max(frame.yMin + h * .5f, offset.y - rise));
                var area = new Rect(rect.center.x - w * .5f, rect.center.y - h * .5f, w, h);
                if (bossLabelArea.Overlaps(area))
                {
                    // A moving boss bar can catch a rising popup. Let minor hits expire here.
                    // Keep major numbers below the bar, allowing for the outlined type.
                    if (tier < 2)
                    {
                        nextPopupOffsets[first] = Vector2.left;
                        return false;
                    }
                    area.y = bossLabelArea.yMax + 3;
                    rect.center = area.center;
                }
                if (!PopupLaneClear(area))
                {
                    if (tier < 2 || !SeparateRisingPopup(ref area, frame))
                    {
                        nextPopupOffsets[first] = Vector2.left;
                        return false;
                    }
                    rect.center = area.center;
                    nextPopupOffsets[first] = area.center + Vector2.up * rise;
                }
                busyPopupAreas.Add(area);
                return true;
            }

            // Prefer going up to crossing into a different group of actors.
            Vector2 center = rect.center;
            int rows = tier >= 2 ? 5 : 3;
            float best = float.MaxValue;
            Rect chosen = default;
            for (int i = 0; i < rows * 3; i++)
            {
                int row = i / 3 == 4 ? -1 : i / 3;
                int side = i % 3 == 0 ? 0 : i % 3 == 1 ? -1 : 1;
                float x = center.x + side * Mathf.Min(112, w + 3);
                float y = center.y - row * (h + 3) - (heal ? 11 : 0);
                var candidate = new Rect(x - w * .5f, y - h * .5f, w, h);
                if (candidate.yMin < frame.yMin || candidate.yMax > frame.yMax ||
                    candidate.xMin < frame.xMin + 4 || candidate.xMax > frame.xMax - 4) continue;
                if (!PopupLaneClear(candidate)) continue;
                float overlap = 0;
                for (int j = 0; j < firstPopupArea; ++j)
                {
                    var used = busyPopupAreas[j];
                    if (!candidate.Overlaps(used)) continue;
                    overlap += (Mathf.Min(candidate.xMax, used.xMax) - Mathf.Max(candidate.xMin, used.xMin)) *
                               (Mathf.Min(candidate.yMax, used.yMax) - Mathf.Max(candidate.yMin, used.yMin));
                    if (tier < 2 || overlap >= best) break;
                }
                if (overlap > 0 && tier < 2) continue;
                float score = overlap + (row < 0 ? 25 : row * 6) + Mathf.Abs(side) * 9;
                if (score >= best) continue;
                best = score;
                chosen = candidate;
                if (best == 0) break;
            }
            if (best == float.MaxValue) return false;
            busyPopupAreas.Add(chosen);
            rect.center = chosen.center;
            nextPopupOffsets[first] = chosen.center + Vector2.up * rise;
            return true;
        }

        void DrawFormationHealthPopup(FormationHit hit, float age, Rect labelFrame, int hitIndex = 0,
            float combined = -1, int count = 1, FormationHit first = null)
        {
            int tier = hit.Heal ? 1 : FormationImpactTier(hit);
            bool grouped = combined >= 0;
            float lifetime = tier >= 2 ? .82f : tier == 1 ? .70f : .56f;
            if (grouped && tier < 2) lifetime = count > 1 ? .65f : tier == 1 ? .54f : .42f;
            if (age >= lifetime) return;
            var origin = first ?? hit;
            var anchor=FormationFeedbackContactPoint(FormationFeedbackActor(origin.ToId),origin.To,.90f);
            var point=TacticalViewport.Current.FromScreen(battleCamera.WorldToScreenPoint(anchor));
            if(!labelFrame.Contains(point))return;

            float norm = Mathf.Clamp01(age / lifetime);
            Vector2 hitFlow = DisplayBoardDelta(origin.To - origin.From);
            float knockBiasX = hit.Heal ? 0f : (hitFlow.x >= 0f ? 1f : -1f) * (tier >= 2 ? 24f : 14f) * (.45f + .85f * norm);
            int lane=(int)Mathf.Repeat(hitIndex+origin.FromId*2,5)-2;
            float spreadX = grouped
                ? (hit.Heal ? 0f : Mathf.Sign(hitFlow.x) * 8) + lane * 5
                : knockBiasX + lane * (tier >= 2 ? 20f : 13f) * (.55f + .60f * norm);
            float launchV = tier >= 3 ? 136f : tier >= 2 ? 114f : tier == 1 ? 86f : 60f;
            float gravity = tier >= 2 ? 142f : 108f;
            float rise = 14f + launchV * age - .5f * gravity * age * age + (hitIndex % 3) * 7f;
            const float width=216, height=56;
            float x=Mathf.Clamp(point.x+spreadX-width*.5f,labelFrame.xMin+2,labelFrame.xMax-width-2);
            float y=Mathf.Clamp(point.y-rise-height*.5f,labelFrame.yMin+2,labelFrame.yMax-height-2);
            var rect=new Rect(x,y,width,height);

            float startSize = tier >= 3 ? 30 : tier >= 2 ? 26 : tier == 1 ? 18 : 14;
            float peakSize = tier >= 3 ? 44 : tier >= 2 ? 37 : tier == 1 ? 25 : 18;
            float settleSize = tier >= 3 ? 33 : tier >= 2 ? 29 : tier == 1 ? 20 : 15;
            float size;
            if (age < .085f)
            {
                float t = age / .085f;
                float overshoot = 1f + 1.35f * Mathf.Pow(t - 1f, 3) + 1.35f * Mathf.Pow(t - 1f, 2);
                size = Mathf.LerpUnclamped(startSize, peakSize, overshoot);
            }
            else
            {
                size = Mathf.SmoothStep(peakSize, settleSize, Mathf.InverseLerp(.085f, .22f, age));
            }
            if (grouped && tier < 3)
            {
                float scale = hit.Heal ? .86f : !hit.IsOutgoingDamage ? .78f : hit.Secondary ? .84f : 1;
                size *= scale;
                peakSize *= scale;
            }
            float baseAlpha = tier == 0 && !hit.Heal ? .76f : 1f;
            if (grouped && tier < 2 && !hit.Killed)
            {
                // Keep the complete event stream. De-emphasize chip damage when many hits share a lane.
                baseAlpha *= hit.Heal || hit.IsOutgoingDamage ? .90f : .76f;
                size *= .91f;
            }
            float alpha = baseAlpha * (1f - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(lifetime * .52f, lifetime, age)));
            formationDamageNumberStyle??=ApprovedUi.Text(null,32,TextAnchor.MiddleCenter,Color.white,650);
            var style=formationDamageNumberStyle;
            style.fontSize=Mathf.Clamp(Mathf.RoundToInt(size), 12, 52);
            bool outgoing = PvpMirrorDisplayX ? !hit.IsOutgoingDamage : hit.IsOutgoingDamage;
            float displayed = grouped ? combined : hit.Amount;
            string amount = displayed is > 0 and < 1 ? displayed.ToString("0.0#") : displayed.ToString("0");
            string number=hit.Heal?"+"+amount : hit.Killed && outgoing ? amount + "!" : amount;
            if (grouped && !ReservePopupArea(ref rect, labelFrame, peakSize, number.Length, tier, hit.Heal, first, rise)) return;
            style.normal.textColor=hit.Heal?new Color(.035f,.13f,.045f,alpha):new Color(.11f,.02f,.03f,alpha);
            foreach(var offset in DamageNumberOutline)
                GUI.Label(new Rect(rect.position+offset,rect.size),number,style);
            Color fillColor;
            if (hit.Heal)
                fillColor = new Color(.35f, 1f, .43f, alpha);
            else if (!outgoing)
                fillColor = tier >= 2 ? new Color(1f, .52f, .20f, alpha) : new Color(1f, .68f, .32f, alpha);
            else if (hit.Killed)
                fillColor = new Color(1f, .90f, .34f, alpha);
            else if (hit.DamageType == 2)
                fillColor = new Color(1f, .98f, .92f, alpha);
            else if (hit.DamageType == 1)
                fillColor = tier >= 2 ? new Color(.86f, .66f, 1f, alpha) : new Color(.78f, .62f, .96f, alpha);
            else
                fillColor = tier >= 2 ? new Color(1f, .78f, .28f, alpha) : new Color(1f, .34f, .28f, alpha);
            style.normal.textColor = fillColor;
            GUI.Label(rect,number,style);
        }

        void DrawSettlement()
        {
            if(Campaign?.IsPractice==true){DrawPracticeResult();return;}
            if(Campaign!=null){if(CampaignSettlementResultVisible)DrawCampaignResult();return;}
            bool won=Model.Phase==FormationPhase.Won;
            var r = new Rect(340, 152, 600, 386);
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(BattleRect, SettlementBackdropVignette(), new Color(1f, 1f, 1f, .76f));
                if (won)
                    FormationHudChrome.DrawTinted(new Rect(r.center.x - 360, r.y - 70, 720, 230),
                        SettlementVictoryAura(), new Color(1f, 1f, 1f, .72f));
                Fill(new Rect(r.x + 4, r.y + 8, r.width, r.height), new Color(.01f, .02f, .05f, .62f));
                FormationHudChrome.DrawTinted(r,
                    FormationHudChrome.NavyConsoleBezel("legacy-settle-bezel", 600, 386, 6f, 16f, 6f, 16f), Color.white);
                FormationHudChrome.DrawTinted(new Rect(r.x + 2, r.y + 2, r.width - 4, 88),
                    SettlementHeaderBanner(won), Color.white);
            }
            Label(new Rect(r.x + 28, r.y + 14, r.width - 56, 18),
                won ? "OPERATION CLEARED  ·  蓝门突破" : "OPERATION FAILED", 11,
                won ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonAccent, TextAnchor.MiddleLeft);
            Label(new Rect(r.x + 28, r.y + 34, r.width - 56, 44),
                won ? "防线肃清 · 蓝门突破" : "进攻未完成", 30,
                won ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText, TextAnchor.MiddleLeft);
            Label(new Rect(r.x + 28, r.y + 104, r.width - 56, 28),
                won ? $"用时 {Model.Clock:0.0} 秒  ·  剩余 {Model.TimeRemaining:0.0} 秒"
                    : $"仍有 {Model.Defenders.Count(d=>d.Alive)} 名守军，或未及时进门",
                15, FormationHudChrome.TechCyan, TextAnchor.MiddleLeft);
            var top=Model.Units.OrderByDescending(u=>u.DamageDone).FirstOrDefault();
            if(top!=null)
            {
                var card = new Rect(r.x + 28, r.y + 144, r.width - 56, 80);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(card,
                        FormationHudChrome.RecessedWell("legacy-mvp-well", 544, 80, 4f, 10f, 4f, 10f, FormationHudChrome.MutedGold), Color.white);
                    Fill(new Rect(card.x + 1, card.y + 8, 3, card.height - 16), FormationHudChrome.WarmGold);
                }
                DrawFormationPortrait(new Rect(card.x + 14, card.y + 12, 56, 56), top.ArtId);
                Label(new Rect(card.x + 82, card.y + 12, 300, 24), $"◆ 本场 MVP  ·  {top.Name}", 16, FormationHudChrome.WarmGoldLight);
                Label(new Rect(card.x + 82, card.y + 42, 340, 24),
                    $"输出 {top.DamageDone:N0}  ·  全队阵亡 {Model.Units.Sum(u=>u.Deaths)} 次", 14, FormationHudChrome.IvoryText);
            }
            Label(new Rect(r.x + 28, r.y + 242, r.width - 56, 42),
                won ? "领取通关金币与经验，带着已有军阵继续整备。" : "返回同关调整军阵；重试保留购买成果，不重复发奖。",
                14, FormationHudChrome.MutedText, TextAnchor.MiddleLeft);
            if(Button(new Rect(r.x + 28, r.yMax - 68, 258, 46),"同关整备重试"))Retry();
            if(Button(new Rect(r.x + 306, r.yMax - 68, 266, 46),Model.Round<5?"领取奖励 · 下一关":finalRewardClaimed?"开始新挑战":"领取奖励 · 完成挑战",won,true))
            {
                if(Model.Round<5)NextRound();else if(finalRewardClaimed)ResetDemo();
                else {var reward=Session.SettleWin(Model.Round);finalRewardClaimed=reward!=null;notice=reward!=null?$"最终奖励 +{reward.Total}金币、+{reward.Experience}经验；新挑战前保留购买记录。":"奖励尚未结算。";}
            }
        }
    }
}
