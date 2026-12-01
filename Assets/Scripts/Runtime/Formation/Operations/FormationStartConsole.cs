using System;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Color ConsoleBase = new Color32(16, 27, 44, 255);
        static readonly Color ConsoleHeader = new Color32(17, 26, 43, 255);
        static readonly Color ConsolePanel = new Color32(20, 36, 59, 255);
        static readonly Color ConsoleTile = new Color32(28, 46, 71, 255);
        static readonly Color ConsoleRow = new Color32(27, 48, 74, 255);
        static readonly Color ConsoleLine = new Color32(56, 82, 111, 255);
        static readonly Color ConsoleInk = new Color32(234, 245, 255, 255);
        static readonly Color ConsoleMuted = new Color32(171, 191, 213, 255);
        static readonly Color ConsoleCyan = new Color32(130, 225, 244, 255);
        static readonly Color ConsoleAction = new Color32(112, 216, 255, 255);
        static readonly Color ConsoleSelection = new Color32(45, 116, 202, 255);
        static readonly Color ConsoleOutline = new Color32(114, 216, 252, 255);
        const int ConsoleBoardLeft = 48, ConsoleBoardWidth = 644;
        static readonly Rect ConsoleRailPanel = new Rect(717, 95, 515, 474);
        static readonly Rect ConsoleRail = new Rect(ConsoleRailPanel.x + 35, 190, ConsoleRailPanel.width - 50,
            FormationDifficultyRail.RowPitch * FormationDifficultyRail.VisibleRows);
        static Texture2D consoleBackdrop, consoleHex, consoleRailFade;

        readonly FormationDifficultyRail formationDifficultyRail = new();
        Texture2D formationConsoleBoard, formationConsoleIcons;
        FormationTrainingStat formationConsoleStat;
        int formationDifficultyPointer;
        AudioSource formationDifficultyTickAudio;
        double lastFormationDifficultyTick = double.NegativeInfinity;

        void DrawFormationStartConsole()
        {
            consoleBackdrop ??= MakeConsoleBackdrop();
            GUI.DrawTexture(BattleRect, consoleBackdrop);
            if (formationConsoleIcons == null)
                formationConsoleIcons = Resources.Load<Texture2D>("UI/Title/formation-start-icons");

            Fill(new Rect(0, 0, 1280, 68), ConsoleHeader);
            Fill(new Rect(0, 0, 1280, 2), new Color32(76, 134, 191, 255));
            Fill(new Rect(0, 67, 1280, 1), ConsoleLine);
            var back = new Rect(48, 15, 98, 40);
            StartLabel(back, "‹ 返回标题", 15, back.Contains(Event.current.mousePosition) ? ConsoleCyan : ConsoleMuted);
            if (GUI.Button(back, GUIContent.none, GUIStyle.none))
            {
                CancelFormationDifficultyPointer();
                formationStartPage = FormationStartPage.Title;
                return;
            }

            Fill(new Rect(148, 22, 1, 24), ConsoleLine);
            Fill(new Rect(165, 28, 15, 4), ConsoleAction);
            Fill(new Rect(165, 35, 15, 4), ConsoleAction);
            StartLabel(new Rect(188, 14, 140, 42), "昨日圆车", 18, ConsoleInk, 700);
            DrawFormationConsoleTab(new Rect(1060, 2, 78, 65), "选择难度", FormationStartPage.Difficulty);
            DrawFormationConsoleTab(new Rect(1148, 2, 84, 65), "属性加点", FormationStartPage.Training);
            bool training = formationStartPage == FormationStartPage.Training;

            StartLabel(new Rect(48, 89, 300, 70), training ? "属性加点" : "选择难度", 52, ConsoleInk, 700);
            if (training)
            {
                StartLabel(new Rect(48, 155, 325, 30), "在下一次挑战开局生效", 15, ConsoleMuted);
                DrawFormationStartTraining();
            }
            else
            {
                StartLabel(new Rect(283, 118, 180, 35), "三个位面挑战", 15, ConsoleMuted);
                DrawFormationStartDifficulties();
            }
        }

        void DrawFormationConsoleTab(Rect rect, string name, FormationStartPage page)
        {
            bool active = formationStartPage == page;
            if (active)
            {
                Fill(rect, new Color32(24, 46, 68, 255));
                Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), ConsoleAction);
            }
            StartLabel(rect, name, 15, active || rect.Contains(Event.current.mousePosition) ? ConsoleCyan : ConsoleMuted,
                500, TextAnchor.MiddleCenter);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) return;
            CancelFormationDifficultyPointer();
            formationStartPage = page;
        }

        void DrawFormationStartDifficulties()
        {
            DrawFormationConsoleBoard();
            DrawFormationConsoleRail();
            int tier = formationDifficultyRail.SelectedTier;
            var rules = FormationDifficulty.Get(tier);
            var record = FormationProgress.RecordFor(tier);
            bool available = FormationProgress.CanPlay(tier);
            const int gap = 9;
            const float readoutWidth = (ConsoleBoardWidth - 2 * gap) / 3f;
            DrawFormationReadout(new Rect(ConsoleBoardLeft, 509, readoutWidth, 73), "守军生命",
                FormattableString.Invariant($"×{rules.HealthMultiplier:0.00}"), FormationTrainingStat.Health);
            DrawFormationReadout(new Rect(ConsoleBoardLeft + readoutWidth + gap, 509, readoutWidth, 73), "守军攻击",
                FormattableString.Invariant($"×{rules.AttackMultiplier:0.00}"), FormationTrainingStat.Attack);
            DrawFormationReadout(new Rect(ConsoleBoardLeft + 2 * (readoutWidth + gap), 509, readoutWidth, 73), "负面标签",
                rules.TagCount == 0 ? "无" : $"随机 {rules.TagCount} 条", null,
                rules.TagCount == 0 ? null : $"强度 {StartStrengthNames[rules.Strength]}");

            if (record?.BestGrade != null)
                StartLabel(new Rect(ConsoleBoardLeft, 587, ConsoleBoardWidth, 22),
                    $"最佳评级 {record.BestGrade}　剩余生命 {record.BestSquadHP}　已获 {record.BestPoints} 点", 13, ConsoleMuted);
            if (record?.LastTags.Count > 0)
                StartLabel(new Rect(ConsoleBoardLeft, 610, ConsoleBoardWidth, 22),
                    "上局标签　" + string.Join("、", record.LastTags), 13, ConsoleMuted);

            Fill(new Rect(48, 638, 1184, 1), ConsoleLine);
            string note = !available ? $"通关难度 {tier - 1:00} 后解锁"
                : record?.BestGrade != null || tier == FormationDifficulty.MaxLevel ? "通关后按剩余队伍生命发放属性点"
                : $"通关本档后解锁难度 {tier + 1:00}";
            StartLabel(new Rect(48, 651, 720, 52), note, 14, ConsoleMuted);
            if (ConsoleButton(new Rect(1020, 652, 212, 50), available ? "开始挑战" : "尚未解锁", "›", available))
                LaunchFormationDifficulty(tier);
        }

        void DrawFormationConsoleBoard()
        {
            var map = new Rect(ConsoleBoardLeft, 166, ConsoleBoardWidth, 288);
            if (formationConsoleBoard == null)
                formationConsoleBoard = Resources.Load<Texture2D>("UI/Title/formation-start-board");
            ConsolePlate(new Rect(map.x, map.y, map.width, 333), ConsolePanel);
            if (formationConsoleBoard != null)
                GUI.DrawTexture(new Rect(map.x + 1, map.y + 1, map.width - 2, map.height - 2), formationConsoleBoard);
            Fill(new Rect(map.x, map.yMax, map.width, 1), ConsoleLine);
            StartLabel(new Rect(63, 460, 53, 30), "棋盘示意", 12, ConsoleCyan, 500);
            StartLabel(new Rect(123, 460, 124, 30), "位面随机抽图", 17, ConsoleInk, 700);
            Fill(new Rect(map.xMax - 106, 472, 7, 7), new Color32(229, 143, 128, 255));
            StartLabel(new Rect(map.xMax - 93, 460, 42, 30), "红门", 12, ConsoleMuted);
            Fill(new Rect(map.xMax - 51, 472, 7, 7), new Color32(123, 196, 228, 255));
            StartLabel(new Rect(map.xMax - 38, 460, 34, 30), "蓝门", 12, ConsoleMuted);
        }

        void DrawFormationReadout(Rect rect, string name, string value, FormationTrainingStat? icon, string secondary = null)
        {
            ConsolePlate(rect, ConsoleTile);
            if (icon.HasValue) DrawFormationConsoleIcon(new Rect(rect.x + 12, rect.y + 10, 19, 19), icon.Value, ConsoleCyan);
            else StartLabel(new Rect(rect.x + 12, rect.y + 6, 22, 25), "▲", 16, ConsoleMuted, 700);
            StartLabel(new Rect(rect.x + 39, rect.y + 8, 185, 24), name, 13, ConsoleMuted);
            StartLabel(new Rect(rect.x + 13, rect.y + 32, 170, 33), value, secondary == null ? 25 : 19, ConsoleInk, 700);
            if (secondary != null)
                StartLabel(new Rect(rect.x + 108, rect.y + 34, 88, 31), secondary, 12, ConsoleCyan, 650);
        }

        void DrawFormationConsoleRail()
        {
            HandleFormationDifficultyPointer();
            var panel = ConsoleRailPanel;
            float ruler = panel.x + 16;
            ConsolePlate(panel, ConsolePanel);
            Fill(new Rect(panel.x + 1, panel.y + 1, panel.width - 2, 3), new Color32(83, 135, 173, 255));
            StartLabel(new Rect(panel.x + 21, 109, 236, 34), "挑战档位", 19, ConsoleInk, 700);
            StartLabel(new Rect(1090, 109, 127, 34),
                $"{formationDifficultyRail.SelectedTier:00} / {FormationDifficulty.MaxLevel}", 17, ConsoleCyan, 650, TextAnchor.MiddleRight);
            Fill(new Rect(ruler, 153, ConsoleRail.xMax - ruler, 1), ConsoleLine);
            StartLabel(new Rect(ConsoleRail.x + 12, 159, 240, 25), "↑  更高难度", 13, ConsoleCyan, 500);
            StartLabel(new Rect(ConsoleRail.x + 12, 505, 240, 27), "↓  更低难度", 13, ConsoleMuted, 500);
            StartLabel(new Rect(988, 533, 224, 26), "拖动 / 滚轮 / [↑] [↓]", 12, ConsoleMuted, 400, TextAnchor.MiddleRight);
            Fill(new Rect(ruler + 8, ConsoleRail.y, 1, ConsoleRail.height), ConsoleLine);
            for (int i = 0; i < FormationDifficulty.MaxLevel; i++)
                Fill(new Rect(ruler, ConsoleRail.y + i * (ConsoleRail.height - 1) / (FormationDifficulty.MaxLevel - 1), 8, 1), ConsoleLine);
            float marker = (FormationDifficulty.MaxLevel - formationDifficultyRail.SelectedTier) / (float)(FormationDifficulty.MaxLevel - 1);
            Fill(new Rect(ruler, ConsoleRail.y + (ConsoleRail.height - 5) * marker, 9, 5), ConsoleAction);

            var input = Event.current;
            bool pointerInside = ConsoleRail.Contains(input.mousePosition);
            GUI.BeginGroup(ConsoleRail);
            float pitch = FormationDifficultyRail.RowPitch;
            for (int tier = FormationDifficulty.MaxLevel; tier >= 1; tier--)
            {
                float y = (FormationDifficulty.MaxLevel - tier) * pitch - formationDifficultyRail.Offset
                    + (ConsoleRail.height - pitch) * .5f;
                if (y + pitch <= 0 || y >= ConsoleRail.height) continue;
                float centerY = y + pitch * .5f;
                float depth = Mathf.Clamp01(Mathf.Abs(centerY - ConsoleRail.height * .5f) / (pitch * 2.5f));
                float width = ConsoleRail.width * (1 - .065f * depth * depth);
                float heightScale = 1 - .13f * depth;
                float height = (pitch - 5) * heightScale;
                var row = new Rect((ConsoleRail.width - width) * .5f, centerY - height * .5f, width, height);
                bool selected = tier == formationDifficultyRail.SelectedTier;
                if (selected)
                {
                    DrawConsoleCut(row, ConsoleSelection);
                    var rim = new Color32(156, 223, 255, 255);
                    Fill(new Rect(row.x, row.y, row.width - 9, 1), rim);
                    Fill(new Rect(row.x, row.yMax - 1, row.width, 1), rim);
                    Fill(new Rect(row.x, row.y, 5, row.height), new Color32(206, 239, 255, 255));
                }
                else ConsolePlate(row, pointerInside && row.Contains(input.mousePosition)
                    ? new Color32(37, 70, 101, 255) : ConsoleRow);

                bool unlocked = FormationProgress.CanPlay(tier);
                string grade = FormationProgress.RecordFor(tier)?.BestGrade;
                string state = grade != null ? $"评级 {grade}" : unlocked ? "可挑战" : "未解锁";
                StartLabel(new Rect(row.x + 16, row.y, 110, row.height), $"{tier:00}",
                    Mathf.RoundToInt((selected ? 45 : 28) * heightScale), ConsoleInk, 700);
                var status = new Rect(row.xMax - 115, row.y, 100, row.height);
                StartLabel(status, state, 14, selected ? ConsoleInk : unlocked ? ConsoleCyan : ConsoleMuted,
                    selected ? 650 : 500, TextAnchor.MiddleRight);
                if (!unlocked)
                    DrawConsoleLock(new Rect(row.xMax - 71, row.center.y - 5, 10, 9), selected ? ConsoleInk : ConsoleMuted);
            }
            GUI.EndGroup();
            DrawConsoleRailFade();
        }

        static void DrawConsoleRailFade()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (consoleRailFade == null)
            {
                const int height = 101;
                var pixels = new Color32[height];
                for (int y = 0; y < height; y++)
                {
                    // Mirror the preview's opacity stops over the top and bottom quarters.
                    int edge = Mathf.Min(y, height - 1 - y);
                    float alpha = edge < 8 ? Mathf.Lerp(13f / 15f, 8f / 15f, edge / 8f)
                        : edge < 16 ? Mathf.Lerp(8f / 15f, 2f / 15f, (edge - 8) / 8f)
                        : Mathf.Lerp(2f / 15f, 0, (edge - 16) / 9f);
                    pixels[y] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * alpha));
                }
                consoleRailFade = MakeConsoleTexture(1, height, pixels, "Start console rail fade");
            }
            var previous = GUI.color;
            GUI.color = ConsolePanel;
            GUI.DrawTexture(ConsoleRail, consoleRailFade);
            GUI.color = previous;
        }

        void HandleFormationDifficultyPointer()
        {
            var input = Event.current;
            var position = input.mousePosition;
            bool inside = ConsoleRail.Contains(position);
            int control = GUIUtility.GetControlID(FocusType.Passive, ConsoleRail);
            if (!GUI.enabled) return;
            int previousTier = formationDifficultyRail.SelectedTier;
            switch (input.type)
            {
                case EventType.MouseDown when input.button == 0 && inside && GUIUtility.hotControl == 0:
                    GUIUtility.hotControl = formationDifficultyPointer = control;
                    formationDifficultyRail.BeginPointer(position.y, Time.realtimeSinceStartupAsDouble);
                    input.Use();
                    break;
                case EventType.MouseDrag when formationDifficultyPointer == control:
                    formationDifficultyRail.MovePointer(position.y, Time.realtimeSinceStartupAsDouble);
                    input.Use();
                    break;
                case EventType.MouseUp when input.button == 0 && formationDifficultyPointer == control:
                    formationDifficultyPointer = GUIUtility.hotControl = 0;
                    if (!formationDifficultyRail.EndPointer(Time.realtimeSinceStartupAsDouble, allowMomentum: true) && inside)
                    {
                        int tier = formationDifficultyRail.TierAt(position.y - ConsoleRail.center.y);
                        if (tier > 0) formationDifficultyRail.Select(tier);
                    }
                    input.Use();
                    break;
                case EventType.ScrollWheel when inside && formationDifficultyPointer == 0:
                    formationDifficultyRail.ScrollWheel(input.delta.y);
                    input.Use();
                    break;
                default:
                    return;
            }

            PlayFormationDifficultyTick(previousTier);
        }

        void PlayFormationDifficultyTick(int previousTier)
        {
            if (formationDifficultyRail.SelectedTier == previousTier || !soundEnabled) return;

            double now = Time.realtimeSinceStartupAsDouble;
            if (now - lastFormationDifficultyTick < .028) return;
            lastFormationDifficultyTick = now;
            PlayFormationUiAudio(ref formationDifficultyTickAudio, "formation-difficulty-tick");
        }

        void CancelFormationDifficultyPointer()
        {
            formationDifficultyRail.CancelMomentum();
            if (formationDifficultyPointer == 0) return;
            if (GUIUtility.hotControl == formationDifficultyPointer) GUIUtility.hotControl = 0;
            formationDifficultyPointer = 0;
            formationDifficultyRail.EndPointer(Time.realtimeSinceStartupAsDouble, allowMomentum: false);
        }

        void DrawFormationStartTraining()
        {
            int points = FormationProgress.AvailablePoints;
            ConsolePlate(new Rect(1078, 108, 154, 62), ConsoleTile);
            StartLabel(new Rect(1091, 108, 94, 62), "可用属性点", 14, ConsoleInk, 500);
            DrawConsoleHex(new Rect(1181, 119, 42, 39), new Color32(40, 79, 114, 255));
            StartLabel(new Rect(1181, 118, 42, 41), points.ToString(), 29, ConsoleAction, 700, TextAnchor.MiddleCenter);
            var stats = FormationDifficultyProgress.TrainingStats;
            for (int i = 0; i < stats.Count; i++)
            {
                var stat = stats[i];
                var card = new Rect(48 + i * 239, 200, 228, 186);
                bool selected = stat == formationConsoleStat;
                int rank = FormationProgress.Ranks(stat);
                ConsolePlate(card, selected ? new Color32(36, 67, 102, 255) : ConsoleRow);
                Fill(new Rect(card.x + 1, card.y + 1, selected ? 26 : 15, 3), selected ? ConsoleAction : ConsoleLine);
                if (selected)
                {
                    ApprovedUi.Border(card, ConsoleOutline);
                    Fill(new Rect(card.x + 1, card.yMax - 4, card.width - 2, 3), ConsoleAction);
                }
                DrawConsoleHex(new Rect(card.center.x - 36, card.y + 30, 72, 61), new Color32(19, 39, 62, 255));
                DrawFormationConsoleIcon(new Rect(card.center.x - 24, card.y + 37, 48, 48), stat, ConsoleCyan);
                StartLabel(new Rect(card.x, card.y + 96, card.width, 30), FormationDifficultyProgress.TrainingName(stat),
                    19, ConsoleInk, 700, TextAnchor.MiddleCenter);
                for (int n = 0; n < FormationDifficultyProgress.MaxTrainingRank; n++)
                    Fill(new Rect(card.center.x - 41 + n * 17, card.y + 128, 13, 5),
                        n < rank ? selected ? ConsoleAction : ConsoleCyan : ConsoleLine);
                StartLabel(new Rect(card.x, card.y + 140, card.width, 23),
                    $"{rank} / {FormationDifficultyProgress.MaxTrainingRank}", 13, ConsoleMuted, 400, TextAnchor.MiddleCenter);
                if (GUI.Button(card, GUIContent.none, GUIStyle.none)) formationConsoleStat = stat;
            }

            DrawFormationTrainingDetails(points);
            int spent = FormationProgress.SpentPoints;
            DrawFormationTrainingSpecialties(spent);
            Fill(new Rect(48, 638, 1184, 1), ConsoleLine);
            StartLabel(new Rect(850, 652, 255, 49),
                spent > 0 ? $"重置后返还 {spent} 点" : "属性点可自由分配", 14, ConsoleMuted, alignment: TextAnchor.MiddleRight);
            if (ConsoleButton(new Rect(1120, 652, 112, 50), "重置加点", null, spent > 0, false))
                FormationProgress.ResetTraining();
        }

        void DrawFormationTrainingSpecialties(int spent)
        {
            int capacity = FormationProgress.SpecialtyCapacity;
            bool lastStand = FormationProgress.HasSpecialty(FormationSpecialty.LastStand);
            bool streakBonus = FormationProgress.HasSpecialty(FormationSpecialty.StreakBonus);
            int selected = (lastStand ? 1 : 0) + (streakBonus ? 1 : 0);
            bool canChoose = selected < capacity;
            int target = capacity <= 1 && selected == 0 ? FormationDifficultyProgress.FirstSpecialtyThreshold
                : FormationDifficultyProgress.SecondSpecialtyThreshold;

            ConsolePlate(new Rect(48, 565, 224, 64), ConsoleTile);
            StartLabel(new Rect(62, 568, 196, 24), "专项", 17, ConsoleInk, 700);
            StartLabel(new Rect(62, 591, 196, 18), canChoose ? $"基础已投入 {spent} 点" : $"基础已投入 {spent} / {target} 点",
                13, ConsoleCyan);
            string unlockNote = capacity switch
            {
                0 => $"投入 {target} 点可选择一项",
                1 when canChoose => "可从两项中选择一项",
                1 => "基础加点全满可启用两项",
                _ => "已解锁两个选择名额"
            };
            StartLabel(new Rect(62, 607, 196, 18), unlockNote, 12, ConsoleMuted);

            DrawFormationSpecialty(new Rect(284, 565, 468, 64), FormationSpecialty.LastStand,
                "名刀", "整局一次，非终局扣至 0 点队伍生命时保留 1 点。", lastStand, canChoose, capacity);
            DrawFormationSpecialty(new Rect(764, 565, 468, 64), FormationSpecialty.StreakBonus,
                "连胜奖金", "6 连胜起，连胜奖励由每胜 3 金提高至 4 金。", streakBonus, canChoose, capacity);

            if (selected > 0)
                StartLabel(new Rect(48, 652, 380, 49), "重置加点会清除已选专项。", 14, ConsoleMuted);
        }

        void DrawFormationSpecialty(Rect card, FormationSpecialty specialty, string name, string effect,
            bool active, bool canChoose, int capacity)
        {
            ConsolePlate(card, active ? ConsoleRow : ConsoleTile);
            if (active) Fill(new Rect(card.x + 1, card.y + 1, 3, card.height - 2), ConsoleAction);
            StartLabel(new Rect(card.x + 14, card.y + 4, 336, 27), name, 17, active ? ConsoleCyan : ConsoleInk, 700);
            StartLabel(new Rect(card.x + 14, card.y + 31, 336, 27), effect, 13, ConsoleMuted);

            var action = new Rect(card.xMax - 108, card.y + 14, 94, 36);
            if (active)
                StartLabel(action, "已启用", 14, ConsoleCyan, 700, TextAnchor.MiddleCenter);
            else if (ConsoleButton(action, canChoose ? "选择" : capacity == 0 ? "未解锁" : "名额已满",
                null, canChoose, false))
                FormationProgress.TryEnableSpecialty(specialty);
        }

        void DrawFormationTrainingDetails(int points)
        {
            var stat = formationConsoleStat;
            int rank = FormationProgress.Ranks(stat);
            int cost = FormationDifficultyProgress.TrainingUpgradeCost(rank);
            ConsolePlate(new Rect(48, 412, 1184, 142), ConsoleTile);
            Fill(new Rect(48, 412, 3, 142), ConsoleAction);
            ConsolePlate(new Rect(64, 445, 72, 72), ConsoleRow);
            DrawFormationConsoleIcon(new Rect(70, 451, 60, 60), stat, ConsoleCyan);
            StartLabel(new Rect(149, 446, 270, 42), FormationDifficultyProgress.TrainingName(stat), 27, ConsoleInk, 700);
            StartLabel(new Rect(149, 484, 270, 24), FormationDifficultyProgress.TrainingBonusLabel(stat), 14, ConsoleMuted);
            Fill(new Rect(423, 435, 1, 95), ConsoleLine);
            Fill(new Rect(939, 435, 1, 95), ConsoleLine);
            StartLabel(new Rect(445, 438, 205, 22), "当前", 14, ConsoleMuted, alignment: TextAnchor.MiddleCenter);
            StartLabel(new Rect(445, 461, 205, 64), FormationDifficultyProgress.TrainingBonusValue(stat, rank),
                42, ConsoleInk, 700, TextAnchor.MiddleCenter);
            StartLabel(new Rect(654, 461, 54, 64), "→", 24, ConsoleCyan, 500, TextAnchor.MiddleCenter);
            StartLabel(new Rect(713, 438, 199, 22), cost > 0 ? "下一级" : "上限", 14, ConsoleMuted, alignment: TextAnchor.MiddleCenter);
            StartLabel(new Rect(713, 461, 199, 64), cost > 0 ? FormationDifficultyProgress.TrainingBonusValue(stat, rank + 1) : "已满级",
                cost > 0 ? 42 : 27, ConsoleAction, 700, TextAnchor.MiddleCenter);
            string command = cost == 0 ? "已满级" : points >= cost ? $"升至 {rank + 1} 级" : "属性点不足";
            if (ConsoleButton(new Rect(955, 458, 260, 50), command, cost > 0 ? $"{cost} 点" : null, cost > 0 && points >= cost))
                FormationProgress.TryUpgrade(stat);
        }

        void DrawFormationConsoleIcon(Rect rect, FormationTrainingStat stat, Color tint)
        {
            if (formationConsoleIcons == null || Event.current.type != EventType.Repaint) return;
            var previous = GUI.color;
            GUI.color = tint;
            GUI.DrawTextureWithTexCoords(rect, formationConsoleIcons, new Rect((int)stat / 5f, 0, .2f, 1));
            GUI.color = previous;
        }

        static void DrawConsoleHex(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (consoleHex == null)
            {
                const int size = 32;
                var pixels = new Color32[size * size];
                for (int y = 0; y < size; y++)
                {
                    float edge = Mathf.Abs((y + .5f) / size - .5f) * .5f;
                    for (int x = 0; x < size; x++)
                    {
                        float horizontal = (x + .5f) / size;
                        if (horizontal >= edge && horizontal <= 1 - edge) pixels[y * size + x] = Color.white;
                    }
                }
                consoleHex = MakeConsoleTexture(size, size, pixels, "Start console hexagon");
            }
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, consoleHex);
            GUI.color = previous;
        }

        static void DrawConsoleLock(Rect rect, Color color)
        {
            ApprovedUi.Border(new Rect(rect.x, rect.y + 3, rect.width, rect.height - 3), color);
            ApprovedUi.Border(new Rect(rect.x + 3, rect.y, rect.width - 6, 4), color);
        }

        static void ConsolePlate(Rect rect, Color color)
        {
            Fill(rect, color);
            ApprovedUi.Border(rect, ConsoleLine);
        }

        static void DrawConsoleCut(Rect rect, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            const int corner = 9;
            Fill(new Rect(rect.x, rect.y + corner, rect.width, rect.height - corner), color);
            for (int i = 0; i < corner; i++)
                Fill(new Rect(rect.x, rect.y + i, rect.width - corner + i + 1, 1), color);
        }

        static bool ConsoleButton(Rect rect, string text, string trailing, bool available, bool primary = true)
        {
            bool oldEnabled = GUI.enabled;
            GUI.enabled = oldEnabled && available;
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            Color surface = !available ? new Color32(54, 73, 99, 255)
                : primary ? ConsoleAction : ConsolePanel;
            if (hover) surface = Color.Lerp(surface, ConsoleInk, .15f);
            if (primary) DrawConsoleCut(rect, surface);
            else ConsolePlate(rect, surface);
            var ink = !available ? ConsoleMuted : primary ? ConsoleBase : ConsoleInk;
            StartLabel(new Rect(rect.x + 14, rect.y, rect.width - 28, rect.height), text, 16, ink, 700,
                primary ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter);
            if (trailing != null)
                StartLabel(new Rect(rect.xMax - 52, rect.y, 36, rect.height), trailing, 14, ink, 700, TextAnchor.MiddleRight);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = oldEnabled;
            return pressed;
        }

        static Texture2D MakeConsoleBackdrop()
        {
            const int width = 64, height = 36;
            var pixels = new Color32[width * height];
            var light = new Color32(34, 56, 86, 255);
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    var offset = new Vector2((x / (width - 1f) - .32f) / .67f, (y / (height - 1f) - .67f) / .72f);
                    pixels[y * width + x] = Color.Lerp(ConsoleBase, light, Mathf.Clamp01(1 - offset.magnitude));
                }
            return MakeConsoleTexture(width, height, pixels, "Start console background");
        }

        static Texture2D MakeConsoleTexture(int width, int height, Color32[] pixels, string textureName)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = textureName,
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }
    }
}
