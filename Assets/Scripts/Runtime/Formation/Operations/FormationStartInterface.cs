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

        enum FormationStartPage { Closed, Title, Difficulty, Training, Brief, LineupGuides }

        static readonly Color TitlePrimarySurface = new Color32(31, 27, 23, 255);
        static readonly Color TitleSecondarySurface = new Color32(28, 26, 24, 230);
        static readonly Color TitleRule = new Color32(102, 87, 65, 255);

        FormationDifficultyProgress formationProgress;
        FormationStartPage formationStartPage;
        Texture2D formationTitleArtwork;

        internal bool FormationStartOverlayVisible => formationStartPage != FormationStartPage.Closed;
        bool CanContinueFormation => Ready && Campaign?.Finished != true;
        FormationDifficultyProgress FormationProgress => formationProgress ??= FormationDifficultyProgress.Load();

        internal void OpenFormationStart(int? suggestedDifficulty = null)
        {
            CloseFormationMenu();
            CancelFormationDrag();
            CancelFormationDifficultyPointer();
            formationDifficultyRail.Select(suggestedDifficulty ?? FormationProgress.HighestUnlocked);
            formationStartPage = FormationStartPage.Title;
        }

        internal bool LaunchFormationDifficulty(int difficulty)
        {
            if (!FormationProgress.CanPlay(difficulty)) return false;

            CancelFormationDifficultyPointer();
            int newSeed = Guid.NewGuid().GetHashCode();
            SetNewFormationSession(FormationShopSession.StartChallenge(newSeed, FormationProgress, difficulty),
                fullCampaign: true);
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
                    if (confirm) formationStartPage = FormationStartPage.Difficulty;
                    else if (cancel && CanContinueFormation) formationStartPage = FormationStartPage.Closed;
                    break;
                case FormationStartPage.LineupGuides:
                    if (cancel) BackFromFormationLineupGuide();
                    break;
                case FormationStartPage.Training:
                    if (cancel) formationStartPage = FormationStartPage.Title;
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

        static bool StartButton(Rect rect, string text, bool available = true, bool accent = false)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && available;
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            var surface = accent && available ? StartGold : StartSurface;
            if (hover) surface = Color.Lerp(surface, StartInk, .12f);
            Fill(rect, surface);
            ApprovedUi.Border(rect, accent && available ? StartGold : StartLine);
            StartLabel(rect, text, 17, !available ? StartMuted :
                accent ? StartBackground : StartInk, 650, TextAnchor.MiddleCenter);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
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
                case FormationStartPage.Brief:
                    DrawFormationDifficultyBrief();
                    return;
            }

            DrawFormationStartConsole();
        }

        void DrawFormationTitle()
        {
            if (formationTitleArtwork == null)
                formationTitleArtwork = Resources.Load<Texture2D>("UI/Title/formation-opening");
            if (formationTitleArtwork != null)
                GUI.DrawTexture(BattleRect, formationTitleArtwork, ScaleMode.StretchToFill, false);
            else
            {
                Fill(BattleRect, StartBackground);
                StartLabel(new Rect(60, 215, 820, 155), "昨日圆车", 91, StartGold, 700);
            }

            // The opaque main button covers the preview's placeholder while leaving the approved artwork intact.
            if (TitleButton(new Rect(60, 484, 270, 52), "开始游戏", primary: true))
            {
                formationStartPage = FormationStartPage.Difficulty;
                return;
            }

            int points = FormationProgress.AvailablePoints;
            string training = points > 0 ? $"属性加点  ·  {points} 点" : "属性加点";
            if (TitleButton(new Rect(60, 544, 270, 40), training))
            {
                formationStartPage = FormationStartPage.Training;
                return;
            }

            if (TitleButton(new Rect(60, 592, 270, 40), "退出游戏"))
                Application.Quit();

            if (TitleButton(FormationTitleGuideButtonRect, "阵容攻略"))
            {
                OpenFormationLineupGuide(outsideRun: true);
                return;
            }

            if (CanContinueFormation && TitleButton(new Rect(342, 484, 156, 52), "继续本局"))
                formationStartPage = FormationStartPage.Closed;
        }

        static bool TitleButton(Rect rect, string text, bool primary = false)
        {
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            Color surface = primary ? TitlePrimarySurface : TitleSecondarySurface;
            Fill(rect, hover ? Color.Lerp(surface, StartGold, .19f) : surface);
            ApprovedUi.Border(rect, hover ? StartGold : TitleRule);
            if (primary)
                Fill(new Rect(rect.x + 4, rect.y + 10, 5, rect.height - 20), StartGold);

            StartLabel(new Rect(rect.x + 24, rect.y, rect.width - 34, rect.height), text,
                primary ? 25 : 19, StartInk, primary ? 700 : 650);
            return GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        void DrawFormationDifficultyBrief()
        {
            Fill(BattleRect, StartBackground);
            var rules = FormationDifficulty.Get(Campaign.Difficulty);
            var panel = new Rect(236, 94, 808, 532);
            Fill(panel, StartSurface);
            Fill(new Rect(panel.x, panel.y, panel.width, 3), StartGold);
            StartLabel(new Rect(261, 114, 753, 49), $"难度 {rules.Level:00}  ·  作战环境", 32, StartInk, 700);
            StartLabel(new Rect(263, 168, 750, 26), FormationDifficultyMultipliers(rules), 18, StartMuted);
            if (Campaign.DifficultyTags.Count == 0)
                StartLabel(new Rect(263, 236, 750, 34), "本局无负面标签", 19, StartMuted);
            for (int i = 0; i < Campaign.DifficultyTags.Count; ++i)
            {
                var tag = Campaign.DifficultyTags[i];
                float y = 212 + i * 65;
                Fill(new Rect(263, y, 754, 1), StartLine);
                StartLabel(new Rect(264, y + 8, 145, 47), tag.Name, 19, StartGold, 650);
                StartLabel(new Rect(412, y + 8, 604, 47), tag.Effect, 17, StartInk, wrap: true);
            }
            if (StartButton(new Rect(817, 554, 201, 48), Ready && !FormationBoardUnfoldActive ? "返回" : "进入整备",
                accent: true))
                formationStartPage = FormationStartPage.Closed;
        }
    }
}
