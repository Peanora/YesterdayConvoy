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
        static readonly Rect OperationsRouteRect = new Rect(210, 9, 787, 58);
        internal static readonly Rect FormationStrategyHistoryAnchor = new Rect(527, 76, 228, 27);
        static readonly Rect OperationsExitRect = new Rect(14, 20, 58, 36);
        static readonly Rect OperationsScoutRect = new Rect(83, 20, 113, 36);
        internal static readonly Rect FormationScoutRect = new Rect(1124, 435, 56, 58);
        internal static readonly Rect FormationMirrorRect = new Rect(1124, 501, 56, 58);
        double mirrorFeedbackUntil;
        bool MirroredRecently => Time.unscaledTimeAsDouble < mirrorFeedbackUntil;
        static readonly Rect OperationsMenuRect = new Rect(1215, 20, 49, 36);
        static readonly int[][] OperationsPlanes = FormationCampaignRules.Nodes
            .Select((node, index) => new { node.Plane, Index = index })
            .GroupBy(node => node.Plane).OrderBy(group => group.Key)
            .Select(group => group.Select(node => node.Index).ToArray()).ToArray();
        int formationInspectedNode = -1;
        bool formationExitOpen, campaignScoutOwn;
        internal bool FormationStrategyHistoryOpen { get; private set; }
        Texture2D operationsNodeIcons;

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
            float width = (OperationsRouteRect.width - 91) / nodes.Length;
            return new Rect(OperationsRouteRect.x + 83 + slot * width, 12, width, 53);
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
            (FormationScoutAvailable && FormationScoutRect.Contains(point)) ||
            (MirrorAvailable && FormationMirrorRect.Contains(point)) ||
            (FormationGuideAvailable && LineupGuideEntryRect.Contains(point));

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
            GUI.enabled = enabled && openingGroundBall == null;
            if (ScoutButton(FormationScoutRect, false))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                ToggleFormationView();
            }
            if (MirrorAvailable)
            {
                GUI.enabled = GUI.enabled && !pointerHeld && !equipmentDragging;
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
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("scout-bezel", 112, 116, 6f, 14f, 6f, 14f, goldCorners: false, topGoldFilament: false);
                FormationHudChrome.DrawTinted(rect, bezel, hovered ? new Color(1.18f, 1.24f, 1.32f, 1f) : Color.white);
                var border = FormationHudChrome.ChamferBorder("scout-border", 112, 116, 6f, 14f, 6f, 14f, 2.6f);
                FormationHudChrome.DrawTinted(rect, border, hovered ? FormationHudChrome.WarmGold : FormationHudChrome.TechCyan);
                if (!mirror)
                {
                    var keyRect = new Rect(rect.xMax - 17, rect.y + 4, 13, 12);
                    Fill(keyRect, new Color(0.41f, 0.79f, 1f, 0.22f));
                    OperationsLabel(keyRect, "V", 8, FormationHudChrome.TechCyan, true, TextAnchor.MiddleCenter);
                }
                Fill(new Rect(rect.x + 8, rect.y + 38, rect.width - 16, 1), new Color(0.41f, 0.79f, 1f, 0.35f));
            }
            string label = mirror ? (MirroredRecently ? "已换边" : "整队换边") : ViewingDefenders ? "返回布阵" : "查看守军";
            string direction = mirror ? "↑↓" : ViewingDefenders ? "←" : "→";
            OperationsLabel(new Rect(rect.x, rect.y + 3, rect.width, 33), direction, 22,
                hovered ? FormationHudChrome.WarmGoldLight : FormationHudChrome.TechCyan, true, TextAnchor.MiddleCenter);
            OperationsLabel(new Rect(rect.x, rect.y + 39, rect.width, 16), label, 10,
                FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
            return GUI.Button(rect, mirror ? GUIContent.none : new GUIContent(string.Empty, label + " [V]"), GUIStyle.none);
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
            FormationHudChrome.DrawTopBarSurface(new Rect(0, 0, 1280, 77));
            if (PrintedOperationsButton(OperationsExitRect, "‹ 退出"))
            {
                CloseCampaignPanels();
                SetMarketVisible(false);
                CloseFormationTraitDetails();
                formationExitOpen = true;
            }

            var scout = OperationsScoutRect;
            TrackFormationUiHover("monster-info", scout, GUI.enabled);
            bool scoutHover = GUI.enabled && scout.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var pill = FormationHudChrome.Pill("ops-scout-btn", 226, 72, 7f);
                FormationHudChrome.DrawTinted(scout, pill, scoutHover
                    ? new Color(0.18f, 0.26f, 0.42f, 0.92f)
                    : new Color(0.11f, 0.16f, 0.27f, 0.80f));
                ApprovedUi.Border(scout, scoutHover ? (Color)FormationHudChrome.TechCyan : new Color(0.36f, 0.46f, 0.64f, 0.55f));
                var countPill = new Rect(scout.xMax - 30, scout.y + 6, 24, 24);
                FormationHudChrome.DrawTinted(countPill, FormationHudChrome.Pill("ops-count-pill", 48, 48, 5f),
                    new Color(0.76f, 0.24f, 0.20f, 0.90f));
            }
            OperationsLabel(new Rect(scout.x + 10, scout.y, 70, scout.height), "守军信息", 13, FormationHudChrome.IvoryText, true);
            OperationsLabel(new Rect(scout.xMax - 30, scout.y + 6, 24, 24),
                Model.RemainingDefenders.ToString(), 14, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
            if (GUI.Button(scout, GUIContent.none, GUIStyle.none))
            {
                PlayFormationUiSound(FormationUiSound.Click);
                OpenFormationOperationsPanel();
                campaignScoutOwn = false;
                campaignScoutScroll = Vector2.zero;
                campaignScoutingOpen = true;
            }

            var trial = Campaign.SynergyTrial;
            var life = new Rect(1006, 20, 86, 36);
            FormationHudChrome.DrawDivider(life.x - 4, life.y + 2, 1, 32);
            if (Campaign.IsMapTrial)
            {
                var panel = OperationsRouteRect;
                OperationsLabel(new Rect(panel.x + 12, panel.y + 12, panel.width - 24, 34),
                    FormationBattleMaps.DisplayName(Campaign.CurrentBoard) + " · 地图试玩", 18, FormationHudChrome.WarmGold, true);
                OperationsLabel(life, "无限金币", 12, FormationHudChrome.WarmGold, true, TextAnchor.MiddleCenter);
            }
            else if (trial != null || Campaign.IsBossTrial)
            {
                var panel = OperationsRouteRect;
                OperationsLabel(new Rect(panel.x + 12, panel.y + 12, panel.width - 24, 34),
                    trial == null ? Campaign.BossTrialName + " · 首领试玩" : trial.Title + " · 羁绊试玩", 18, FormationHudChrome.WarmGold, true);
                OperationsLabel(life, "无限金币", 12, FormationHudChrome.WarmGold, true, TextAnchor.MiddleCenter);
            }
            else
            {
                DrawFormationNodeRail();
                OperationsLabel(new Rect(life.x + 6, life.y, 19, 35), "♥", 17, FormationHudChrome.CrimsonAccent, true);
                OperationsLabel(new Rect(life.x + 25, life.y + 1, 58, 14), "生命", 10, FormationHudChrome.MutedText);
                OperationsLabel(new Rect(life.x + 25, life.y + 14, 58, 22), Campaign.SquadHP.ToString(), 22,
                    Campaign.SquadHP <= 25 ? FormationHudChrome.CrimsonAccent : FormationHudChrome.IvoryText, true);
            }
            bool preparing = Model.Phase == FormationPhase.Preparation;
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && preparing;
            if (PrintedOperationsButton(new Rect(1096, 20, 56, 36), "搭档"))
                OpenFormationTacticalDecisions();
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
            else if (FormationGuideAvailable &&
                PrintedOperationsButton(FormationGuideButtonRect, "推荐阵容", !string.IsNullOrEmpty(LineupGuides.SelectedId)))
            {
                OpenFormationLineupGuide(outsideRun: false);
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
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var pill = FormationHudChrome.Pill("strategy-bar-pill", 456, 54, 8f);
                FormationHudChrome.DrawTinted(r, pill, open || hover
                    ? new Color(0.14f, 0.21f, 0.35f, 0.94f)
                    : new Color(0.08f, 0.12f, 0.21f, 0.88f));
                ApprovedUi.Border(r, open ? (Color)FormationHudChrome.WarmGold
                    : hover ? (Color)FormationHudChrome.TechCyan : new Color(0.42f, 0.52f, 0.70f, 0.55f));
            }
            for (int slot = 0; slot < 4; slot++)
            {
                var icon = new Rect(r.x + 8 + 28 * slot, r.y + 3, 24, 21);
                var strategy = FormationStrategyAt(slot);
                if (strategy == null)
                {
                    Fill(icon, new Color(0.05f, 0.08f, 0.14f, 0.85f));
                    ApprovedUi.Border(icon, new Color(0.32f, 0.40f, 0.56f, 0.50f));
                    OperationsLabel(icon, "·", 11, FormationHudChrome.DimText, false, TextAnchor.MiddleCenter);
                }
                else DrawFormationStrategyIcon(icon, strategy);
            }
            FormationHudChrome.DrawDivider(r.x + 118, r.y + 5, 1, 17);
            var label = new Rect(r.x + 125, r.y, 76, r.height);
            OperationsLabel(label, "本局策略", 12, FormationHudChrome.IvoryText, true, TextAnchor.MiddleCenter);
            OperationsLabel(new Rect(r.xMax - 22, r.y, 16, r.height), open ? "−" : "+", 15, FormationHudChrome.WarmGold,
                true, TextAnchor.MiddleCenter);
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
            if (operationsNodeIcons == null)
                operationsNodeIcons = Resources.Load<Texture2D>("formation-node-icons");
            var panel = OperationsRouteRect;
            FormationHudChrome.DrawDivider(panel.x, panel.y + 11, 1, 35);
            OperationsLabel(new Rect(panel.x + 10, panel.y + 4, 63, 18), $"位面 {Campaign.CurrentNode.Plane}", 14, FormationHudChrome.WarmGold, true);
            OperationsLabel(new Rect(panel.x + 10, panel.y + 22, 63, 15),
                FormationBattleMaps.DisplayName(Campaign.CurrentBoard), 11, FormationHudChrome.IvoryText);
            var context = new Rect(panel.x + 8, panel.y + 38, 63, 19);
            if (Campaign.RankedDifficulty)
            {
                if (PrintedOperationsButton(context, $"难度 {Campaign.Difficulty:00}"))
                    formationStartPage = FormationStartPage.Brief;
            }
            else if (Campaign.IsPractice)
                OperationsLabel(context, "试玩", 10, FormationHudChrome.TechCyan, true);
            FormationHudChrome.DrawDivider(panel.x + 74, panel.y + 11, 1, 35);
            var nodes = OperationsPlaneNodes;
            float first = FormationRouteNodeRect(nodes[0]).center.x, last = FormationRouteNodeRect(nodes[nodes.Length - 1]).center.x;
            Fill(new Rect(first, 25, last - first, 2), new Color(0.28f, 0.36f, 0.52f, 0.55f));
            if (Campaign.NodeIndex > nodes[0])
                Fill(new Rect(first, 25, FormationRouteNodeRect(Campaign.NodeIndex).center.x - first, 2), FormationHudChrome.TechCyan);
            var nodePill = FormationHudChrome.Pill("route-node-pill", 60, 46, 6f);
            foreach (int index in nodes)
            {
                var node = FormationCampaignRules.Nodes[index];
                var r = FormationRouteNodeRect(index);
                var badge = new Rect(r.center.x - 15, 14, 30, 23);
                bool current = Campaign.NodeIndex == index, selected = formationInspectedNode == index;
                bool passed = index < Campaign.NodeIndex;
                bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
                if (Event.current.type == EventType.Repaint)
                {
                    Color background = current ? (Color)FormationHudChrome.CrimsonTop
                        : passed ? new Color(0.14f, 0.25f, 0.38f, 0.92f)
                        : new Color(0.10f, 0.14f, 0.23f, 0.90f);
                    FormationHudChrome.DrawTinted(badge, nodePill, background);
                    Color border = selected || hover ? (Color)FormationHudChrome.TechCyan
                        : current ? (Color)FormationHudChrome.WarmGold
                        : passed ? new Color(0.41f, 0.79f, 1f, 0.55f)
                        : new Color(0.34f, 0.42f, 0.58f, 0.55f);
                    ApprovedUi.Border(badge, border);
                }
                DrawNodeMark(badge.center, node.Kind, current ? (Color)FormationHudChrome.WarmGoldLight
                    : passed ? (Color)FormationHudChrome.TechCyan : FormationHudChrome.MutedText);
                string label = node.Kind == "战斗战备" ? "战备" : node.Kind;
                OperationsLabel(new Rect(r.x, 38, r.width, 16), label, 12,
                    current ? FormationHudChrome.WarmGoldLight : passed ? FormationHudChrome.MutedText : FormationHudChrome.IvoryText,
                    current, TextAnchor.MiddleCenter);
                OperationsLabel(new Rect(r.x, 53, r.width, 12), node.Id, 10,
                    current ? FormationHudChrome.WarmGold : FormationHudChrome.DimText, current, TextAnchor.MiddleCenter);
                if (current) Fill(new Rect(r.center.x - 13, 70, 26, 2), FormationHudChrome.WarmGold);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) ToggleFormationRouteNode(index);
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

        void DrawNodeMark(Vector2 center, string kind, Color tint)
        {
            if (operationsNodeIcons == null) return;
            int icon = kind switch
            {
                "遭遇" => 1,
                "奖励" => 2,
                "补给" => 3,
                "战斗战备" => 4,
                "首领" => 5,
                _ => 0
            };
            var uv = new Rect(icon % 3 / 3f, (1 - icon / 3) / 2f, 1f / 3, .5f);
            var previous = GUI.color;
            GUI.color = previous * tint;
            GUI.DrawTextureWithTexCoords(new Rect(center.x - 11, center.y - 11, 22, 22), operationsNodeIcons, uv);
            GUI.color = previous;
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
