using System;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Rect DifficultyMap = new(68, 172, 805, 283);
        static readonly Rect DifficultyIndex = new(943, 177, 269, 245);
        static readonly string[] DifficultyMapViews = { "地形绘图", "棋盘全览", "战前近景" };
        const float DifficultyIndexPitch = 49f;
        const float DifficultyInputScale = FormationDifficultyRail.RowPitch / DifficultyIndexPitch;

        readonly FormationDifficultyRail formationDifficultyRail = new();
        int formationDifficultyMapView;
        int formationDifficultyPointer;
        AudioSource formationDifficultyTickAudio;
        double lastFormationDifficultyTick = double.NegativeInfinity;

        void DrawFormationStartConsole()
        {
            if (formationStartPage == FormationStartPage.Training)
            {
                DrawFormationHandbookTraining();
                return;
            }

            FormationPrint.Page();
            if (FormationPrint.Action(new Rect(68, 9, 105, 36), "‹ 返回标题", 14, FormationPrint.Blue))
            {
                CancelFormationDifficultyPointer();
                formationStartPage = FormationStartPage.Title;
                return;
            }
            if (FormationPrint.Action(new Rect(978, 9, 108, 36), "执棋者 ↗", 14,
                FormationPrint.Red, true, TextAnchor.MiddleRight))
            {
                CancelFormationDifficultyPointer();
                formationStartPage = FormationStartPage.Commander;
                return;
            }
            if (FormationPrint.Action(new Rect(1097, 9, 115, 36), "属性加点 ↗", 14,
                FormationPrint.Blue, align: TextAnchor.MiddleRight))
            {
                CancelFormationDifficultyPointer();
                formationStartPage = FormationStartPage.Training;
                return;
            }

            FormationPrint.Text(new Rect(68, 54, 580, 64), "选择难度", 51, FormationPrint.Ink, true);
            DrawDifficultyMap();
            DrawDifficultyIndex();
            int tier = formationDifficultyRail.SelectedTier;
            DrawDifficultyReadings(FormationDifficulty.Get(tier), FormationProgress.RecordFor(tier));
            DrawDifficultyLaunch(tier);
            FormationPrint.Text(new Rect(68, 676, 250, 26), "昨日圆车", 12, FormationPrint.Muted);
            FormationPrint.Text(new Rect(914, 676, 298, 26), $"已开放难度 {FormationProgress.HighestUnlocked:00} / {FormationDifficulty.MaxLevel}",
                12, FormationPrint.Muted, align: TextAnchor.MiddleRight);
        }

        void DrawDifficultyMap()
        {
            var input = Event.current;
            if (GUI.enabled && input.type == EventType.KeyDown && input.keyCode == KeyCode.Tab)
            {
                int step = input.shift ? -1 : 1;
                int count = DifficultyMapViews.Length;
                formationDifficultyMapView = (formationDifficultyMapView + step + count) % count;
                input.Use();
            }
            FormationPrint.Text(new Rect(68, 130, 126, 36), "同源石谷", 27, FormationPrint.Ink, true);
            FormationPrint.Text(new Rect(200, 140, 355, 25), "三个位面挑战 · 位面随机抽图", 13, FormationPrint.Muted);

            string source;
            switch (formationDifficultyMapView)
            {
                case 1:
                    FormationPrint.Image(new Rect(96, DifficultyMap.y, 749, DifficultyMap.height), "canyon-table");
                    source = "游戏内缩略图";
                    break;
                case 2:
                    var picture = FormationPrint.Asset("canyon-preparation");
                    if (picture != null)
                    {
                        // The approved crop keeps the guard heads near the top of the scouting photograph.
                        float height = DifficultyMap.width * picture.height / picture.width;
                        GUI.BeginGroup(DifficultyMap);
                        GUI.DrawTexture(new Rect(0, (DifficultyMap.height - height) * .19f, DifficultyMap.width, height), picture);
                        GUI.EndGroup();
                    }
                    source = "实机截图";
                    break;
                default:
                    FormationPrint.Image(DifficultyMap, "canyon-print");
                    source = "绘制示意";
                    break;
            }

            for (int view = 0; view < DifficultyMapViews.Length; view++)
            {
                var tab = new Rect(68 + view * 81, 461, 70, 36);
                bool active = view == formationDifficultyMapView;
                if (FormationPrint.Action(tab, DifficultyMapViews[view], 14, active ? FormationPrint.Red : FormationPrint.Blue))
                    formationDifficultyMapView = view;
                if (active && Event.current.type == EventType.Repaint)
                    DrawDecisionLine(new Vector2(tab.x, 493), new Vector2(tab.x + 57, 491), FormationPrint.Red, 1.8f);
            }
            FormationPrint.Text(new Rect(324, 464, 152, 30), "Tab 切换视图", 12, FormationPrint.Muted);
            FormationPrint.Text(new Rect(668, 464, 205, 30), source, 12, FormationPrint.Muted, align: TextAnchor.MiddleRight);
        }

        static void DrawDifficultyReadings(FormationDifficultyLevel rules, FormationDifficultyRecord record)
        {
            FormationPrint.RuleLine(68, 510, 805);
            DrawDifficultyReading(68, "守军生命", FormattableString.Invariant($"×{rules.HealthMultiplier:0.00}"));
            DrawDifficultyReading(340, "守军攻击", FormattableString.Invariant($"×{rules.AttackMultiplier:0.00}"));
            DrawDifficultyReading(611, "负面标签", rules.TagCount == 0 ? "无"
                : $"{rules.TagCount} 条 · {StartStrengthNames[rules.Strength]}");

            if (record?.BestGrade != null)
                FormationPrint.Text(new Rect(68, 594, 805, 24),
                    $"最佳评级 {record.BestGrade}　剩余队伍生命 {record.BestSquadHP}　已获 {record.BestPoints} 点", 14, FormationPrint.Blue);
            if (record?.LastTags.Count > 0)
                FormationPrint.Text(new Rect(68, 622, 805, 45), "上局标签　" + string.Join("、", record.LastTags),
                    13, FormationPrint.Muted, align: TextAnchor.UpperLeft, wrap: true);
        }

        static void DrawDifficultyReading(float x, string caption, string value)
        {
            FormationPrint.Text(new Rect(x, 523, 254, 23), caption, 14, FormationPrint.Blue, true);
            FormationPrint.Text(new Rect(x, 545, 254, 43), value, 32, FormationPrint.Ink, true);
        }

        void DrawDifficultyIndex()
        {
            HandleFormationDifficultyPointer();
            FormationPrint.Text(new Rect(943, 130, 170, 37), "挑战档位", 27, FormationPrint.Ink, true);
            FormationPrint.Text(new Rect(1112, 136, 100, 31), $"共 {FormationDifficulty.MaxLevel} 档",
                13, FormationPrint.Muted, align: TextAnchor.MiddleRight);

            // Keep the original inertia in logical rail coordinates while printing the five rows at handbook scale.
            var clip = new Rect(DifficultyIndex.x - 16, DifficultyIndex.y, DifficultyIndex.width + 16, DifficultyIndex.height);
            GUI.BeginGroup(clip);
            for (int tier = FormationDifficulty.MaxLevel; tier >= 1; tier--)
            {
                float index = FormationDifficulty.MaxLevel - tier - formationDifficultyRail.Offset / FormationDifficultyRail.RowPitch;
                float center = clip.height * .5f + index * DifficultyIndexPitch;
                var row = new Rect(16, center - DifficultyIndexPitch * .5f, DifficultyIndex.width, DifficultyIndexPitch);
                if (row.yMax <= 0 || row.y >= clip.height) continue;

                bool active = tier == formationDifficultyRail.SelectedTier;
                bool hover = GUI.enabled && row.Contains(Event.current.mousePosition);
                Color ink = active || hover ? FormationPrint.Red : FormationPrint.Muted;
                if (Event.current.type == EventType.Repaint)
                {
                    if (active) DrawDifficultyCircle(new Vector2(60, center));
                    else FormationPrint.RuleLine(36, row.yMax - 1, row.width * .68f);
                }
                FormationPrint.Text(new Rect(28, row.y, 66, row.height), $"{tier:00}",
                    active ? 37 : 25, ink, active, TextAnchor.MiddleCenter);
                string grade = FormationProgress.RecordFor(tier)?.BestGrade;
                string state = grade != null ? $"已通关 · {grade}" : FormationProgress.CanPlay(tier) ? "已开放" : "未解锁";
                FormationPrint.Text(new Rect(115, row.y, clip.width - 115, row.height), state,
                    14, ink, align: TextAnchor.MiddleRight);
            }
            GUI.EndGroup();
            FormationPrint.Text(new Rect(913, 424, 299, 28), "拖动、滚轮或 ↑ ↓ 选档", 12,
                FormationPrint.Muted, align: TextAnchor.MiddleRight);
        }

        static void DrawDifficultyCircle(Vector2 center)
        {
            const int segments = 32;
            Vector2 Point(int step)
            {
                float angle = 2 * Mathf.PI * step / segments;
                float x = 34f * Mathf.Cos(angle);
                return center + new Vector2(x, 18f * Mathf.Sin(angle) - .12f * x);
            }
            var previous = Point(0);
            for (int step = 1; step <= segments; step++)
            {
                var next = Point(step);
                DrawDecisionLine(previous, next, FormationPrint.Red, step <= segments / 2 ? 2 : 1.5f);
                previous = next;
            }
            var tip = center + new Vector2(-35, 1);
            DrawDecisionLine(tip + new Vector2(-16, 3), tip, FormationPrint.Red, 1.7f);
            DrawDecisionLine(tip + new Vector2(-6, -2), tip, FormationPrint.Red, 1.7f);
        }

        void DrawDifficultyLaunch(int tier)
        {
            bool available = FormationProgress.CanPlay(tier);
            var launch = new Rect(942, 470, 211, 58);
            var previous = GUI.color;
            if (!available) GUI.color = new Color(1, 1, 1, .4f);
            FormationPrint.Image(new Rect(943, 471, 57, 55), "ink-start");
            GUI.color = previous;
            FormationPrint.Text(new Rect(1009, 474, 177, 52), available ? "进入挑战" : "尚未解锁",
                27, available ? FormationPrint.Red : FormationPrint.Muted, true);
            if (available && launch.Contains(Event.current.mousePosition))
                FormationPrint.RuleLine(1009, 523, 106);
            if (available && GUI.Button(launch, GUIContent.none, GUIStyle.none))
            {
                LaunchFormationDifficulty(tier);
                return;
            }

            bool cleared = FormationProgress.RecordFor(tier)?.BestGrade != null;
            string note = !available ? $"通关难度 {tier - 1:00} 后解锁" : cleared
                ? $"难度 {tier:00} 已通关" : $"已开放难度 {tier:00}，尚未通关";
            FormationPrint.Text(new Rect(943, 534, 269, 26), note, 13, FormationPrint.Muted);
            if (available)
            {
                string next = !cleared && tier < FormationDifficulty.MaxLevel ? $"通关后解锁难度 {tier + 1:00}"
                    : "通关后按剩余队伍生命发放属性点";
                FormationPrint.Text(new Rect(943, 563, 269, 30), next, 13, FormationPrint.Muted, wrap: true);
            }

            // Compact selected Commander card on Difficulty screen for 1-click switching
            var cmdDef = FormationCommanderCatalog.Find(SelectedStartCommander);
            var cmdRow = new Rect(943, 602, 269, 54);
            bool cmdHover = GUI.enabled && cmdRow.Contains(Event.current.mousePosition);
            TrackFormationUiHover("diff-cmd-card", cmdRow, GUI.enabled);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(cmdRow, cmdHover ? new Color(0.95f, 0.90f, 0.80f, 0.95f) : new Color(0.97f, 0.94f, 0.88f, 0.84f));
                ApprovedUi.Border(cmdRow, cmdHover ? FormationPrint.Red : new Color(0.10f, 0.15f, 0.21f, 0.45f), 1.5f);
                if (cmdDef != null)
                {
                    var hudTex = FormationCommanderArt.Hud(cmdDef.Id);
                    if (hudTex != null) GUI.DrawTexture(new Rect(cmdRow.x + 5, cmdRow.y + 5, 44, 44), hudTex, ScaleMode.ScaleAndCrop);
                    ApprovedUi.Border(new Rect(cmdRow.x + 5, cmdRow.y + 5, 44, 44), FormationPrint.Ink);
                }
            }
            FormationPrint.Text(new Rect(cmdRow.x + 58, cmdRow.y + 6, 150, 18), "本局执棋者", 11, FormationPrint.Muted);
            FormationPrint.Text(new Rect(cmdRow.x + 58, cmdRow.y + 24, 154, 24), cmdDef?.Name ?? "未选择", 16, FormationPrint.Ink, true);
            FormationPrint.Text(new Rect(cmdRow.xMax - 68, cmdRow.y, 60, cmdRow.height), "更换 ›", 13, FormationPrint.Red, true, TextAnchor.MiddleRight);
            if (GUI.Button(cmdRow, GUIContent.none, GUIStyle.none))
            {
                CancelFormationDifficultyPointer();
                PlayFormationUiSound(FormationUiSound.Click);
                formationStartPage = FormationStartPage.Commander;
            }
        }

        void HandleFormationDifficultyPointer()
        {
            var input = Event.current;
            var position = input.mousePosition;
            bool inside = DifficultyIndex.Contains(position);
            int control = GUIUtility.GetControlID(FocusType.Passive, DifficultyIndex);
            if (!GUI.enabled) return;
            int previousTier = formationDifficultyRail.SelectedTier;
            switch (input.type)
            {
                case EventType.MouseDown when input.button == 0 && inside && GUIUtility.hotControl == 0:
                    GUIUtility.hotControl = formationDifficultyPointer = control;
                    formationDifficultyRail.BeginPointer(position.y * DifficultyInputScale, Time.realtimeSinceStartupAsDouble);
                    input.Use();
                    break;
                case EventType.MouseDrag when formationDifficultyPointer == control:
                    formationDifficultyRail.MovePointer(position.y * DifficultyInputScale, Time.realtimeSinceStartupAsDouble);
                    input.Use();
                    break;
                case EventType.MouseUp when input.button == 0 && formationDifficultyPointer == control:
                    GUIUtility.hotControl = formationDifficultyPointer = 0;
                    if (!formationDifficultyRail.EndPointer(Time.realtimeSinceStartupAsDouble, allowMomentum: true) && inside)
                    {
                        int tier = formationDifficultyRail.TierAt((position.y - DifficultyIndex.center.y) * DifficultyInputScale);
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
    }
}
