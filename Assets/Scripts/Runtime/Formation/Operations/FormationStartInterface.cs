using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Color StartBackground = new Color32(24, 32, 37, 255);
        static readonly Color StartSurface = new Color32(34, 46, 53, 255);
        static readonly Color StartLine = new Color32(72, 88, 93, 255);
        static readonly Color StartInk = new Color32(237, 236, 224, 255);
        static readonly Color StartMuted = new Color32(168, 182, 180, 255);
        static readonly Color StartGold = new Color32(223, 190, 126, 255);
        static readonly string[] StartStrengthNames = { "", "Ⅰ", "Ⅱ", "Ⅲ", "Ⅳ", "Ⅴ" };
        static readonly Dictionary<(int, Color32, int, TextAnchor, bool), GUIStyle> StartLabelStyles = new();

        enum FormationStartPage { Closed, Title, Difficulty, Training, Commander, Brief, LineupGuides, Compendium, Achievements, MatchHistory, PvpLobby }

        FormationDifficultyProgress formationProgress;
        FormationAchievementArchive formationAchievementArchive;
        FormationStartPage formationStartPage;
        bool confirmingTitleExit;

        internal bool FormationStartOverlayVisible => formationStartPage != FormationStartPage.Closed;
        bool CanContinueFormation => Ready && Session != null && Campaign?.IsPvpMode != true && Campaign?.Finished != true;
        FormationDifficultyProgress FormationProgress => formationProgress ??= FormationDifficultyProgress.Load();
        internal FormationAchievementArchive AchievementArchive =>
            formationAchievementArchive ??= FormationAchievementArchive.Load(FormationProgress);

        internal void OpenFormationStart(int? suggestedDifficulty = null)
        {
            CaptureFormationDiscoveryBeforeLeavingPreparation();
            CloseFormationMenu();
            CancelFormationDrag();
            CancelFormationDifficultyPointer();
            formationDifficultyRail.Select(suggestedDifficulty ?? FormationProgress.HighestUnlocked);
            confirmingTitleExit = false;
            formationStartPage = FormationStartPage.Title;
        }

        internal bool LaunchFormationDifficulty(int difficulty)
        {
            if (!FormationProgress.CanPlay(difficulty)) return false;

            CancelFormationDifficultyPointer();
            int newSeed = Guid.NewGuid().GetHashCode();
            var formalSession = FormationShopSession.StartChallenge(newSeed, FormationProgress, difficulty);
            formalSession.Run?.SetCommander(SelectedStartCommander);
            formalSession.Run?.AttachAchievementArchive(AchievementArchive);
            RememberFormationAchievementGuide(formalSession.Run);
            ResetFormationAchievementNotice();
            SetNewFormationSession(formalSession, fullCampaign: true);
            formationStartPage = Campaign.DifficultyTags.Count > 0
                ? FormationStartPage.Brief : FormationStartPage.Closed;
            return true;
        }

        void TickFormationStartInput()
        {
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool cancel = Input.GetKeyDown(KeyCode.Escape);
            switch (formationStartPage)
            {
                case FormationStartPage.Title:
                    if (confirmingTitleExit)
                    {
                        if (cancel) confirmingTitleExit = false;
                        else if (confirm) Application.Quit();
                        break;
                    }
                    if (confirm) formationStartPage = FormationStartPage.Difficulty;
                    else if (cancel && CanContinueFormation) formationStartPage = FormationStartPage.Closed;
                    break;
                case FormationStartPage.LineupGuides:
                    if (cancel) BackFromFormationLineupGuide();
                    break;
                case FormationStartPage.Compendium:
                    if (cancel) CloseFormationCompendium();
                    break;
                case FormationStartPage.Achievements:
                    if (cancel) CloseFormationAchievements();
                    break;
                case FormationStartPage.MatchHistory:
                    if (cancel) CloseFormationMatchHistory();
                    break;
                case FormationStartPage.PvpLobby:
                    if (cancel) CloseFormationPvpLobby(true);
                    break;
                case FormationStartPage.Training:
                    TickFormationHandbookTrainingInput();
                    break;
                case FormationStartPage.Commander:
                    if (cancel) formationStartPage = FormationStartPage.Title;
                    else if (confirm) formationStartPage = FormationStartPage.Difficulty;
                    break;
                case FormationStartPage.Difficulty:
                    if (cancel)
                    {
                        CancelFormationDifficultyPointer();
                        formationStartPage = FormationStartPage.Title;
                        break;
                    }

                    int previousTier = formationDifficultyRail.SelectedTier;
                    formationDifficultyRail.Tick(Time.unscaledDeltaTime);
                    int step = Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.RightArrow) ? 1 :
                        Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : 0;
                    if (step != 0)
                    {
                        CancelFormationDifficultyPointer();
                        formationDifficultyRail.Select(formationDifficultyRail.SelectedTier + step);
                    }
                    PlayFormationDifficultyTick(previousTier);
                    if (confirm) LaunchFormationDifficulty(formationDifficultyRail.SelectedTier);
                    break;
                case FormationStartPage.Brief:
                    if (confirm || cancel) formationStartPage = FormationStartPage.Closed;
                    break;
            }
        }

        static string FormationDifficultyMultipliers(FormationDifficultyLevel difficulty) =>
            FormattableString.Invariant($"生命 ×{difficulty.HealthMultiplier:0.00}     攻击 ×{difficulty.AttackMultiplier:0.00}");

        static void StartLabel(Rect rect, string text, int size, Color color, int weight = 400,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            var key = (size, (Color32)color, weight, alignment, wrap);
            if (!StartLabelStyles.TryGetValue(key, out var style))
            {
                style = ApprovedUi.Text(null, size, alignment, color, weight);
                style.wordWrap = wrap;
                style.clipping = TextClipping.Clip;
                StartLabelStyles.Add(key, style);
            }
            GUI.Label(rect, text, style);
        }

        bool StartButton(Rect rect, string text, bool available = true, bool accent = false)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && available;
            TrackFormationUiHover(rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            var surface = accent && available ? StartGold : StartSurface;
            if (hover) surface = Color.Lerp(surface, StartInk, .12f);
            Fill(rect, surface);
            ApprovedUi.Border(rect, accent && available ? StartGold : StartLine);
            StartLabel(rect, text, 17, !available ? StartMuted :
                accent ? StartBackground : StartInk, 650, TextAnchor.MiddleCenter);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (pressed) PlayFormationPrintActionSound(text);
            GUI.enabled = enabled;
            return pressed;
        }

        void DrawFormationStartOverlay()
        {
            switch (formationStartPage)
            {
                case FormationStartPage.Title:
                    DrawFormationTitle();
                    return;
                case FormationStartPage.LineupGuides:
                    DrawFormationLineupGuide(outsideRun: true);
                    return;
                case FormationStartPage.Compendium:
                    DrawFormationCompendium();
                    return;
                case FormationStartPage.Achievements:
                    DrawFormationAchievements();
                    return;
                case FormationStartPage.MatchHistory:
                    DrawFormationMatchHistory();
                    return;
                case FormationStartPage.PvpLobby:
                    DrawFormationPvpLobby();
                    return;
                case FormationStartPage.Commander:
                    DrawFormationCommanderStartPage();
                    return;
                case FormationStartPage.Brief:
                    DrawFormationDifficultyBrief();
                    return;
            }

            DrawFormationStartConsole();
        }

        void DrawFormationTitle()
        {
            FormationPrint.Image(BattleRect, "cover", ScaleMode.ScaleAndCrop);
            FormationPrint.Image(new Rect(47, 83, 356, 117), "title-ink");
            FormationPrint.Text(new Rect(54, 204, 348, 20), "Y E S T E R D A Y   C O N V O Y", 12, FormationPrint.Ink, true);

            if (confirmingTitleExit)
            {
                var panel = new Rect(67, 245, 310, 150);
                Fill(panel, FormationPrint.Paper);
                FormationPrint.RuleLine(panel.x, panel.y, panel.width, 2);
                FormationPrint.Text(new Rect(85, 258, 256, 50), "退出游戏？", 30, FormationPrint.Ink, true);
                if (FormationPrint.Action(new Rect(85, 330, 100, 42), "返回", 19, FormationPrint.Blue)) confirmingTitleExit = false;
                if (FormationPrint.Action(new Rect(220, 330, 144, 42), "确认退出", 19, FormationPrint.Red)) Application.Quit();
                return;
            }

            if (FormationPrint.Action(new Rect(55, 15, 95, 36), "‹ 退出游戏", 15, FormationPrint.Ink))
                confirmingTitleExit = true;

            if (FormationPrint.Action(new Rect(172, 15, 125, 36), "新手教程  ›", 17, FormationPrint.Red))
            { BeginFirstBattleTutorial(); return; }

            if (TitleEntry(new Rect(52, 240, 242, 87), "ink-start", "开始游戏",
                $"已开放难度  {FormationProgress.HighestUnlocked} / {FormationDifficulty.MaxLevel}", true))
                formationStartPage = FormationStartPage.Difficulty;

            int points = FormationProgress.AvailablePoints;
            if (TitleEntry(new Rect(73, 333, 235, 49), "ink-training", "属性加点",
                points > 0 ? $"{points} 点可分配" : "查看训练与专项"))
                formationStartPage = FormationStartPage.Training;

            if (TitleEntry(FormationTitleGuideButtonRect, "ink-guide", "阵容攻略", "成员与配装"))
                OpenFormationLineupGuide(outsideRun: true);

            if (TitleEntry(FormationTitleCompendiumButtonRect, "ink-guide", "图鉴", "角色、羁绊与装备"))
                OpenFormationCompendium();

            if (TitleEntry(FormationTitleAchievementButtonRect, "battle-order-seal", "成就",
                $"已获得 {AchievementArchive.Count} / {FormationAchievements.All.Count} 枚印章"))
                OpenFormationAchievements();

            if (TitleEntry(FormationTitleMatchHistoryButtonRect, "ink-guide", "对局记录",
                MatchHistoryArchive.Count > 0
                    ? $"已记录 {MatchHistoryArchive.Count} 局 · 通关 {MatchHistoryArchive.VictoryCount} 局"
                    : "阵容、配装与输出排行榜"))
                OpenFormationMatchHistory();

            if (TitleEntry(FormationTitlePvpButtonRect, "ink-start", "双人对战", "局域网联机 · AI 演练"))
                OpenFormationPvpLobby();

            if (CanContinueFormation && FormationPrint.Action(new Rect(55, 652, 132, 40), "继续本局  ›", 19, FormationPrint.Blue))
                formationStartPage = FormationStartPage.Closed;
        }

        bool TitleEntry(Rect row, string stamp, string label, string note, bool primary = false)
        {
            TrackFormationUiHover("title:" + label, row, GUI.enabled);
            bool hover = row.Contains(Event.current.mousePosition);
            float size = primary ? 81 : 43;
            float textX = row.x + (primary ? 96 : 58);
            FormationPrint.Image(new Rect(row.x + 2, row.center.y - size / 2 - (hover ? 2 : 0), size, size), stamp);
            FormationPrint.Text(new Rect(textX, row.y + (primary ? 7 : 0), row.xMax - textX, primary ? 46 : 30),
                label, primary ? 33 : 23, hover ? FormationPrint.Red : FormationPrint.Ink, true);
            FormationPrint.Text(new Rect(textX, row.y + (primary ? 52 : 29), row.xMax - textX, 19),
                note, 13, FormationPrint.Ink);
            bool pressed = GUI.Button(row, GUIContent.none, GUIStyle.none);
            if (pressed) PlayFormationUiSound(FormationUiSound.Click);
            return pressed;
        }

        void DrawFormationDifficultyBrief()
        {
            FormationPrint.Page();
            var rules = FormationDifficulty.Get(Campaign.Difficulty);
            FormationPrint.Text(new Rect(75, 45, 1110, 67), $"难度 {rules.Level:00}  ·  作战环境", 43, FormationPrint.Ink, true);
            FormationPrint.Text(new Rect(77, 123, 1100, 38), FormationDifficultyMultipliers(rules), 23, FormationPrint.Blue);
            FormationPrint.RuleLine(75, 180, 1130, 2);
            if (Campaign.DifficultyTags.Count == 0)
                FormationPrint.Text(new Rect(77, 217, 850, 48), "本局无负面标签", 23, FormationPrint.Muted);
            for (int i = 0; i < Campaign.DifficultyTags.Count; ++i)
            {
                var tag = Campaign.DifficultyTags[i];
                float y = 207 + i * 67;
                FormationPrint.Text(new Rect(78, y, 245, 51), tag.Name, 24, FormationPrint.Red, true);
                FormationPrint.Text(new Rect(330, y, 847, 51), tag.Effect, 20, FormationPrint.Ink, wrap: true);
                FormationPrint.RuleLine(75, y + 56, 1130);
            }
            if (FormationPrint.Action(new Rect(991, 606, 212, 61), Ready && !FormationBoardUnfoldActive ? "返回  ›" : "进入整备  ›",
                26, FormationPrint.Red, align: TextAnchor.MiddleRight))
                formationStartPage = FormationStartPage.Closed;
        }
    }
}
