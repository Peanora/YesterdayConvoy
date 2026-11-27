using System;
using System.Linq;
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

        FormationDifficultyProgress formationProgress;
        bool formationStartOpen, formationTrainingOpen, formationDifficultyBriefOpen;
        int formationDifficultySelection = 1;

        internal bool FormationStartOverlayVisible => formationStartOpen || formationDifficultyBriefOpen;
        FormationDifficultyProgress FormationProgress => formationProgress ??= FormationDifficultyProgress.Load();

        internal void OpenFormationStart(int? suggestedDifficulty = null)
        {
            CloseFormationMenu();
            CancelFormationDrag();
            formationDifficultySelection = suggestedDifficulty ?? FormationProgress.HighestUnlocked;
            formationTrainingOpen = false;
            formationDifficultyBriefOpen = false;
            formationStartOpen = true;
        }

        internal bool LaunchFormationDifficulty(int difficulty)
        {
            if (!FormationProgress.CanPlay(difficulty)) return false;

            int newSeed = Guid.NewGuid().GetHashCode();
            SetNewFormationSession(FormationShopSession.StartChallenge(newSeed, FormationProgress, difficulty),
                fullCampaign: true);
            formationStartOpen = false;
            formationTrainingOpen = false;
            formationDifficultyBriefOpen = Campaign.DifficultyTags.Count > 0;
            return true;
        }

        void TickFormationStartInput()
        {
            bool confirm = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
            bool cancel = Input.GetKeyDown(KeyCode.Escape);
            if (formationDifficultyBriefOpen)
            {
                if (confirm || cancel) formationDifficultyBriefOpen = false;
                return;
            }
            if (formationTrainingOpen)
            {
                if (cancel) formationTrainingOpen = false;
                return;
            }
            if (cancel && Ready && Campaign?.Finished != true)
            {
                formationStartOpen = false;
                return;
            }
            int step = Input.GetKeyDown(KeyCode.LeftArrow) ? -1 : Input.GetKeyDown(KeyCode.RightArrow) ? 1 :
                Input.GetKeyDown(KeyCode.UpArrow) ? -5 : Input.GetKeyDown(KeyCode.DownArrow) ? 5 : 0;
            if (step != 0)
                formationDifficultySelection = Mathf.Clamp(formationDifficultySelection + step, 1, FormationDifficulty.MaxLevel);
            if (confirm) LaunchFormationDifficulty(formationDifficultySelection);
        }

        static string FormationDifficultyMultipliers(FormationDifficultyLevel difficulty) =>
            FormattableString.Invariant($"生命 ×{difficulty.HealthMultiplier:0.00}     攻击 ×{difficulty.AttackMultiplier:0.00}");

        static void StartLabel(Rect rect, string text, int size, Color color, int weight = 400,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var style = ApprovedUi.Text(null, size, alignment, color, weight);
            style.wordWrap = wrap;
            style.clipping = TextClipping.Clip;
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
            if (formationDifficultyBriefOpen)
            {
                DrawFormationDifficultyBrief();
                return;
            }

            Fill(BattleRect, StartBackground);
            Fill(new Rect(0, 0, 1280, 5), StartGold);
            StartLabel(new Rect(96, 47, 740, 72), "昨日圆车", 56, StartInk, 700);
            StartLabel(new Rect(99, 117, 760, 28), "三个位面挑战", 20, StartMuted);
            if (StartButton(new Rect(1062, 74, 122, 38), "退出游戏")) Application.Quit();

            Fill(new Rect(96, 201, 1088, 1), StartLine);
            if (StartButton(new Rect(96, 155, 154, 46), "选择难度", accent: !formationTrainingOpen))
                formationTrainingOpen = false;
            if (StartButton(new Rect(258, 155, 187, 46), $"局外加点  {FormationProgress.AvailablePoints}",
                accent: formationTrainingOpen))
                formationTrainingOpen = true;

            if (formationTrainingOpen) DrawFormationStartTraining();
            else DrawFormationStartDifficulties();

            if (Ready && Campaign?.Finished != true &&
                StartButton(new Rect(96, 633, 165, 47), "继续本局"))
                formationStartOpen = false;
        }

        void DrawFormationStartDifficulties()
        {
            Fill(new Rect(96, 226, 555, 381), StartSurface);
            Fill(new Rect(675, 226, 509, 381), StartSurface);
            StartLabel(new Rect(117, 242, 511, 32), "挑战难度", 22, StartInk, 700);
            StartLabel(new Rect(696, 243, 465, 30), "本档规则", 21, StartInk, 700);
            for (int difficulty = 1; difficulty <= FormationDifficulty.MaxLevel; ++difficulty)
            {
                var cell = new Rect(117 + (difficulty - 1) % 5 * 105,
                    290 + (difficulty - 1) / 5 * 74, 96, 64);
                bool selected = formationDifficultySelection == difficulty;
                bool available = FormationProgress.CanPlay(difficulty);
                string grade = FormationProgress.RecordFor(difficulty)?.BestGrade;
                bool hover = cell.Contains(Event.current.mousePosition);
                Fill(cell, selected ? StartGold : hover && available ? StartLine : StartBackground);
                ApprovedUi.Border(cell, selected ? StartGold : StartLine);
                var color = selected ? StartBackground : available ? StartInk : StartMuted;
                StartLabel(new Rect(cell.x, cell.y + 2, cell.width, 33), difficulty.ToString("00"),
                    25, color, 700, TextAnchor.MiddleCenter);
                StartLabel(new Rect(cell.x, cell.y + 34, cell.width, 22), grade == null ?
                    available ? "可挑战" : "未解锁" : $"评级 {grade}", 12, color, 500, TextAnchor.MiddleCenter);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none))
                    formationDifficultySelection = difficulty;
            }

            int selectedTier = formationDifficultySelection;
            var rules = FormationDifficulty.Get(selectedTier);
            var record = FormationProgress.RecordFor(selectedTier);
            bool canLaunch = FormationProgress.CanPlay(selectedTier);
            StartLabel(new Rect(696, 281, 465, 53), $"难度 {selectedTier:00}", 39, StartGold, 700);
            StartLabel(new Rect(698, 345, 465, 30), FormationDifficultyMultipliers(rules), 22, StartInk, 650);
            string tags = rules.TagCount == 0 ? "本档无负面标签" :
                $"每局随机 {rules.TagCount} 条标签 · 强度 {StartStrengthNames[rules.Strength]}";
            StartLabel(new Rect(698, 388, 465, 30), tags, 18, StartInk);
            Fill(new Rect(698, 437, 464, 1), StartLine);
            string summary = record?.BestGrade != null
                ? $"最佳评级 {record.BestGrade}   ·   剩余生命 {record.BestSquadHP}   ·   已获 {record.BestPoints} 点"
                : canLaunch ? "通关后解锁下一档，按剩余队伍生命发放属性点。"
                    : $"通关难度 {selectedTier - 1:00} 后解锁。";
            StartLabel(new Rect(698, 451, 464, 52), summary, 16, StartMuted, wrap: true);
            if (record?.LastTags.Count > 0)
                StartLabel(new Rect(698, 511, 464, 70), "上局标签  " + string.Join("、", record.LastTags),
                    14, StartMuted, alignment: TextAnchor.UpperLeft, wrap: true);

            if (StartButton(new Rect(946, 627, 238, 54), canLaunch ? "开始挑战" : "尚未解锁", canLaunch, true))
                LaunchFormationDifficulty(selectedTier);
        }

        void DrawFormationStartTraining()
        {
            Fill(new Rect(96, 226, 1088, 381), StartSurface);
            StartLabel(new Rect(117, 241, 666, 35), "局外加点", 24, StartInk, 700);
            StartLabel(new Rect(956, 241, 204, 35), $"可用属性点  {FormationProgress.AvailablePoints}",
                18, StartGold, 650, TextAnchor.MiddleRight);
            int row = 0;
            foreach (var stat in FormationDifficultyProgress.TrainingStats)
            {
                float y = 282 + 59 * row++;
                int rank = FormationProgress.Ranks(stat);
                int cost = FormationDifficultyProgress.TrainingUpgradeCost(rank);
                Fill(new Rect(117, y, 1043, 1), StartLine);
                StartLabel(new Rect(118, y + 2, 87, 54), FormationDifficultyProgress.TrainingName(stat),
                    19, StartInk, 650);
                for (int i = 0; i < FormationDifficultyProgress.MaxTrainingRank; ++i)
                {
                    var pip = new Rect(222 + i * 24, y + 24, 18, 8);
                    Fill(pip, i < rank ? StartGold : StartBackground);
                    ApprovedUi.Border(pip, i < rank ? StartGold : StartLine);
                }
                string bonus = FormationDifficultyProgress.TrainingBonusText(stat, rank);
                if (cost > 0) bonus += "  →  " + FormationDifficultyProgress.TrainingBonusText(stat, rank + 1);
                StartLabel(new Rect(369, y + 2, 572, 54), bonus, 15, StartMuted, wrap: true);
                if (StartButton(new Rect(1009, y + 10, 151, 40), cost == 0 ? "已满级" : $"升级 · {cost} 点",
                    cost > 0 && FormationProgress.AvailablePoints >= cost))
                    FormationProgress.TryUpgrade(stat);
            }

            if (StartButton(new Rect(828, 633, 166, 47), "重置加点",
                FormationDifficultyProgress.TrainingStats.Any(stat => FormationProgress.Ranks(stat) > 0)))
                FormationProgress.ResetTraining();

            if (StartButton(new Rect(1005, 633, 179, 47), "返回难度", accent: true))
                formationTrainingOpen = false;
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
                formationDifficultyBriefOpen = false;
        }
    }
}
