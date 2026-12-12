using UnityEngine;
using Print = YesterdayConvoy.FormationPrint;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        // Tab order follows the reading order of the printed page.
        enum TrainingControl { Back, Difficulty, Fire, Health, Protection, Recovery, Revival, Upgrade, LastStand, Streak, Reset }

        FormationTrainingStat handbookTrainingStat;
        TrainingControl handbookTrainingFocus = TrainingControl.Upgrade;
        bool handbookTrainingKeyboard;
        string handbookTrainingFeedback;

        void DrawFormationHandbookTraining()
        {
            Print.Page();
            var progress = FormationProgress;
            if (TrainingAction(new Rect(54, 11, 103, 32), "‹ 返回标题", 14, Print.Blue, TrainingControl.Back))
            {
                LeaveHandbookTraining(FormationStartPage.Title);
                return;
            }
            Print.Text(new Rect(54, 42, 201, 54), "属性加点", 45, Print.Ink, true);
            Print.Text(new Rect(264, 43, 138, 30), "校准手册", 21, Print.Red, true);
            Print.Text(new Rect(264, 72, 162, 20), "下次挑战开局生效", 13, Print.Muted);
            if (TrainingAction(new Rect(422, 54, 118, 34), "选择难度 ›", 15, Print.Blue, TrainingControl.Difficulty))
            {
                LeaveHandbookTraining(FormationStartPage.Difficulty);
                return;
            }
            if (Print.Action(new Rect(552, 54, 96, 34), "执棋者 ›", 15, Print.Red, true))
            {
                LeaveHandbookTraining(FormationStartPage.Commander);
                return;
            }
            Print.Text(new Rect(986, 41, 149, 34), "可用属性点", 20, Print.Ink, true, TextAnchor.MiddleRight);
            Print.Text(new Rect(1137, 14, 90, 84), progress.AvailablePoints.ToString(), 64, Print.Red, true, TextAnchor.MiddleRight);
            Print.RuleLine(54, 102, 1173, 2);

            DrawTrainingIndex(progress);
            DrawTrainingStudy(progress);
            DrawHandbookSpecialties(progress);

            Print.Text(new Rect(54, 669, 888, 23), handbookTrainingFeedback ??
                "基础投入满 50 点可免费选择一项专项，满 100 点可启用两项。", 13, Print.Muted);
            Print.Text(new Rect(54, 693, 860, 18), "方向键切换属性   ·   Enter 升级所选属性   ·   Tab 切换操作", 11, Print.Muted);
            int refund = progress.SpentPoints;
            if (TrainingAction(new Rect(982, 671, 245, 38), refund > 0 ? $"重置加点 · 返还 {refund} 点" : "重置加点",
                16, Print.Blue, TrainingControl.Reset, refund > 0, TextAnchor.MiddleRight))
                ResetHandbookTraining();
        }

        void DrawTrainingIndex(FormationDifficultyProgress progress)
        {
            Print.Text(new Rect(54, 160, 232, 30), "训练索引", 22, Print.Blue, true);
            Fill(new Rect(316, 132, 1, 389), Print.Rule);
            var stats = FormationDifficultyProgress.TrainingStats;
            Texture2D icons = Print.Asset("training-index");
            for (int i = 0; i < stats.Count; i++)
            {
                FormationTrainingStat stat = stats[i];
                var control = (TrainingControl)((int)TrainingControl.Fire + i);
                int rank = progress.Ranks(stat);
                float y = 195 + i * 59;
                var action = new Rect(51, y, 249, 54);
                bool selected = stat == handbookTrainingStat;
                bool hover = action.Contains(Event.current.mousePosition);
                Color ink = selected || hover ? Print.Red : Print.Ink;
                if (selected) Fill(new Rect(47, y + 25, 4, 5), Print.Red);
                if (icons != null && Event.current.type == EventType.Repaint)
                    GUI.DrawTextureWithTexCoords(new Rect(56, y + 1, 52, 52), icons,
                        new Rect((float)i / stats.Count, 0, 1f / stats.Count, 1));
                Print.Text(new Rect(118, y + 1, 130, 33), FormationDifficultyProgress.TrainingName(stat), 24, ink, true);
                Print.Text(new Rect(119, y + 33, 130, 18), $"{rank} / {FormationDifficultyProgress.MaxTrainingRank} 级", 12, Print.Muted);
                for (int n = 0; n < FormationDifficultyProgress.MaxTrainingRank; n++)
                    Fill(new Rect(267 + n * 6, y + 23, 3, 9), n < rank ? selected ? Print.Red : Print.Blue : Print.Rule);
                DrawTrainingFocus(action, control);
                if (GUI.Button(action, GUIContent.none, GUIStyle.none))
                {
                    handbookTrainingStat = stat;
                    handbookTrainingKeyboard = false;
                }
            }
        }

        void DrawTrainingStudy(FormationDifficultyProgress progress)
        {
            var stat = handbookTrainingStat;
            int rank = progress.Ranks(stat);
            int cost = FormationDifficultyProgress.TrainingUpgradeCost(rank);
            Print.Image(new Rect(381, 237, 395, 247), "calibration");
            Texture2D scale = Print.Asset("training-scale");
            if (scale != null && Event.current.type == EventType.Repaint)
            {
                // The six captures contain the exact tick, active number and needle for the six ranks.
                const int columns = 3, rows = 2;
                var uv = new Rect((rank % columns) / (float)columns, 1f - (1 + rank / columns) / (float)rows,
                    1f / columns, 1f / rows);
                GUI.DrawTextureWithTexCoords(new Rect(345, 143, 476, 301), scale, uv);
            }
            Fill(new Rect(527, 498, 17, 2), Print.Red);
            Print.Text(new Rect(552, 484, 137, 28), "当前训练等级", 14, Print.Muted);
            Print.Text(new Rect(842, 190, 220, 22), "基础训练", 14, Print.Muted);
            Print.Text(new Rect(839, 210, 377, 68), FormationDifficultyProgress.TrainingName(stat), 53, Print.Ink, true);
            Print.Text(new Rect(842, 284, 275, 29), FormationDifficultyProgress.TrainingBonusLabel(stat), 18, Print.Ink, true);
            Print.Text(new Rect(1110, 284, 116, 29), $"当前 {rank} 级", 14, Print.Blue, false, TextAnchor.MiddleRight);
            Print.RuleLine(842, 314, 384);
            Print.Text(new Rect(842, 322, 175, 23), "当前收益", 14, Print.Muted);
            Print.Text(new Rect(1056, 322, 168, 23), cost > 0 ? "下一级" : "训练上限", 14, Print.Muted);
            int valueSize = stat == FormationTrainingStat.Revival ? 32 : 39;
            Print.Text(new Rect(839, 340, 165, 61), FormationDifficultyProgress.TrainingBonusValue(stat, rank), valueSize, Print.Ink, true);
            Print.Text(new Rect(1016, 344, 38, 53), "→", 26, Print.Blue);
            Print.Text(new Rect(1054, 340, 172, 61), cost > 0 ? FormationDifficultyProgress.TrainingBonusValue(stat, rank + 1) : "已满级",
                cost > 0 ? valueSize : 28, Print.Red, true);
            Print.Text(new Rect(842, 413, 220, 42), cost > 0 ? $"升至 {rank + 1} 级需要 {cost} 点" : "已达到 5 级上限", 14, Print.Muted);
            bool canUpgrade = cost > 0 && progress.AvailablePoints >= cost;
            string command = cost == 0 ? "已满级" : canUpgrade ? "升级" + FormationDifficultyProgress.TrainingName(stat) + " ↗" : "属性点不足";
            if (TrainingAction(new Rect(1058, 405, 168, 54), command, 25, Print.Red, TrainingControl.Upgrade, canUpgrade, TextAnchor.MiddleRight))
                UpgradeHandbookTraining();
            if (canUpgrade) Fill(new Rect(1112, 453, 114, 2), Print.Red);
        }

        void DrawHandbookSpecialties(FormationDifficultyProgress progress)
        {
            Print.RuleLine(54, 545, 1173, 2);
            Print.RuleLine(54, 662, 1173);
            int spent = progress.SpentPoints;
            int capacity = progress.SpecialtyCapacity;
            int used = SelectedHandbookSpecialties(progress);
            Print.Text(new Rect(54, 554, 305, 35), "专项训练", 23, Print.Ink, true);
            Print.Text(new Rect(54, 585, 62, 34), spent.ToString(), 27, Print.Red, true);
            Print.Text(new Rect(117, 591, 113, 25), "点已投入", 13, Print.Muted);
            Print.Text(new Rect(223, 591, 165, 25), capacity == 0 ? "待解锁" : $"已启用 {used} / {capacity} 项",
                13, Print.Blue, false, TextAnchor.MiddleRight);
            const float x = 54, width = 334;
            Print.RuleLine(x, 631, width);
            for (int i = 0; i <= 10; i++)
                Fill(new Rect(x + width * i / 10f, i == 5 ? 620 : 625, i == 5 ? 2 : 1, i == 5 ? 12 : 7), Print.Blue);
            Fill(new Rect(x, 629, width * spent / FormationDifficultyProgress.SecondSpecialtyThreshold, 3), Print.Red);
            Print.Text(new Rect(x, 633, 55, 22), "0", 12, Print.Muted);
            Print.Text(new Rect(x + width / 2 - 43, 633, 86, 22), "50 点", 12, Print.Muted, false, TextAnchor.MiddleCenter);
            Print.Text(new Rect(x + width - 71, 633, 71, 22), "100 点", 12, Print.Muted, false, TextAnchor.MiddleRight);
            DrawHandbookSpecialty(428, FormationSpecialty.LastStand, TrainingControl.LastStand, "名刀",
                "整局一次，非终局队伍生命扣至 0 时，保留 1 点生命。", capacity, used);
            DrawHandbookSpecialty(847, FormationSpecialty.StreakBonus, TrainingControl.Streak, "连胜奖金",
                "从第 6 连胜起，每胜的连胜奖励由 3 金提高至 4 金。", capacity, used);
        }

        void DrawHandbookSpecialty(float x, FormationSpecialty specialty, TrainingControl control,
            string title, string effect, int capacity, int used)
        {
            Fill(new Rect(x, 562, 1, 87), Print.Rule);
            Print.Text(new Rect(x + 15, 555, 350, 35), title, 21, Print.Blue, true);
            Print.Text(new Rect(x + 15, 586, 360, 26), effect, 13, Print.Ink, false, TextAnchor.MiddleLeft, true);
            bool active = FormationProgress.HasSpecialty(specialty);
            bool canChoose = !active && used < capacity;
            string label = active ? "已启用" : canChoose ? "免费启用" : capacity == 0 ? "投入 50 点解锁" : "投入 100 点可再选";
            var rect = new Rect(x + 15, 610, 178, 39);
            if (canChoose)
            {
                if (TrainingAction(rect, label, 18, Print.Red, control)) EnableHandbookSpecialty(specialty);
            }
            else Print.Text(rect, label, active ? 17 : 13, active ? Print.Red : Print.Muted, active);
        }

        bool TrainingAction(Rect rect, string label, int size, Color ink, TrainingControl control,
            bool enabled = true, TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (enabled) DrawTrainingFocus(rect, control);
            if (!Print.Action(rect, label, size, ink, enabled, align)) return false;
            handbookTrainingKeyboard = false;
            return true;
        }

        void DrawTrainingFocus(Rect rect, TrainingControl control)
        {
            if (handbookTrainingKeyboard && handbookTrainingFocus == control)
                Print.Text(new Rect(rect.x - 14, rect.y, 13, rect.height), "›", 21, Print.Red, true, TextAnchor.MiddleCenter);
        }

        static int SelectedHandbookSpecialties(FormationDifficultyProgress progress) =>
            (progress.HasSpecialty(FormationSpecialty.LastStand) ? 1 : 0) +
            (progress.HasSpecialty(FormationSpecialty.StreakBonus) ? 1 : 0);

        void UpgradeHandbookTraining()
        {
            var progress = FormationProgress;
            int cost = FormationDifficultyProgress.TrainingUpgradeCost(progress.Ranks(handbookTrainingStat));
            int previousCapacity = progress.SpecialtyCapacity;
            if (!progress.TryUpgrade(handbookTrainingStat)) return;
            handbookTrainingFeedback = $"{FormationDifficultyProgress.TrainingName(handbookTrainingStat)}已升至 {progress.Ranks(handbookTrainingStat)} 级，消耗 {cost} 点。" +
                (progress.SpecialtyCapacity > previousCapacity ? "已解锁专项名额，可免费选择一项。" : "下次挑战生效。");
        }

        void EnableHandbookSpecialty(FormationSpecialty specialty)
        {
            if (FormationProgress.TryEnableSpecialty(specialty))
                handbookTrainingFeedback = $"已启用{(specialty == FormationSpecialty.LastStand ? "名刀" : "连胜奖金")}，下次挑战生效。";
        }

        void ResetHandbookTraining()
        {
            int refund = FormationProgress.SpentPoints;
            if (refund <= 0) return;
            FormationProgress.ResetTraining();
            handbookTrainingFeedback = $"已返还 {refund} 点，全部基础训练及专项已重置。";
        }

        void LeaveHandbookTraining(FormationStartPage page)
        {
            handbookTrainingFeedback = null;
            handbookTrainingKeyboard = false;
            handbookTrainingFocus = TrainingControl.Upgrade;
            formationStartPage = page;
        }

        bool CanFocusTrainingControl(TrainingControl control)
        {
            var progress = FormationProgress;
            switch (control)
            {
                case TrainingControl.Upgrade:
                    int cost = FormationDifficultyProgress.TrainingUpgradeCost(progress.Ranks(handbookTrainingStat));
                    return cost > 0 && progress.AvailablePoints >= cost;
                case TrainingControl.LastStand:
                case TrainingControl.Streak:
                    var specialty = control == TrainingControl.LastStand ? FormationSpecialty.LastStand : FormationSpecialty.StreakBonus;
                    return !progress.HasSpecialty(specialty) && SelectedHandbookSpecialties(progress) < progress.SpecialtyCapacity;
                case TrainingControl.Reset: return progress.SpentPoints > 0;
                default: return true;
            }
        }

        void TickFormationHandbookTrainingInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { LeaveHandbookTraining(FormationStartPage.Title); return; }
            int count = FormationDifficultyProgress.TrainingStats.Count;
            int step = Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.DownArrow) ? 1 :
                Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.UpArrow) ? -1 : 0;
            if (step != 0 || Input.GetKeyDown(KeyCode.Home) || Input.GetKeyDown(KeyCode.End))
            {
                int index = Input.GetKeyDown(KeyCode.Home) ? 0 : Input.GetKeyDown(KeyCode.End) ? count - 1 :
                    ((int)handbookTrainingStat + step + count) % count;
                handbookTrainingStat = FormationDifficultyProgress.TrainingStats[index];
                handbookTrainingFocus = (TrainingControl)((int)TrainingControl.Fire + index);
                handbookTrainingKeyboard = true;
                return;
            }
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                int direction = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ? -1 : 1;
                const int controls = (int)TrainingControl.Reset + 1;
                int index = handbookTrainingKeyboard ? (int)handbookTrainingFocus : (int)TrainingControl.Fire - direction;
                do { index = (index + direction + controls) % controls; } while (!CanFocusTrainingControl((TrainingControl)index));
                handbookTrainingFocus = (TrainingControl)index;
                if (index >= (int)TrainingControl.Fire && index <= (int)TrainingControl.Revival)
                    handbookTrainingStat = FormationDifficultyProgress.TrainingStats[index - (int)TrainingControl.Fire];
                handbookTrainingKeyboard = true;
                return;
            }
            if (!Input.GetKeyDown(KeyCode.Return) && !Input.GetKeyDown(KeyCode.KeypadEnter) && !Input.GetKeyDown(KeyCode.Space)) return;
            switch (handbookTrainingKeyboard ? handbookTrainingFocus : TrainingControl.Upgrade)
            {
                case TrainingControl.Back: LeaveHandbookTraining(FormationStartPage.Title); return;
                case TrainingControl.Difficulty: LeaveHandbookTraining(FormationStartPage.Difficulty); return;
                case TrainingControl.LastStand: EnableHandbookSpecialty(FormationSpecialty.LastStand); return;
                case TrainingControl.Streak: EnableHandbookSpecialty(FormationSpecialty.StreakBonus); return;
                case TrainingControl.Reset: ResetHandbookTraining(); return;
                default: UpgradeHandbookTraining(); return;
            }
        }
    }
}
