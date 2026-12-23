using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Color OperationsSurface = FormationPreparationPalette.Surface;
        static readonly Color OperationsRail = FormationPreparationPalette.Raised;
        static readonly Color OperationsEdge = FormationPreparationPalette.Line;
        static readonly Color OperationsInk = FormationPreparationPalette.Text;
        static readonly Color OperationsMuted = FormationPreparationPalette.Muted;
        static readonly Color OperationsGold = FormationPreparationPalette.Amber;
        static readonly Rect OperationsRouteRect = new Rect(296, 7, 647, 64);
        internal static readonly Rect FormationStrategyHistoryAnchor = new Rect(488, 76, 148, 27);
        static readonly Rect OperationsExitRect = new Rect(20, 20, 36, 36);
        static readonly Rect OperationsScoutRect = new Rect(944, 20, 74, 36);
        internal static readonly Rect FormationScoutRect = new Rect(1114, 457, 152, 38);
        internal static readonly Rect FormationMirrorRect = new Rect(1138, 505, 128, 38);
        Rect VisibleScoutRect => MarketVisible || ShopPanelTransitioning
            ? new Rect(FormationScoutRect.x, 582, FormationScoutRect.width, 36) : FormationScoutRect;
        double mirrorFeedbackUntil;
        bool MirroredRecently => Time.unscaledTimeAsDouble < mirrorFeedbackUntil;
        static readonly Rect OperationsMenuRect = new Rect(1220, 20, 36, 36);
        static readonly int[][] OperationsPlanes = FormationCampaignRules.Nodes
            .Select((node, index) => new { node.Plane, Index = index })
            .GroupBy(node => node.Plane).OrderBy(group => group.Key)
            .Select(group => group.Select(node => node.Index).ToArray()).ToArray();
        int formationInspectedNode = -1;
        bool formationExitOpen, campaignScoutOwn;
        internal bool FormationStrategyHistoryOpen { get; private set; }

        int[] OperationsPlaneNodes => OperationsPlanes[Campaign.CurrentNode.Plane - 1];
        bool FormationStrategyHistoryAvailable => Campaign != null && Campaign.SynergyTrial == null && !Campaign.IsStandaloneBossTrial && !CombatViewActive &&
            !MarketVisible && !ShopPanelTransitioning;
        bool FormationScoutAvailable => Model?.Phase == FormationPhase.Preparation &&
            !CampaignInteractionBlocked && !formationMenuOpen && !shopOddsVisible && !rewardHistoryOpen;

        bool MirrorAvailable => FormationScoutAvailable && CanTrade && Campaign != null && !PvpModeActive &&
            !MarketVisible && !ShopPanelTransitioning && !FormationBoardUnfoldActive && !FormationBattleOpeningActive &&
            !FormationStrategyHistoryOpen && !FormationTraitDetailsOpen && !EquipmentCombinationPending &&
            !campaignSeaPainting && openingGroundBall == null && Model.Units.Count > 0;

        public Rect FormationRouteNodeRect(int nodeIndex)
        {
            if (Campaign == null || Campaign.SynergyTrial != null || Campaign.IsStandaloneBossTrial || Campaign.IsMapTrial)
                return Rect.zero;
            var nodes = OperationsPlaneNodes;
            int slot = Array.IndexOf(nodes, nodeIndex);
            if (slot < 0) return Rect.zero;
            float width = OperationsRouteRect.width / nodes.Length;
            return new Rect(OperationsRouteRect.x + slot * width, OperationsRouteRect.y, width, OperationsRouteRect.height);
        }

        Rect FormationRouteDetailsRect
        {
            get
            {
                var anchor = FormationRouteNodeRect(formationInspectedNode);
                if (anchor.width <= 0) return Rect.zero;
                return new Rect(Mathf.Clamp(anchor.center.x - 147, 15, 971),
                    MarketVisible ? FormationMarketRect.yMax + 6 : FormationStrategyHistoryAnchor.yMax + 8, 294, 113);
            }
        }

        bool CloseFormationRouteDetails()
        {
            if (formationInspectedNode < 0) return false;
            formationInspectedNode = -1;
            return true;
        }

        bool OperationsBlocksPoint(Vector2 point) =>
            (formationInspectedNode >= 0 && FormationRouteDetailsRect.Contains(point)) ||
            (FormationStrategyHistoryAvailable && FormationStrategyHistoryAnchor.Contains(point)) ||
            CommanderPrepBlocksPoint(point) ||
            (FormationScoutAvailable && !DraggingOverRightSale(point) && VisibleScoutRect.Contains(point)) ||
            (MirrorAvailable && !DraggingOverRightSale(point) && FormationMirrorRect.Contains(point)) ||
            (FormationGuideAvailable && LineupGuideEntryRect.Contains(point));

        bool DraggingOverRightSale(Vector2 point) => pointerHeld && shopDragInstance > 0 && FormationSellRight.Contains(point);

        void OperationsLabel(Rect rect, string value, int size, Color color, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft) =>
            GUI.Label(rect, value, approvedShop.LoopText(size, align, color, bold ? 650 : 400));

        bool OperationsButton(Rect rect, string text, bool active = false)
        {
            TrackFormationUiHover(rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            if (hover || active)
                Fill(rect, active ? FormationPreparationPalette.Selected : FormationPreparationPalette.Hover);
            OperationsLabel(rect, text, 13, GUI.enabled ? OperationsInk : OperationsMuted, false, TextAnchor.MiddleCenter);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (pressed) PlayFormationPrintActionSound(text);
            return pressed;
        }

        bool PrintedOperationsButton(Rect rect, string text, bool active = false)
        {
            TrackFormationUiHover(rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var pill = FormationHudChrome.Pill("ops-top-btn", 160, 72, 7f);
                Color fill = !GUI.enabled
                    ? new Color(0.09f, 0.12f, 0.19f, 0.55f)
                    : active
                        ? new Color(0.20f, 0.34f, 0.54f, 0.92f)
                        : hover
                            ? new Color(0.18f, 0.26f, 0.42f, 0.92f)
                            : new Color(0.11f, 0.16f, 0.27f, 0.80f);
                Color border = !GUI.enabled
                    ? new Color(0.28f, 0.34f, 0.45f, 0.35f)
                    : active
                        ? (Color)FormationHudChrome.WarmGold
                        : hover
                            ? (Color)FormationHudChrome.TechCyan
                            : new Color(0.36f, 0.46f, 0.64f, 0.55f);
                FormationHudChrome.DrawTinted(rect, pill, fill);
                ApprovedUi.Border(rect, border);
            }
            OperationsLabel(rect, text, 13,
                !GUI.enabled ? FormationHudChrome.DimText : active ? FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText,
                true, TextAnchor.MiddleCenter);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (pressed) PlayFormationPrintActionSound(text);
            return pressed;
        }

        void DrawFormationScoutControl()
        {
            if (!FormationScoutAvailable) return;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && openingGroundBall == null && !pointerHeld && !equipmentDragging;
            if (ScoutButton(VisibleScoutRect, false))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                ToggleFormationView();
            }
            if (MirrorAvailable)
            {
                bool hovering = GUI.enabled && FormationMirrorRect.Contains(Event.current.mousePosition);
                if (ScoutButton(FormationMirrorRect, true)) MirrorLineup();
                if (hovering && Event.current.type == EventType.Repaint) DrawMirrorPreview();
            }
            GUI.enabled = enabled;
        }

        internal void MirrorLineup()
        {
            if (!MirrorAvailable || pointerHeld || equipmentDragging || !Model.TryMirrorDeployment()) return;
            Session.SavePositions(Model);
            if (ViewingDefenders) SetFormationView(false, true);
            SyncActors();
            mirrorFeedbackUntil = Time.unscaledTimeAsDouble + 1.6;
            PlayFormationUiSound(FormationUiSound.BoardDeploy);
        }

        bool ScoutButton(Rect rect, bool mirror)
        {
            TrackFormationUiHover(mirror ? "mirror-lineup" : "scout-toggle", rect, GUI.enabled);
            bool hovered = GUI.enabled && rect.Contains(Event.current.mousePosition);
            string label = mirror ? (MirroredRecently ? "已换边" : "整队换边") : ViewingDefenders ? "返回布阵" : "查看守军";
            if (Event.current.type == EventType.Repaint)
            {
                var face = FormationHudChrome.ChamferFill("scout-face", 304, 76, 12, 2, 12, 2);
                var border = FormationHudChrome.ChamferBorder("scout-rim", 304, 76, 12, 2, 12, 2, 2);
                FormationHudChrome.DrawTinted(rect, face, hovered ? new Color(.27f, .25f, .42f, .98f) : new Color(.095f, .1f, .20f, .91f));
                FormationHudChrome.DrawTinted(rect, border, hovered ? ConvoyHud.Gold : new Color(.82f, .79f, .94f, .65f));
                ConvoyHud.Icon(new Rect(rect.x + 12, rect.y + 9, 20, 20), mirror ? "swap" : "eye", hovered ? ConvoyHud.Gold : ConvoyHud.Lilac);
            }
            OperationsLabel(new Rect(rect.x + 39, rect.y, 70, rect.height), label, 14, ConvoyHud.Text, true);
            if (!mirror)
            {
                OperationsLabel(new Rect(rect.x + 94, rect.y, 24, rect.height), Model.RemainingDefenders.ToString(), 15,
                    ConvoyHud.Gold, true, TextAnchor.MiddleCenter);
                var key = new Rect(rect.xMax - 29, rect.y + 9, 18, 20);
                ApprovedUi.Border(key, new Color(1, 1, 1, .6f));
                OperationsLabel(key, "V", 12, ConvoyHud.Text, true, TextAnchor.MiddleCenter);
            }
            return GUI.Button(rect, new GUIContent(string.Empty, mirror ? "交换上下路，前后排不变" : label + " [V]"), GUIStyle.none);
        }

        void DrawMirrorPreview()
        {
            var box = new Rect(FormationMirrorRect.x - 278, FormationMirrorRect.yMax - 150, 266, 150);
            Fill(box, new Color(.035f, .065f, .115f, .98f));
            ApprovedUi.Border(box, FormationHudChrome.TechCyan);
            float y = box.y + 31;
            Color gold = FormationHudChrome.WarmGoldLight;
            Color cyan = FormationHudChrome.TechCyan;
            var carry = Model.Units.Find(u => u.Instance == Campaign.MainCarryInstance);
            DrawBoard(box.x + 14, MirroredRecently ? "换边完成" : "当前站位", false);
            DrawBoard(box.xMax - 114, MirroredRecently ? "点击换回" : "换边预览", true);
            OperationsLabel(new Rect(box.center.x - 18, y, 36, 17), "上", 11, FormationHudChrome.DimText, false, TextAnchor.MiddleCenter);
            OperationsLabel(new Rect(box.center.x - 18, y + 63, 36, 17), "下", 11, FormationHudChrome.DimText, false, TextAnchor.MiddleCenter);
            OperationsLabel(new Rect(box.center.x - 18, y + 18, 36, 44), "→", 19, gold, true, TextAnchor.MiddleCenter);
            if (carry != null)
                OperationsLabel(new Rect(box.x + 14, y + 86, 154, 24), "主力 · " + ShortBattleName(carry), 12, gold, true);
            OperationsLabel(new Rect(box.xMax - 112, y + 86, 98, 24), "前后排不变", 12,
                FormationHudChrome.IvoryText, false, TextAnchor.MiddleRight);

            void DrawBoard(float x, string label, bool preview)
            {
                OperationsLabel(new Rect(x, box.y + 4, 100, 23), label, 13, preview ? cyan : FormationHudChrome.IvoryText,
                    true, TextAnchor.MiddleCenter);
                const int cell = 10;
                int columns = FormationBattleModel.DeploymentColumns;
                int rows = FormationBattleModel.Height;
                Color grid = new Color(.28f, .43f, .57f, .52f);
                for (int i = 0; i <= columns; ++i) Fill(new Rect(x + i * cell, y, 1, rows * cell), grid);
                for (int i = 0; i <= rows; ++i) Fill(new Rect(x, y + i * cell, columns * cell, 1), grid);
                foreach (var unit in Model.Units)
                {
                    var cells = FormationDeployment.Cells(preview ? unit.MirroredSpawn : unit.Spawn, unit.Footprint);
                    Fill(new Rect(x + cells.x * cell + 1, y + (rows - cells.yMax) * cell + 1,
                        cells.width * cell - 1, cells.height * cell - 1), unit == carry ? gold : cyan);
                }
            }
        }

        void DrawFormationOperationsHeader()
        {
            ConvoyHud.Header(105);
            if (ConvoyHud.RoundButton(OperationsExitRect, "exit", "退出游戏"))
            {
                CloseCampaignPanels();
                SetMarketVisible(false);
                CloseFormationTraitDetails();
                formationExitOpen = true;
            }

            var trial = Campaign.SynergyTrial;
            bool practice = Campaign.IsMapTrial || trial != null || Campaign.IsBossTrial;
            if (practice)
            {
                string title = Campaign.IsMapTrial ? FormationBattleMaps.DisplayName(Campaign.CurrentBoard) + " · 地图试玩"
                    : trial == null ? Campaign.BossTrialName + " · 首领试玩" : trial.Title + " · 羁绊试玩";
                OperationsLabel(new Rect(74, 14, 838, 46), title, 20, ConvoyHud.Text, true);
            }
            else DrawFormationNodeRail();

            var scout = OperationsScoutRect;
            TrackFormationUiHover("monster-info", scout, GUI.enabled);
            bool scoutHover = GUI.enabled && scout.Contains(Event.current.mousePosition);
            var scoutInk = scoutHover ? ConvoyHud.Gold : ConvoyHud.Soft;
            ConvoyHud.Icon(new Rect(scout.x, scout.y + 9, 18, 18), "shield", scoutInk);
            OperationsLabel(new Rect(scout.x + 20, scout.y, 53, scout.height), "守军信息", 12, scoutInk, true);
            if (GUI.Button(scout, new GUIContent(string.Empty, "查看本关守军与阵型"), GUIStyle.none))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                OpenFormationOperationsPanel();
                campaignScoutOwn = false;
                campaignScoutScroll = Vector2.zero;
                campaignScoutingOpen = true;
            }

            var life = new Rect(1025, 20, 66, 36);
            if (practice)
                OperationsLabel(life, "无限金币", 13, ConvoyHud.Gold, true, TextAnchor.MiddleCenter);
            else
            {
                Color red = new Color(1, .53f, .54f);
                ConvoyHud.Icon(new Rect(life.x, life.y + 7, 21, 21), "heart", red);
                OperationsLabel(new Rect(life.x + 26, life.y - 1, 45, 36), Campaign.SquadHP.ToString(),
                    22, Campaign.SquadHP <= 25 ? red : ConvoyHud.Text, true);
            }
            Fill(new Rect(1094, 22, 1, 29), new Color(1, 1, 1, .35f));
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && Model.Phase == FormationPhase.Preparation;
            if (ConvoyHud.RoundButton(new Rect(1106, 20, 36, 36), "people", "搭档"))
            {
                OpenFormationTacticalDecisions();
            }
            GUI.enabled = enabled;
            if (FormationTrialHasGuideButton)
            {
                if (PrintedOperationsButton(FormationGuideButtonRect, trial != null ? "换羁绊" : "规则"))
                {
                    OpenFormationOperationsPanel();
                    if (trial != null) OpenFormationTrialPicker(FormationMenuPage.SynergyTrials);
                    else campaignRouteOpen = true;
                }
            }
            else if (FormationGuideAvailable)
            {
                var book = new Rect(FormationGuideButtonRect.center.x - 18, FormationGuideButtonRect.y, 36, 36);
                if (ConvoyHud.RoundButton(FormationGuideButtonRect, "book", "推荐阵容"))
                {
                    OpenFormationLineupGuide(outsideRun: false);
                }
                if (!string.IsNullOrEmpty(LineupGuides.SelectedId))
                    ConvoyHud.Disc(new Rect(book.xMax - 8, book.y + 1, 8, 8), ConvoyHud.Gold, ConvoyHud.Ink);
            }
        }

        void OpenFormationOperationsPanel()
        {
            CloseCampaignPanels();
            CloseFormationTraitDetails();
            SetMarketVisible(false);
        }

        FormationCampaignRules.DataRecord FormationStrategyAt(int slot)
        {
            var augments = Campaign.AugmentIds;
            string id = slot == 0 ? Campaign.PreplanId : slot <= augments.Count ? augments[slot - 1] : null;
            return id == null ? null : FormationCampaignRules.FindRecord(id);
        }

        void DrawFormationStrategyHistoryToggle()
        {
            if (!FormationStrategyHistoryAvailable) return;
            var r = FormationStrategyHistoryAnchor;
            bool open = FormationStrategyHistoryOpen;
            TrackFormationUiHover("strategy-history", r, GUI.enabled);
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            Color accent = open || hover ? ConvoyHud.Gold : ConvoyHud.Text;
            int count = 0;
            for (int slot = 0; slot < 4; slot++)
                if (FormationStrategyAt(slot) != null) count++;
            ConvoyHud.Fade(r, new Color(.06f, .07f, .15f, .16f), new Color(.08f, .08f, .17f, .86f), true);
            ConvoyHud.Icon(new Rect(r.x + 16, r.y + 6, 15, 15), "grid", ConvoyHud.Gold);
            OperationsLabel(new Rect(r.x + 42, r.y, 64, r.height), "本局策略", 13, accent, true);
            OperationsLabel(new Rect(r.x + 105, r.y - 1, 15, r.height), count.ToString(), 15, ConvoyHud.Gold, true);
            ConvoyHud.Icon(new Rect(r.xMax - 23, r.y + 7, 13, 13), open ? "up" : "down", accent);
            if (!GUI.Button(r, GUIContent.none, GUIStyle.none)) return;
            if (!open) OpenFormationOperationsPanel();
            FormationStrategyHistoryOpen = !open;
        }

        void DrawFormationStrategyIcon(Rect icon, FormationCampaignRules.DataRecord strategy)
        {
            EnsureStrategyArt();
            int column = strategy.Tier switch { "银" => 1, "金" => 2, "彩" => 3, _ => 0 };
            if (strategyPlates != null)
                GUI.DrawTextureWithTexCoords(icon, strategyPlates, new Rect(column / 4f, .73f, .25f, .27f));
            else Fill(icon, StrategyGlints[column]);
            if (strategyProps != null)
            {
                int art = StrategyIllustration(strategy.Id, strategy.Kind);
                float side = Mathf.Min(icon.width, icon.height) * 1.12f;
                var image = new Rect(icon.center.x - side / 2, icon.center.y - side / 2, side, side);
                GUI.DrawTextureWithTexCoords(image, strategyProps, StrategyTile(art % 3, art / 3, 3, 2));
            }
            else OperationsLabel(icon, "◆", 12, StrategyInk[column], true, TextAnchor.MiddleCenter);
        }

        void DrawFormationStrategyHistory()
        {
            DrawFormationStrategyHistoryToggle();
            if (!FormationStrategyHistoryOpen) return;
            const float width = 510, contentWidth = 435;
            float left = FormationStrategyHistoryAnchor.center.x - width / 2;
            float top = FormationStrategyHistoryAnchor.yMax + 4;
            var body = CampaignText(13);
            body.normal.textColor = FormationHudChrome.MutedText;
            float height = 46;
            int count = 0;
            for (int slot = 0; slot < 4; slot++)
            {
                var strategy = FormationStrategyAt(slot);
                if (strategy == null) continue;
                height += Mathf.Max(54, body.CalcHeight(new GUIContent(strategy.Effect), contentWidth) + 34);
                count++;
            }
            var panel = new Rect(left, top, width, height + (count == 0 ? 43 : 8));
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(panel,
                    FormationHudChrome.NavyConsoleBezel("strategy-drawer", 510, 320, 6f, 14f, 6f, 14f), Color.white);
            OperationsLabel(new Rect(left + 14, top + 7, 370, 30), "本局策略", 16, FormationHudChrome.IvoryText, true);
            if (PrintedOperationsButton(new Rect(panel.xMax - 36, top + 6, 27, 28), "×"))
                FormationStrategyHistoryOpen = false;

            if (count == 0)
                OperationsLabel(new Rect(left + 14, top + 42, width - 28, 31), "尚未选择策略", 13, FormationHudChrome.MutedText);
            float y = top + 41;
            for (int slot = 0; slot < 4; slot++)
            {
                var strategy = FormationStrategyAt(slot);
                if (strategy == null) continue;
                var effect = new GUIContent(strategy.Effect);
                float rowHeight = Mathf.Max(54, body.CalcHeight(effect, contentWidth) + 34);
                FormationHudChrome.DrawDivider(left + 12, y, width - 24);
                DrawFormationStrategyIcon(new Rect(left + 13, y + 9, 39, 36), strategy);
                OperationsLabel(new Rect(left + 62, y + 6, 270, 22), strategy.Name, 15, FormationHudChrome.IvoryText, true);
                OperationsLabel(new Rect(panel.xMax - 147, y + 6, 133, 22),
                    slot == 0 ? "开局预案" : $"{strategy.Tier}档 · {strategy.Kind}", 11,
                    slot == 0 ? FormationHudChrome.WarmGold : FormationHudChrome.TechCyan,
                    true, TextAnchor.MiddleRight);
                GUI.Label(new Rect(left + 62, y + 29, contentWidth, rowHeight - 31), effect, body);
                y += rowHeight;
            }

            var input = Event.current;
            if (GUI.enabled && input.type == EventType.MouseUp && input.button == 0 &&
                !panel.Contains(input.mousePosition) && !FormationStrategyHistoryAnchor.Contains(input.mousePosition))
            {
                FormationStrategyHistoryOpen = false;
                input.Use();
            }
        }

        void DrawFormationNodeRail()
        {
            var currentNode = Campaign.CurrentNode;
            OperationsLabel(new Rect(63, 10, 69, 51), currentNode.Id, 31, ConvoyHud.Text, true, TextAnchor.MiddleCenter);
            Fill(new Rect(136, 22, 1, 29), new Color(1, 1, 1, .4f));
            OperationsLabel(new Rect(148, 13, 144, 26), FormationBattleMaps.DisplayName(Campaign.CurrentBoard),
                17, ConvoyHud.Text, true);
            string plane = currentNode.Plane switch { 1 => "I", 2 => "II", 3 => "III", _ => currentNode.Plane.ToString() };
            var context = new Rect(148, 40, 147, 22);
            bool ranked = Campaign.RankedDifficulty;
            string mode = ranked ? $"难度 {Campaign.Difficulty:00}  ›" : Campaign.IsTutorial ? "新手教程" : Campaign.IsPractice ? "试玩" : "整备阶段";
            bool showDetail = ranked && GUI.enabled && context.Contains(Event.current.mousePosition);
            OperationsLabel(context, $"位面 {plane}    ·    {mode}", 12, showDetail ? ConvoyHud.Gold : ConvoyHud.Soft);
            if (ranked && TraitHit(context, "查看挑战难度"))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                formationStartPage = FormationStartPage.Brief;
            }

            var nodes = OperationsPlaneNodes;
            float first = FormationRouteNodeRect(nodes[0]).center.x;
            float last = FormationRouteNodeRect(nodes[nodes.Length - 1]).center.x;
            Fill(new Rect(first, 30, last - first, 1.5f), new Color(.71f, .72f, .85f, .35f));
            if (Campaign.NodeIndex > nodes[0])
                Fill(new Rect(first, 30, FormationRouteNodeRect(Campaign.NodeIndex).center.x - first, 1.5f), ConvoyHud.Gold);
            foreach (int index in nodes)
            {
                var node = FormationCampaignRules.Nodes[index];
                var r = FormationRouteNodeRect(index);
                bool current = Campaign.NodeIndex == index, passed = index < Campaign.NodeIndex;
                bool active = formationInspectedNode == index || GUI.enabled && r.Contains(Event.current.mousePosition);
                var edge = active ? ConvoyHud.Text : current || passed ? ConvoyHud.Gold : new Color(.56f, .57f, .68f);
                float x = r.center.x;
                if (current)
                {
                    ConvoyHud.Disc(new Rect(x - 24, 7, 48, 48), new Color(1f, .72f, .34f, .1f), Color.clear);
                    ConvoyHud.Disc(new Rect(x - 19, 12, 38, 38), ConvoyHud.Ink, edge);
                }
                var face = current ? new Color(1f, .73f, .39f) : active ? new Color(.29f, .27f, .4f)
                    : passed ? new Color(.25f, .23f, .27f) : new Color(.11f, .12f, .20f);
                ConvoyHud.Disc(new Rect(x - 16, 15, 32, 32), face, current ? ConvoyHud.Text : edge);
                string icon = node.Kind switch
                {
                    "遭遇" => "encounter", "奖励" => "box", "补给" => "care",
                    "战斗战备" => "shield", "首领" => "skull", _ => "blade"
                };
                ConvoyHud.Icon(new Rect(x - 9, 22, 18, 18), icon,
                    current ? ConvoyHud.Ink : passed || active ? ConvoyHud.Gold : ConvoyHud.Soft);
                string label = node.Kind == "战斗战备" ? "战备" : node.Kind;
                OperationsLabel(new Rect(r.x, 51, r.width, 20), label, 12,
                    current ? ConvoyHud.Gold : passed || active ? ConvoyHud.Text : ConvoyHud.Soft,
                    current || passed || active, TextAnchor.MiddleCenter);
                if (GUI.Button(r, new GUIContent(string.Empty, $"{node.Id} · {node.Kind}"), GUIStyle.none))
                    ToggleFormationRouteNode(index);
            }
        }

        internal void ToggleFormationRouteNode(int index)
        {
            if (FormationRouteNodeRect(index).width <= 0 || CampaignInteractionBlocked || formationMenuOpen || CombatViewActive) return;
            bool open = formationInspectedNode != index;
            CloseFormationInspection();
            CloseFormationTraitDetails();
            CancelFormationEquipmentInteraction();
            CloseFormationEquipmentDetails();
            CancelFormationDrag();
            formationInspectedNode = open ? index : -1;
        }


        void DrawFormationRouteDetails()
        {
            if (Campaign == null || formationInspectedNode < 0) return;
            var r = FormationRouteDetailsRect;
            if (r.width <= 0) { CloseFormationRouteDetails(); return; }
            var node = FormationCampaignRules.Nodes[formationInspectedNode];
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(r,
                    FormationHudChrome.NavyConsoleBezel("route-detail-panel", 294, 113, 4f, 12f, 4f, 12f), Color.white);
            OperationsLabel(new Rect(r.x + 12, r.y + 6, 210, 16), formationInspectedNode == Campaign.NodeIndex
                ? "当前节点" : formationInspectedNode < Campaign.NodeIndex ? "已通关" : "未到达", 10,
                formationInspectedNode == Campaign.NodeIndex ? FormationHudChrome.WarmGold : FormationHudChrome.MutedText, true);
            OperationsLabel(new Rect(r.x + 12, r.y + 22, 235, 24), $"{node.Id} · {node.Kind}", 17, FormationHudChrome.IvoryText, true);
            if (PrintedOperationsButton(new Rect(r.xMax - 31, r.y + 6, 23, 23), "×")) CloseFormationRouteDetails();
            FormationHudChrome.DrawDivider(r.x + 12, r.y + 49, r.width - 24);
            string time = float.IsPositiveInfinity(node.TimeLimit) ? "不限时" : $"限时 {node.TimeLimit:0} 秒";
            string facts = node.Kind == "补给" ? "补给五选一" : $"{Campaign.DefenseCount(node)} 名守军 · {time}";
            OperationsLabel(new Rect(r.x + 12, r.y + 55, r.width - 24, 20), facts, 13, FormationHudChrome.TechCyan, true);
            string description = node.Kind switch
            {
                "遭遇" => "战前可选 4 档难度",
                "战斗战备" => "战前选 1 项战备",
                "补给" => "领取补给后继续",
                _ => string.Empty
            };
            if (!string.IsNullOrEmpty(description))
                OperationsLabel(new Rect(r.x + 12, r.y + 79, r.width - 24, 22), description, 12, FormationHudChrome.MutedText);
        }

        void DrawFormationExitConfirmation()
        {
            if (!formationExitOpen) return;
            Fill(BattleRect, new Color(.02f, .03f, .06f, .76f));
            var r = new Rect(421, 254, 438, 177);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(r,
                    FormationHudChrome.NavyConsoleBezel("exit-confirm-panel", 438, 177, 6f, 16f, 6f, 16f), Color.white);
            OperationsLabel(new Rect(r.x + 22, r.y + 18, 370, 34), "退出游戏？", 22, FormationHudChrome.IvoryText, true);
            OperationsLabel(new Rect(r.x + 22, r.y + 62, 394, 28), "当前进度不会保存", 14, FormationHudChrome.MutedText);
            if (FormationHudChrome.DarkAction(new Rect(r.x + 196, r.yMax - 54, 106, 37), "继续游玩")) formationExitOpen = false;
            if (FormationHudChrome.DarkAction(new Rect(r.x + 307, r.yMax - 54, 112, 37), "确认退出", true, true, FormationHudChrome.CrimsonTop)) Application.Quit();
        }
    }
}
