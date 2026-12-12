using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal static readonly Rect CommanderPrepBadgeRect = new Rect(764, 76, 196, 27);
        static readonly Rect CommanderDockRect = new Rect(348, 630, 536, 78);

        FormationCommanderId selectedStartCommander = FormationCommanderId.None;
        bool commanderStartInitialized;
        bool commanderPrepInspectorOpen;

        // 0 = none, 1 = aiming Q, 2 = aiming E
        int commanderAimSlot;
        int commanderQueuedSlot;
        Vector2 commanderQueuedCell;
        int commanderQueuedActorId = -1;
        Vector2 commanderAimMousePoint;
        Vector2 commanderAimBoardCell;
        bool commanderAimBoardValid;

        internal FormationCommanderId SelectedStartCommander
        {
            get
            {
                if (!commanderStartInitialized)
                {
                    selectedStartCommander = FormationCommanderCatalog.LoadSelectedPreference();
                    commanderStartInitialized = true;
                }
                return selectedStartCommander;
            }
            set
            {
                commanderStartInitialized = true;
                selectedStartCommander = value;
                if (value != FormationCommanderId.None)
                    FormationCommanderCatalog.SaveSelectedPreference(value);
            }
        }

        internal bool CommanderAimingActive =>
            !PvpModeActive && CombatViewActive && !FormationBattleOpeningActive &&
            Model?.HasCommander == true && commanderAimSlot != 0;

        internal float CommanderSimulationTimeScale => CommanderAimingActive ? 0.35f : 1f;

        void ResetCommanderInteractionState()
        {
            commanderAimSlot = 0;
            commanderQueuedSlot = 0;
            commanderQueuedActorId = -1;
            commanderAimBoardValid = false;
            commanderPrepInspectorOpen = false;
        }

        bool CloseCommanderPrepInspector()
        {
            if (!commanderPrepInspectorOpen) return false;
            commanderPrepInspectorOpen = false;
            return true;
        }

        bool CommanderPrepBlocksPoint(Vector2 point)
        {
            if (PvpModeActive || CombatViewActive || Model?.HasCommander != true || MarketVisible || ShopPanelTransitioning)
                return false;
            if (CommanderPrepBadgeRect.Contains(point)) return true;
            if (commanderPrepInspectorOpen && new Rect(692, 108, 340, 268).Contains(point)) return true;
            return false;
        }

        void TickCommanderBattleInput()
        {
            if (PvpModeActive || !CombatViewActive || FormationBattleOpeningActive || Model?.HasCommander != true || formationMenuOpen)
            {
                if (commanderAimSlot != 0) commanderAimSlot = 0;
                return;
            }

            // Flush any cast queued while paused as soon as simulation unpauses
            if (commanderQueuedSlot != 0 && !Model.Paused && Model.Phase == FormationPhase.Fighting)
            {
                int slot = commanderQueuedSlot;
                var cell = commanderQueuedCell;
                int actorId = commanderQueuedActorId;
                commanderQueuedSlot = 0;
                commanderQueuedActorId = -1;
                ExecuteCommanderCast(slot, cell, actorId);
            }

            if (Model.Phase != FormationPhase.Fighting)
            {
                commanderAimSlot = 0;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Q))
                ToggleCommanderAim(1);
            else if (Input.GetKeyDown(KeyCode.E))
                ToggleCommanderAim(2);
            else if (commanderAimSlot != 0 && Input.GetMouseButtonDown(1))
            {
                commanderAimSlot = 0;
                PlayFormationUiSound(FormationUiSound.Cancel);
            }
        }

        internal void ToggleCommanderAim(int slot)
        {
            if (Model == null || !Model.HasCommander || Model.Phase != FormationPhase.Fighting) return;
            if (slot == 1 && !Model.CanCastCommanderQ)
            {
                PlayFormationUiSound(FormationUiSound.Reject);
                return;
            }
            if (slot == 2 && !Model.CanCastCommanderE)
            {
                PlayFormationUiSound(FormationUiSound.Reject);
                return;
            }

            if (commanderAimSlot == slot)
            {
                commanderAimSlot = 0;
                PlayFormationUiSound(FormationUiSound.Cancel);
                return;
            }

            var mode = slot == 1 ? Model.CommanderDef.QTargetMode : Model.CommanderDef.ETargetMode;
            if (mode == FormationCommanderTargetMode.Global)
            {
                CommitOrQueueCommanderCast(slot, new Vector2(FormationBattleModel.Width * 0.65f, FormationBattleModel.Height * 0.5f), -1);
                return;
            }

            commanderAimSlot = slot;
            PlayFormationUiSound(FormationUiSound.Click);
        }

        void CommitOrQueueCommanderCast(int slot, Vector2 cell, int actorId)
        {
            commanderAimSlot = 0;
            if (Model.Paused)
            {
                commanderQueuedSlot = slot;
                commanderQueuedCell = cell;
                commanderQueuedActorId = actorId;
                PlayFormationUiSound(FormationUiSound.Click);
                return;
            }
            ExecuteCommanderCast(slot, cell, actorId);
        }

        void ExecuteCommanderCast(int slot, Vector2 cell, int actorId)
        {
            bool cast = slot == 1
                ? Model.TryCastCommanderQ(cell, actorId)
                : Model.TryCastCommanderE(cell, actorId);
            PlayFormationUiSound(cast ? FormationUiSound.Click : FormationUiSound.Reject);
        }

        bool TryCancelCommanderAim()
        {
            if (commanderAimSlot == 0 && commanderQueuedSlot == 0) return false;
            commanderAimSlot = 0;
            commanderQueuedSlot = 0;
            commanderQueuedActorId = -1;
            return true;
        }

        // ==================== 1. Start Page 「执棋者」 Selection ====================

        void DrawFormationCommanderStartPage()
        {
            FormationPrint.Page();

            if (FormationPrint.Action(new Rect(34, 14, 96, 32), "‹ 返回标题", 13, FormationPrint.Blue))
            {
                formationStartPage = FormationStartPage.Title;
                return;
            }
            if (FormationPrint.Action(new Rect(142, 12, 92, 34), "选择难度", 18, FormationPrint.Muted, true))
            {
                formationStartPage = FormationStartPage.Difficulty;
                return;
            }
            if (FormationPrint.Action(new Rect(248, 12, 92, 34), "属性加点", 18, FormationPrint.Muted, true))
            {
                formationStartPage = FormationStartPage.Training;
                return;
            }
            FormationPrint.Text(new Rect(356, 8, 96, 38), "执棋者", 22, FormationPrint.Red, true);
            if (Event.current.type == EventType.Repaint)
            {
                DrawDecisionLine(new Vector2(356, 48), new Vector2(436, 48), FormationPrint.Red, 3f);
                FormationPrint.RuleLine(34, 50, 1212, 2);
            }
            FormationPrint.Text(new Rect(620, 20, 626, 24),
                "昨日圆车 · 战前手册 ｜ 6 位首发执棋者（位面 I 战术技 → 位面 II 终结技 → 位面 III 强化）",
                12, FormationPrint.Muted, align: TextAnchor.MiddleRight);

            var chosenId = SelectedStartCommander;
            var chosen = FormationCommanderCatalog.Find(chosenId) ?? FormationCommanderCatalog.All[0];

            // Left 2x3 Roster Grid
            const float gridX = 34f, gridY = 66f, cardW = 214f, cardH = 194f, gap = 14f;
            for (int i = 0; i < FormationCommanderCatalog.All.Length; i++)
            {
                var def = FormationCommanderCatalog.All[i];
                int col = i % 2, row = i / 2;
                var rect = new Rect(gridX + col * (cardW + gap), gridY + row * (cardH + gap), cardW, cardH);
                bool selected = def.Id == chosen.Id;
                bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
                TrackFormationUiHover("cmd-card:" + def.Key, rect, GUI.enabled);

                var artRect = new Rect(rect.x, rect.y, rect.width, rect.height - 34f);
                var labelRect = new Rect(rect.x, rect.yMax - 34f, rect.width, 34f);

                if (Event.current.type == EventType.Repaint)
                {
                    Fill(rect, new Color32(241, 229, 206, 255));
                    var cardTex = FormationCommanderArt.Card(def.Id);
                    if (cardTex != null) GUI.DrawTexture(artRect, cardTex, ScaleMode.ScaleAndCrop);
                    Fill(labelRect, selected ? FormationPrint.Red : new Color32(242, 233, 214, 246));
                    ApprovedUi.Border(rect, selected ? FormationPrint.Red : (hover ? FormationPrint.Ink : new Color(0.10f, 0.15f, 0.21f, 0.72f)), selected ? 2.5f : 1.5f);
                    if (selected)
                    {
                        var seal = new Rect(rect.xMax - 52, rect.y + 6, 46, 20);
                        Fill(seal, FormationPrint.Red);
                        ApprovedUi.Border(seal, new Color(1f, 0.96f, 0.90f, 0.85f));
                        StartLabel(seal, "已选定", 11, new Color32(255, 246, 234, 255), 700, TextAnchor.MiddleCenter);
                    }
                }

                FormationPrint.Text(new Rect(labelRect.x + 8, labelRect.y, 126, labelRect.height), def.Name, 14,
                    selected ? new Color32(255, 248, 238, 255) : FormationPrint.Ink, true);
                FormationPrint.Text(new Rect(labelRect.x + 114, labelRect.y, labelRect.width - 122, labelRect.height), def.Source, 10,
                    selected ? new Color32(255, 234, 220, 235) : FormationPrint.Muted, align: TextAnchor.MiddleRight);

                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                {
                    SelectedStartCommander = def.Id;
                    PlayFormationUiSound(FormationUiSound.Click);
                }
            }

            // Right Dossier Panel
            var dossier = new Rect(498, 66, 748, 610);
            var artCol = new Rect(dossier.x, dossier.y, 314, dossier.height);
            var infoCol = new Rect(artCol.xMax + 18, dossier.y + 14, dossier.width - 314 - 36, dossier.height - 28);

            if (Event.current.type == EventType.Repaint)
            {
                Fill(dossier, new Color(0.97f, 0.94f, 0.88f, 0.88f));
                var dosTex = FormationCommanderArt.Dossier(chosen.Id);
                if (dosTex != null) GUI.DrawTexture(artCol, dosTex, ScaleMode.ScaleAndCrop);
                Fill(new Rect(artCol.xMax, artCol.y, 1, artCol.height), new Color(0.10f, 0.15f, 0.21f, 0.32f));
                var artTag = new Rect(artCol.x + 12, artCol.yMax - 34, 178, 22);
                Fill(artTag, new Color(0.06f, 0.09f, 0.14f, 0.90f));
                Fill(new Rect(artTag.x, artTag.y, 3, artTag.height), FormationPrint.Red);
                StartLabel(new Rect(artTag.x + 8, artTag.y, artTag.width - 10, artTag.height),
                    $"执棋者档案 · {chosen.Source}", 11, new Color32(239, 228, 206, 255), 600);
                ApprovedUi.Border(dossier, FormationPrint.Ink, 1.5f);
            }

            // Header
            FormationPrint.Text(new Rect(infoCol.x, infoCol.y, 290, 34), chosen.Name, 26, FormationPrint.Ink, true);
            FormationPrint.Text(new Rect(infoCol.x, infoCol.y + 34, 290, 20), chosen.Role, 12, FormationPrint.Red, true);
            var tierStamp = new Rect(infoCol.xMax - 94, infoCol.y + 4, 94, 26);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(tierStamp, new Color(0.72f, 0.24f, 0.14f, 0.08f));
                ApprovedUi.Border(tierStamp, FormationPrint.Red, 1.5f);
                StartLabel(tierStamp, "I → II → III 阶", 11, FormationPrint.Red, 700, TextAnchor.MiddleCenter);
                FormationPrint.RuleLine(infoCol.x, infoCol.y + 62, infoCol.width, 1.5f);
            }

            // Passive Block
            float y = infoCol.y + 74f;
            DrawDossierSkillCard(new Rect(infoCol.x, y, infoCol.width, 94), null,
                $"固有被动 · {chosen.PassiveTitle}", "位面 I 生效", chosen.PassiveDesc, FormationPrint.Ink, false);
            y += 104f;

            // Tactical Skill [Q]
            DrawDossierSkillCard(new Rect(infoCol.x, y, infoCol.width, 118), FormationCommanderArt.QIcon(chosen.Id),
                $"战术技 [Q] · {chosen.QTitle}", $"耗能 {chosen.QCost:0} ｜ CD {chosen.QCooldown:0}s", chosen.QDesc, FormationPrint.Red, false);
            y += 128f;

            // Ultimate Skill [E]
            DrawDossierSkillCard(new Rect(infoCol.x, y, infoCol.width, 118), FormationCommanderArt.EIcon(chosen.Id),
                $"终结技 [E] · {chosen.ETitle}", $"位面 II 解锁 ｜ 耗能 {chosen.ECost:0}", chosen.EDesc, FormationPrint.Blue, true);
            y += 128f;

            // Tier III Box
            var t3Rect = new Rect(infoCol.x, y, infoCol.width, 54);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(t3Rect, new Color(0.72f, 0.24f, 0.14f, 0.08f));
                ApprovedUi.Border(t3Rect, new Color(0.72f, 0.24f, 0.14f, 0.45f));
            }
            FormationPrint.Text(new Rect(t3Rect.x + 10, t3Rect.y + 6, t3Rect.width - 20, t3Rect.height - 12),
                "★ " + chosen.Tier3Note, 11, new Color32(91, 38, 27, 255), true, TextAnchor.UpperLeft, wrap: true);

            // Footer
            float footY = infoCol.yMax - 48f;
            if (Event.current.type == EventType.Repaint)
                FormationPrint.RuleLine(infoCol.x, footY - 8, infoCol.width);
            string energyInfo = chosen.OverflowCap > 0
                ? $"{chosen.EnergyName}：初始 {chosen.InitialEnergy:0} / 上限 {chosen.MaxEnergy:0}（可溢至 {chosen.MaxEnergy + chosen.OverflowCap:0}）\n自然 +3/秒 · 主技 +2 · 击杀 +4 · 每 18 命中 +5"
                : $"{chosen.EnergyName}：初始 {chosen.InitialEnergy:0} / 上限 {chosen.MaxEnergy:0}\n自然 +3/秒 · 主技 +2 · 击杀守军 +4";
            FormationPrint.Text(new Rect(infoCol.x, footY + 4, infoCol.width - 154, 40), energyInfo, 10, FormationPrint.Muted, wrap: true);

            var confirmBtn = new Rect(infoCol.xMax - 146, footY + 4, 146, 38);
            bool confirmHover = GUI.enabled && confirmBtn.Contains(Event.current.mousePosition);
            TrackFormationUiHover("cmd-confirm", confirmBtn, GUI.enabled);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(confirmBtn, confirmHover ? new Color32(217, 74, 43, 255) : FormationPrint.Red);
                ApprovedUi.Border(confirmBtn, new Color32(127, 36, 18, 255), 1.5f);
                StartLabel(confirmBtn, "确认执棋 · 选难度", 14, new Color32(255, 248, 238, 255), 700, TextAnchor.MiddleCenter);
            }
            if (GUI.Button(confirmBtn, GUIContent.none, GUIStyle.none))
            {
                SelectedStartCommander = chosen.Id;
                PlayFormationUiSound(FormationUiSound.Click);
                formationStartPage = FormationStartPage.Difficulty;
            }
        }

        void DrawDossierSkillCard(Rect rect, Texture2D icon, string title, string badge, string desc, Color barColor, bool darkBadge)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Fill(rect, new Color(1f, 0.99f, 0.96f, 0.86f));
                ApprovedUi.Border(rect, new Color(0.10f, 0.15f, 0.21f, 0.28f));
                Fill(new Rect(rect.x, rect.y, 4, rect.height), barColor);
            }
            float textX = rect.x + 12;
            if (icon != null)
            {
                var iconRect = new Rect(rect.x + 12, rect.y + 10, 44, 44);
                if (Event.current.type == EventType.Repaint)
                {
                    GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
                    ApprovedUi.Border(iconRect, new Color(0.10f, 0.15f, 0.21f, 0.48f));
                }
                textX = iconRect.xMax + 10;
            }
            float textW = rect.xMax - textX - 10;
            float badgeW = darkBadge ? 104f : 86f;
            FormationPrint.Text(new Rect(textX, rect.y + 7, textW - badgeW - 6f, 22), title, 12, FormationPrint.Ink, true);
            var badgeRect = new Rect(rect.xMax - badgeW - 8f, rect.y + 7, badgeW, 20);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(badgeRect, darkBadge ? FormationPrint.Ink : new Color(barColor.r, barColor.g, barColor.b, 0.14f));
                StartLabel(badgeRect, badge, 10, darkBadge ? new Color32(245, 233, 212, 255) : barColor, 650, TextAnchor.MiddleCenter);
            }
            FormationPrint.Text(new Rect(textX, rect.y + 30, textW, rect.height - 36), desc, 11, new Color32(44, 56, 68, 255),
                align: TextAnchor.UpperLeft, wrap: true);
        }

        // ==================== 2. Preparation Header Badge & Inspector ====================

        void DrawFormationCommanderPrepBadge()
        {
            if (PvpModeActive || CombatViewActive || Campaign == null || MarketVisible || ShopPanelTransitioning) return;
            var def = Model?.CommanderDef;
            if (def == null && !Campaign.IsPractice && !Campaign.IsStandaloneBossTrial && Campaign.SynergyTrial == null && !Campaign.IsMapTrial) return;

            var rect = CommanderPrepBadgeRect;
            TrackFormationUiHover("cmd-prep-badge", rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var pill = FormationHudChrome.Pill("cmd-prep-pill", 392, 54, 6f);
                FormationHudChrome.DrawTinted(rect, pill, commanderPrepInspectorOpen
                    ? new Color(0.20f, 0.34f, 0.54f, 0.94f)
                    : hover ? new Color(0.16f, 0.24f, 0.40f, 0.92f) : new Color(0.09f, 0.14f, 0.24f, 0.88f));
                ApprovedUi.Border(rect, commanderPrepInspectorOpen || hover ? (Color)FormationHudChrome.WarmGold : new Color(0.45f, 0.56f, 0.72f, 0.55f));
                if (def != null)
                {
                    var hudTex = FormationCommanderArt.Hud(def.Id);
                    if (hudTex != null) GUI.DrawTexture(new Rect(rect.x + 4, rect.y + 2, 23, 23), hudTex, ScaleMode.ScaleAndCrop);
                    ApprovedUi.Border(new Rect(rect.x + 4, rect.y + 2, 23, 23), FormationHudChrome.WarmGold);
                }
            }
            string tierText = Model.CommanderTier switch { 1 => "I阶", 2 => "II阶", 3 => "III阶", _ => "关" };
            string label = def != null ? $"执棋 · {def.Name} [{tierText}]" : "执棋者 · 已关闭";
            OperationsLabel(new Rect(rect.x + (def != null ? 32 : 10), rect.y, rect.width - (def != null ? 36 : 16), rect.height),
                label, 11, FormationHudChrome.IvoryText, true);
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                commanderPrepInspectorOpen = !commanderPrepInspectorOpen;
                PlayFormationUiSound(FormationUiSound.Click);
            }

            if (!commanderPrepInspectorOpen) return;
            DrawCommanderPrepInspectorPanel();
        }

        void DrawCommanderPrepInspectorPanel()
        {
            bool canSwitch = Campaign.IsPractice || Campaign.IsStandaloneBossTrial || Campaign.SynergyTrial != null || Campaign.IsMapTrial;
            var panel = new Rect(692, 108, 344, canSwitch ? 316 : 254);
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("cmd-prep-inspector", 344, (int)panel.height, 6f, 14f, 6f, 14f);
                FormationHudChrome.DrawTinted(panel, bezel, Color.white);
            }
            var def = Model?.CommanderDef;
            if (def != null)
            {
                var hudTex = FormationCommanderArt.Hud(def.Id);
                if (hudTex != null && Event.current.type == EventType.Repaint)
                {
                    GUI.DrawTexture(new Rect(panel.x + 12, panel.y + 12, 48, 48), hudTex, ScaleMode.ScaleAndCrop);
                    ApprovedUi.Border(new Rect(panel.x + 12, panel.y + 12, 48, 48), FormationHudChrome.WarmGold);
                }
                OperationsLabel(new Rect(panel.x + 68, panel.y + 12, 190, 22), $"{def.Name}（{Model.CommanderTier} 阶）", 15, FormationHudChrome.IvoryText, true);
                OperationsLabel(new Rect(panel.x + 68, panel.y + 34, 240, 18), def.Role, 11, FormationHudChrome.WarmGold);

                var wrapStyle = approvedShop.LoopText(11, TextAnchor.UpperLeft, FormationHudChrome.IvoryText);
                wrapStyle.wordWrap = true;
                GUI.Label(new Rect(panel.x + 12, panel.y + 68, panel.width - 24, 48), $"被动·{def.PassiveTitle}：{def.PassiveDesc}", wrapStyle);
                GUI.Label(new Rect(panel.x + 12, panel.y + 120, panel.width - 24, 56), $"[Q] {def.QTitle}（耗{def.QCost:0}）：{def.QDesc}", wrapStyle);
                string eLock = Model.CommanderUltimateUnlocked ? $"耗{def.ECost:0}" : "位面 II 解锁";
                GUI.Label(new Rect(panel.x + 12, panel.y + 180, panel.width - 24, 58), $"[E] {def.ETitle}（{eLock}）：{def.EDesc}", wrapStyle);
            }
            else
            {
                OperationsLabel(new Rect(panel.x + 14, panel.y + 18, panel.width - 28, 28), "当前试玩已关闭执棋者（纯基准对比）", 13, FormationHudChrome.DimText, true);
            }

            if (canSwitch)
            {
                OperationsLabel(new Rect(panel.x + 12, panel.y + 244, 200, 18), "试玩快捷切换执棋者：", 11, FormationHudChrome.WarmGold, true);
                float bx = panel.x + 12, by = panel.y + 266;
                for (int i = 0; i < FormationCommanderCatalog.All.Length; i++)
                {
                    var item = FormationCommanderCatalog.All[i];
                    var btn = new Rect(bx + (i % 4) * 80, by + (i / 4) * 24, 76, 21);
                    if (Button(btn, item.Name.Length > 4 ? item.Name.Substring(0, 4) : item.Name, true, def?.Id == item.Id))
                    {
                        Campaign.SetCommander(item.Id);
                        SelectedStartCommander = item.Id;
                        PlayFormationUiSound(FormationUiSound.Click);
                    }
                }
                var offBtn = new Rect(bx + 2 * 80, by + 24, 156, 21);
                if (Button(offBtn, "关闭执棋者（纯测伤）", true, def == null))
                {
                    Campaign.SetCommander(FormationCommanderId.None);
                    PlayFormationUiSound(FormationUiSound.Click);
                }
            }
        }

        // ==================== 3. Pure-Screen Battle HUD + Aiming + Cut-in ====================

        void DrawFormationCommanderCombatHud()
        {
            if (PvpModeActive || !CombatViewActive || FormationBattleOpeningActive || Model?.HasCommander != true) return;
            var def = Model.CommanderDef;

            if (commanderAimSlot == 1 && !Model.CanCastCommanderQ) commanderAimSlot = 0;
            if (commanderAimSlot == 2 && !Model.CanCastCommanderE) commanderAimSlot = 0;

            // Aiming overlay & pointer targeting
            if (commanderAimSlot != 0)
            {
                DrawCommanderAimOverlay(def);
                HandleCommanderAimPointer(def);
            }

            // Haimao maintenance top banner
            if (Model.CommanderCountdownFrozen)
            {
                var banner = new Rect(378, 56, 524, 34);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(banner, new Color(0.68f, 0.18f, 0.14f, 0.94f));
                    ApprovedUi.Border(banner, FormationHudChrome.WarmGold, 1.5f);
                }
                GUI.Label(banner, $"[系统公告] 正在停服热更（{Model.CommanderMaintenanceRemaining:0.0}s） · 关卡倒计时暂停",
                    approvedShop.LoopText(13, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 700));
            }

            // Bottom-left combat notices (Haimao hotfix logs / SW999 box reveals / Theresia triggers)
            if (Model.CommanderNotices.Count > 0)
            {
                float ny = 602f - Model.CommanderNotices.Count * 24f;
                foreach (var n in Model.CommanderNotices)
                {
                    var nr = new Rect(16, ny, 318, 22);
                    if (Event.current.type == EventType.Repaint)
                    {
                        Fill(nr, new Color(0.06f, 0.09f, 0.15f, 0.86f));
                        Fill(new Rect(nr.x, nr.y, 3, nr.height), n.Color);
                    }
                    GUI.Label(new Rect(nr.x + 8, nr.y, nr.width - 12, nr.height), n.Text,
                        approvedShop.LoopText(11, TextAnchor.MiddleLeft, FormationHudChrome.IvoryText, 600));
                    ny += 24f;
                }
            }

            // Bottom Dock (536x78)
            var dock = CommanderDockRect;
            if (Event.current.type == EventType.Repaint)
            {
                var bezel = FormationHudChrome.NavyConsoleBezel("cmd-dock-bezel", 536, 78, 6f, 14f, 6f, 14f, goldCorners: true);
                FormationHudChrome.DrawTinted(dock, bezel, Color.white);
                Fill(new Rect(dock.x + 1, dock.y + 6, 3, dock.height - 12), def.AccentColor);
            }

            // Portrait + Tier Seal
            var portRect = new Rect(dock.x + 10, dock.y + 7, 64, 64);
            if (Event.current.type == EventType.Repaint)
            {
                var hudTex = FormationCommanderArt.Hud(def.Id);
                if (hudTex != null) GUI.DrawTexture(portRect, hudTex, ScaleMode.ScaleAndCrop);
                ApprovedUi.Border(portRect, FormationHudChrome.WarmGold, 1.5f);

                var seal = new Rect(portRect.x - 4, portRect.y - 4, 21, 21);
                Fill(seal, FormationHudChrome.CrimsonTop);
                ApprovedUi.Border(seal, FormationHudChrome.WarmGold);
                GUI.Label(seal, Model.CommanderTier >= 3 ? "III" : Model.CommanderTier == 2 ? "II" : "I",
                    approvedShop.LoopText(10, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 700));
            }

            // Center energy bar & info
            float colX = portRect.xMax + 12f;
            float colW = 304f;
            GUI.Label(new Rect(colX, dock.y + 8, 136, 22), def.Name,
                approvedShop.LoopText(15, TextAnchor.MiddleLeft, FormationHudChrome.IvoryText, 700));

            string energyText = def.OverflowCap > 0 && Model.CommanderOverflow >= 1f
                ? $"{def.EnergyName} {Model.CommanderEnergy:0} (+{Model.CommanderOverflow:0} 溢出)"
                : $"{def.EnergyName} {Model.CommanderEnergy:0} / {def.MaxEnergy:0}";
            Color energyCol = Model.CommanderOverflow >= 1f ? new Color32(213, 184, 255, 255) : (Color)FormationHudChrome.TechCyan;
            GUI.Label(new Rect(colX + 126, dock.y + 9, colW - 126, 20), energyText,
                approvedShop.LoopText(12, TextAnchor.MiddleRight, energyCol, 700));

            // Segmented energy bar
            var track = new Rect(colX, dock.y + 34, colW, 12);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(track, new Color(0.03f, 0.05f, 0.09f, 0.90f));
                ApprovedUi.Border(track, new Color(0.53f, 0.64f, 0.77f, 0.35f));
                int segs = Math.Max(5, def.EnergySegments);
                float segGap = 3f;
                float segW = (track.width - 4f - (segs - 1) * segGap) / segs;
                float perSeg = def.MaxEnergy / segs;
                for (int i = 0; i < segs; i++)
                {
                    var sr = new Rect(track.x + 2f + i * (segW + segGap), track.y + 2f, segW, track.height - 4f);
                    Fill(sr, new Color(1f, 1f, 1f, 0.08f));
                    float fill = Mathf.Clamp01((Model.CommanderEnergy - i * perSeg) / perSeg);
                    if (fill > 0f)
                    {
                        Color c = Model.CommanderOverflow >= 1f
                            ? Color.Lerp(new Color32(152, 106, 255, 255), new Color32(84, 224, 255, 255), (float)i / segs)
                            : (i >= segs * 0.6f ? new Color32(235, 118, 62, 255) : (Color)FormationHudChrome.TechCyan);
                        Fill(new Rect(sr.x, sr.y, sr.width * fill, sr.height), c);
                    }
                }
            }

            string hint = commanderQueuedSlot != 0
                ? $"已预瞄 [{(commanderQueuedSlot == 1 ? "Q" : "E")}] · 解除暂停立即释放"
                : $"被动 · {def.PassiveTitle}";
            GUI.Label(new Rect(colX, dock.y + 50, colW, 18), hint,
                approvedShop.LoopText(10, TextAnchor.MiddleLeft, commanderQueuedSlot != 0 ? FormationHudChrome.WarmGold : FormationHudChrome.DimText, 500));

            // Q and E Skill Buttons
            var qRect = new Rect(dock.xMax - 134, dock.y + 9, 60, 60);
            var eRect = new Rect(dock.xMax - 68, dock.y + 9, 60, 60);
            DrawCommanderSkillButton(qRect, 1, "Q", FormationCommanderArt.QIcon(def.Id), def.QTitle, def.QCost, Model.CommanderQRemaining, Model.CanCastCommanderQ, true);
            DrawCommanderSkillButton(eRect, 2, "E", FormationCommanderArt.EIcon(def.Id), def.ETitle, def.ECost, Model.CommanderERemaining, Model.CanCastCommanderE, Model.CommanderUltimateUnlocked);

            // 0.55s Non-Blocking Side Cut-in Banner
            DrawFormationCommanderCutin(def);
        }

        void DrawCommanderSkillButton(Rect rect, int slot, string key, Texture2D icon, string title, float cost, double cdRem, bool ready, bool unlocked)
        {
            bool aimingThis = commanderAimSlot == slot;
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            TrackFormationUiHover("cmd-skill-" + key, rect, GUI.enabled && unlocked);

            if (Event.current.type == EventType.Repaint)
            {
                Fill(rect, new Color(0.06f, 0.09f, 0.15f, 0.96f));
                if (icon != null)
                {
                    var prev = GUI.color;
                    GUI.color = unlocked ? (ready ? Color.white : new Color(0.58f, 0.62f, 0.68f, 0.85f)) : new Color(0.32f, 0.35f, 0.42f, 0.72f);
                    GUI.DrawTexture(new Rect(rect.x + 3, rect.y + 3, rect.width - 6, rect.height - 6), icon, ScaleMode.ScaleToFit);
                    GUI.color = prev;
                }

                Color border = aimingThis ? (Color)FormationHudChrome.CrimsonAccent
                    : ready ? (hover ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.TechCyan)
                    : new Color(0.42f, 0.50f, 0.62f, 0.50f);
                ApprovedUi.Border(rect, border, aimingThis ? 2.5f : 1.5f);

                // Hotkey badge
                var kr = new Rect(rect.x - 3, rect.y - 4, 18, 16);
                Fill(kr, aimingThis ? FormationHudChrome.CrimsonTop : new Color(0.05f, 0.08f, 0.13f, 0.96f));
                ApprovedUi.Border(kr, aimingThis ? Color.white : (Color)FormationHudChrome.WarmGold);
                GUI.Label(kr, key, approvedShop.LoopText(10, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 700));

                // Cost / CD / Lock strip
                var cr = new Rect(rect.x + 1, rect.yMax - 15, rect.width - 2, 14);
                Fill(cr, new Color(0.03f, 0.05f, 0.09f, 0.90f));
                string footer = !unlocked ? "位面II" : cdRem > 0.05 ? $"{cdRem:0.0}s" : $"{cost:0}";
                Color fc = !unlocked ? FormationHudChrome.DimText : cdRem > 0.05 ? FormationHudChrome.WarmGold : (ready ? FormationHudChrome.TechCyan : FormationHudChrome.DimText);
                GUI.Label(cr, footer, approvedShop.LoopText(10, TextAnchor.MiddleCenter, fc, 700));

                if (hover || aimingThis)
                {
                    var tip = new Rect(rect.center.x - 108, rect.y - 26, 216, 22);
                    Fill(tip, new Color(0.05f, 0.08f, 0.13f, 0.95f));
                    ApprovedUi.Border(tip, FormationHudChrome.WarmGold);
                    string tipText = unlocked ? $"[{key}] {title}（耗 {cost:0}）" : $"[{key}] {title}（位面 II 解锁）";
                    GUI.Label(tip, tipText, approvedShop.LoopText(11, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 600));
                }
            }

            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                ToggleCommanderAim(slot);
        }

        void DrawCommanderAimOverlay(FormationCommanderDefinition def)
        {
            if (Event.current.type == EventType.Repaint)
            {
                // Subtle tactical vignette edges
                Fill(new Rect(0, 0, 1280, 720), new Color(0.03f, 0.06f, 0.11f, 0.16f));

                var pill = new Rect(336, 14, 552, 30);
                Fill(pill, new Color(0.05f, 0.09f, 0.14f, 0.94f));
                ApprovedUi.Border(pill, FormationHudChrome.TechCyan, 1.5f);
                Fill(new Rect(pill.x, pill.y, 3, pill.height), FormationHudChrome.CrimsonAccent);
                string prompt = commanderAimSlot == 1 ? def.QAimPrompt : def.EAimPrompt;
                string stateTag = Model.Paused ? "暂停预瞄" : "战术慢放 · 0.35x";
                GUI.Label(pill, $"{stateTag} ｜ {prompt} ｜ 左键施放 · 右键/Esc 取消",
                    approvedShop.LoopText(11, TextAnchor.MiddleCenter, FormationHudChrome.IvoryText, 700));
            }

            // Allow clicking reviving ally cards in top-left respawn list for Theresia [Q]
            var mode = commanderAimSlot == 1 ? def.QTargetMode : def.ETargetMode;
            if (mode == FormationCommanderTargetMode.AllyOrReviving)
            {
                int row = 0;
                foreach (var unit in Model.Units)
                {
                    if (!unit.Enabled || unit.Alive || unit.RespawnRemaining <= 0) continue;
                    var panel = new Rect(16, 84 + row * 34, 210, 31);
                    if (Event.current.type == EventType.Repaint)
                        ApprovedUi.Border(panel, FormationHudChrome.TechCyan, 2f);
                    if (GUI.Button(panel, GUIContent.none, GUIStyle.none))
                        CommitOrQueueCommanderCast(commanderAimSlot, unit.SpawnCenter, unit.Id);
                    row++;
                }
            }
        }

        void HandleCommanderAimPointer(FormationCommanderDefinition def)
        {
            var e = Event.current;
            if (e == null) return;
            commanderAimMousePoint = e.mousePosition;
            commanderAimBoardValid = TryCommanderBoardCell(commanderAimMousePoint, out commanderAimBoardCell);

            if (e.type == EventType.MouseDown && e.button == 1)
            {
                commanderAimSlot = 0;
                PlayFormationUiSound(FormationUiSound.Cancel);
                e.Use();
                return;
            }

            if (e.type == EventType.MouseDown && e.button == 0)
            {
                // Let clicks on the dock itself toggle/switch skills instead of firing onto the ground under the dock
                if (CommanderDockRect.Contains(commanderAimMousePoint)) return;
                if (commanderAimMousePoint.y < 60f) return;

                if (commanderAimBoardValid)
                {
                    var mode = commanderAimSlot == 1 ? def.QTargetMode : def.ETargetMode;
                    int actorId = PickCommanderActorAtPoint(commanderAimMousePoint, commanderAimBoardCell, mode);
                    CommitOrQueueCommanderCast(commanderAimSlot, commanderAimBoardCell, actorId);
                    e.Use();
                }
            }
        }

        bool TryCommanderBoardCell(Vector2 uiPoint, out Vector2 boardCell)
        {
            boardCell = default;
            if (battleCamera == null) return false;
            var screen = TacticalViewport.Current.ToScreen(uiPoint);
            var ray = battleCamera.ScreenPointToRay(screen);
            var plane = new Plane(Vector3.up, new Vector3(0, .12f, 0));
            if (!plane.Raycast(ray, out float distance)) return false;
            var p = ray.GetPoint(distance);
            float cx = p.x + (FormationBattleModel.Width - 1) * 0.5f;
            float cy = p.z + (FormationBattleModel.Height - 1) * 0.5f;
            boardCell = new Vector2(Mathf.Clamp(cx, 0f, FormationBattleModel.Width - 1), Mathf.Clamp(cy, 0f, FormationBattleModel.Height - 1));
            return cx >= -1.5f && cx <= FormationBattleModel.Width + 0.5f && cy >= -1.5f && cy <= FormationBattleModel.Height + 0.5f;
        }

        int PickCommanderActorAtPoint(Vector2 uiPoint, Vector2 cell, FormationCommanderTargetMode mode)
        {
            bool allowAlly = mode is FormationCommanderTargetMode.AllyUnit or FormationCommanderTargetMode.AllyOrReviving or FormationCommanderTargetMode.DualUnit;
            bool allowDef = mode is FormationCommanderTargetMode.DefenderTarget or FormationCommanderTargetMode.DualUnit;
            int bestId = -1;
            float bestDist = 1.9f;

            if (allowAlly)
            {
                foreach (var u in Model.Units)
                {
                    if (!u.Enabled || (!u.Alive && (mode != FormationCommanderTargetMode.AllyOrReviving || u.RespawnRemaining <= 0))) continue;
                    float d = Vector2.Distance(u.Alive ? u.Position : u.SpawnCenter, cell);
                    if (d < bestDist) { bestDist = d; bestId = u.Id; }
                }
            }
            if (allowDef)
            {
                foreach (var d in Model.Defenders)
                {
                    if (!d.Alive) continue;
                    float dist = Vector2.Distance(d.Position, cell);
                    if (dist < bestDist) { bestDist = dist; bestId = d.Id; }
                }
            }
            return bestId;
        }

        void DrawFormationCommanderCutin(FormationCommanderDefinition def)
        {
            if (Event.current.type != EventType.Repaint) return;
            double age = Model.Clock - Model.CommanderLastCutinAt;
            const double totalDuration = 1.25;
            if (age < 0 || age > totalDuration) return;

            float slideT = Mathf.Clamp01((float)(age / 0.18));
            float fadeOut = age > 0.85 ? Mathf.Clamp01((float)((totalDuration - age) / 0.40)) : 1f;
            float ease = 1f - Mathf.Pow(1f - slideT, 3f);
            float offsetX = (1f - ease) * -90f;

            var prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, fadeOut);

            var strip = new Rect(offsetX, 240, 1280, 132);
            Fill(strip, new Color(0.05f, 0.08f, 0.14f, 0.90f));
            Fill(new Rect(strip.x, strip.y, strip.width, 3), def.AccentColor);
            Fill(new Rect(strip.x, strip.yMax - 3, strip.width, 3), FormationHudChrome.WarmGold);

            var artFrame = new Rect(strip.x + 44, strip.y + 6, 368, 120);
            var ciTex = FormationCommanderArt.Cutin(def.Id);
            if (ciTex != null) GUI.DrawTexture(artFrame, ciTex, ScaleMode.ScaleAndCrop);
            ApprovedUi.Border(artFrame, FormationHudChrome.WarmGold, 2f);

            float tx = artFrame.xMax + 26f;
            GUI.Label(new Rect(tx, strip.y + 18, 520, 20),
                $"{def.Name} · {def.Source} · {(Model.CommanderTier >= 3 ? "III" : "II")} 阶终结技",
                approvedShop.LoopText(12, TextAnchor.MiddleLeft, FormationHudChrome.WarmGold, 700));
            GUI.Label(new Rect(tx, strip.y + 42, 520, 42), Model.CommanderLastCutinTitle,
                approvedShop.LoopText(30, TextAnchor.MiddleLeft, FormationHudChrome.IvoryText, 700));
            GUI.Label(new Rect(tx, strip.y + 88, 520, 24), Model.CommanderLastCutinQuote,
                approvedShop.LoopText(13, TextAnchor.MiddleLeft, new Color32(205, 219, 235, 255), 500));

            var seal = new Rect(strip.xMax - 418, strip.y + 44, 138, 40);
            Fill(seal, new Color(0.72f, 0.20f, 0.13f, 0.94f));
            ApprovedUi.Border(seal, FormationHudChrome.WarmGold, 2f);
            GUI.Label(seal, Model.CommanderLastCutinSeal,
                approvedShop.LoopText(16, TextAnchor.MiddleCenter, new Color32(255, 247, 234, 255), 700));

            GUI.color = prevColor;
        }
    }
}
