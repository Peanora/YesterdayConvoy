using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const int BookEntriesPerPage = 3;
        static readonly Color GuideWash = new Color32(212, 190, 153, 104);
        static readonly Color GuideLightWash = new Color32(185, 157, 119, 62);
        static readonly FormationLineupGuide[] PrintedGuideOrder = FormationLineupGuideCatalog.All
            .OrderBy(g => g.Id switch { "snow-control" => 0, "mudrock-colossus" => 1, "black-snake-trenches" => 2, _ => 3 })
            .ToArray();
        static readonly string[] BookPopulationLabels = { "全部", "8人", "9人" };
        static readonly char[] SentenceEnds = { '。', '！', '？', '\n' };
        static readonly IReadOnlyDictionary<string, (string id, string label, float x, float y)[]> BookPositions =
            new Dictionary<string, (string, string, float, float)[]>
            {
                ["snow-control"] = new[] { ("M12", "雪怪术师", .20f, .28f), ("M14", "霜星", .40f, .66f), ("M13", "凿冰人", .79f, .43f) },
                ["mudrock-colossus"] = new[] { ("M24", "百夫长", .30f, .65f), ("M28", "泥岩", .64f, .58f), ("M27", "践行者", .78f, .19f) },
                ["black-snake-trenches"] = new[] { ("B15", "最后的圣愚", .19f, .31f), ("B24", "黑蛇", .43f, .61f), ("M29", "方阵战士", .78f, .42f) }
            };
        readonly Dictionary<int, GUIStyle> guideBookStyles = new();
        GUIStyle guideBookThumbInput;
        readonly List<FormationLineupGuide> lineupBookEntries = new();
        int lineupBookPage, lineupBookPopulation;

        static void GuideBookLabel(Rect rect, string text, int size, Color color, int weight = 400,
            TextAnchor alignment = TextAnchor.MiddleLeft, bool wrap = false) =>
            FormationPrint.Text(rect, text, size, color, weight >= 600, alignment, wrap);

        static bool GuideBookButton(Rect rect, string text, bool available = true, bool accent = false)
        {
            Fill(rect, GuideWash);
            if (accent) Fill(new Rect(rect.x, rect.yMax - 2, rect.width, 2), FormationPrint.Red);
            return FormationPrint.Action(rect, text, 15, accent ? FormationPrint.Red : FormationPrint.Ink,
                available, TextAnchor.MiddleCenter);
        }

        GUIStyle GuideBookBodyStyle(int size)
        {
            if (!guideBookStyles.TryGetValue(size, out var style))
            {
                style = Text(size, FormationPrint.Ink, TextAnchor.UpperLeft);
                style.wordWrap = true;
                guideBookStyles.Add(size, style);
            }
            return style;
        }

        Vector2 BeginGuideBookScroll(Rect viewport, Vector2 scroll, Rect content, bool dragBody = true)
        {
            float limit = Mathf.Max(0, content.height - viewport.height);
            scroll.y = Mathf.Clamp(scroll.y, 0, limit);
            if (limit > 0)
            {
                // Keep the finger/mouse target wide while printing only a six-pixel track.
                var hit = new Rect(viewport.xMax - 15, viewport.y + 2, 15, viewport.height - 4);
                var track = new Rect(hit.center.x - 3, hit.y, 6, hit.height);
                float thumbHeight = Mathf.Clamp(track.height * viewport.height / content.height, 18, track.height);
                guideBookThumbInput ??= new GUIStyle();
                guideBookThumbInput.fixedHeight = thumbHeight;
                guideBookThumbInput.fixedWidth = hit.width;
                scroll.y = GUI.VerticalSlider(hit, scroll.y, 0, limit, GUIStyle.none, guideBookThumbInput);
                var input = Event.current;
                if (GUI.enabled && input.type == EventType.ScrollWheel && hit.Contains(input.mousePosition))
                {
                    scroll.y = Mathf.Clamp(scroll.y + input.delta.y * 20, 0, limit);
                    input.Use();
                }
                if (input.type == EventType.Repaint)
                {
                    Fill(track, Color.Lerp(FormationPrint.Paper, FormationPrint.Rule, .34f));
                    float y = track.y + (track.height - thumbHeight) * scroll.y / limit;
                    Fill(new Rect(track.x, y, track.width, thumbHeight), FormationPrint.Blue);
                }
                viewport.width -= hit.width;
            }
            return dragBody ? ApprovedUi.BeginDragScrollView(viewport, scroll, content, GUIStyle.none) :
                GUI.BeginScrollView(viewport, scroll, content, false, false, GUIStyle.none, GUIStyle.none);
        }

        void RebuildLineupBookIndex()
        {
            lineupBookEntries.Clear();
            IReadOnlyList<FormationLineupGuide> source = lineupGuideShowCustom ? LineupGuides.Custom : PrintedGuideOrder;
            foreach (var guide in source)
                if (lineupBookPopulation == 0 || guide.FinalCards.Length == lineupBookPopulation)
                    lineupBookEntries.Add(guide);
        }

        void SwitchLineupGuideList(bool custom)
        {
            if (lineupGuideShowCustom == custom) return;
            lineupGuideShowCustom = custom;
            lineupBookPopulation = 0;
            RebuildLineupBookIndex();
            FocusLineupGuide(lineupBookEntries.FirstOrDefault()?.Id);
        }

        void SetLineupBookPopulation(int count)
        {
            if (lineupBookPopulation == count) return;
            lineupBookPopulation = count;
            RebuildLineupBookIndex();
            var guide = lineupBookEntries.Find(entry => entry.Id == lineupGuideViewed) ?? lineupBookEntries.FirstOrDefault();
            FocusLineupGuide(guide?.Id);
        }

        void TurnLineupBookPage(int delta)
        {
            int index = (lineupBookPage + delta) * BookEntriesPerPage;
            if (index >= 0 && index < lineupBookEntries.Count) FocusLineupGuide(lineupBookEntries[index].Id);
        }

        void DrawFormationLineupGuide(bool outsideRun)
        {
            FormationPrint.Page();
            if (outsideRun && lineupGuideDraft != null)
            {
                GuideBookLabel(new Rect(55, 14, 900, 42), "阵容攻略  /  编辑阵容", 28, FormationPrint.Ink, 700);
                DrawLineupGuideEditor(new Rect(52, 66, 1176, 617));
                return;
            }

            bool originalEnabled = GUI.enabled;
            bool modal = lineupGuideConfirmDelete || lineupGuideCharacter != null || lineupGuideItem != null;
            GUI.enabled = originalEnabled && !modal;
            if (FormationPrint.Action(new Rect(49, 16, 159, 43), outsideRun ? "‹  返回开始" : "‹  返回整备", 17, FormationPrint.Ink))
                BackFromFormationLineupGuide();
            FormationPrint.Image(new Rect(553, 18, 38, 38), "ink-guide");
            GuideBookLabel(new Rect(603, 10, 220, 55), outsideRun ? "阵容攻略" : "阵容选择", 30, FormationPrint.Ink, 700);
            if (outsideRun)
            {
                if (FormationPrint.Action(new Rect(1070, 18, 155, 38), "＋ 新建阵容", 15, FormationPrint.Red, true, TextAnchor.MiddleRight))
                    lineupGuideDraft = LineupGuides.CreateDraft();
            }
            else GuideBookLabel(new Rect(1013, 18, 211, 36), "战前整备", 15, FormationPrint.Blue, 650, TextAnchor.MiddleRight);
            FormationPrint.RuleLine(54, 65, 1172, 2);
            FormationPrint.RuleLine(54, 69, 1172);
            DrawLineupBookIndex(outsideRun);
            var guide = LineupGuides.Find(lineupGuideViewed);
            if (guide == null)
            {
                GuideBookLabel(new Rect(90, 231, 1100, 52), lineupGuideShowCustom ? "没有符合条件的自编阵容" : "没有符合条件的推荐阵容",
                    26, FormationPrint.Ink, 700, TextAnchor.MiddleCenter);
                string tip = lineupGuideShowCustom && !outsideRun ? "可在标题页新建阵容，或回到推荐阵容查阅。" :
                    "可切换人口筛选，或从推荐阵容复制后编辑。";
                GuideBookLabel(new Rect(90, 291, 1100, 45), tip, 16, FormationPrint.Muted, alignment: TextAnchor.MiddleCenter);
            }
            else DrawLineupBookSpread(guide, outsideRun);
            FormationPrint.RuleLine(54, 665, 1172);
            GuideBookLabel(new Rect(55, 672, 400, 30), "昨日圆车 · 战前手册", 12, FormationPrint.Muted);
            GuideBookLabel(new Rect(827, 672, 397, 30), lineupGuideShowCustom ? $"自编阵容 · {LineupGuides.Custom.Count} 套" :
                $"推荐阵容 · {PrintedGuideOrder.Length} 套", 12, FormationPrint.Muted, alignment: TextAnchor.MiddleRight);
            GUI.enabled = originalEnabled;
            if (guide == null || !modal) return;
            Fill(BattleRect, new Color32(37, 32, 26, 158));
            if (lineupGuideConfirmDelete) DrawLineupGuideDeleteConfirmation(guide);
            else DrawLineupBookModal(guide, outsideRun);
        }

        void DrawLineupBookIndex(bool outsideRun)
        {
            if (FormationPrint.Action(new Rect(52, 78, 78, 34), "推荐阵容", 16,
                lineupGuideShowCustom ? FormationPrint.Muted : FormationPrint.Red)) SwitchLineupGuideList(false);
            if (FormationPrint.Action(new Rect(134, 78, 80, 34), "我的阵容", 16,
                lineupGuideShowCustom ? FormationPrint.Red : FormationPrint.Muted)) SwitchLineupGuideList(true);
            for (int i = 0; i < BookPopulationLabels.Length; i++)
            {
                int population = i == 0 ? 0 : 7 + i;
                var rect = new Rect(219 + i * 42, 79, 39, 33);
                bool current = population == lineupBookPopulation;
                if (FormationPrint.Action(rect, BookPopulationLabels[i], 14, current ? FormationPrint.Red : FormationPrint.Muted,
                    true, TextAnchor.MiddleCenter)) SetLineupBookPopulation(population);
                if (current) Fill(new Rect(rect.x + 6, 107, rect.width - 12, 1), FormationPrint.Red);
            }

            int pages = Mathf.Max(1, Mathf.CeilToInt(lineupBookEntries.Count / (float)BookEntriesPerPage));
            for (int slot = 0; slot < BookEntriesPerPage; slot++)
            {
                int index = lineupBookPage * BookEntriesPerPage + slot;
                if (index >= lineupBookEntries.Count) break;
                var guide = lineupBookEntries[index];
                var rect = new Rect(357 + slot * 250, 75, 249, 40);
                Fill(new Rect(rect.x, 81, 1, 23), GuideLightWash);
                bool current = guide.Id == lineupGuideViewed;
                if (current && !outsideRun)
                {
                    Fill(new Rect(rect.x + 6, 79, 3, 28), FormationPrint.Red);
                    Fill(new Rect(rect.x + 45, 113, rect.width - 78, 2), FormationPrint.Red);
                }
                GuideBookLabel(new Rect(rect.x + 6, 75, 237, 23), ShortGuideName(guide.Name, 16), 15,
                    current ? FormationPrint.Red : FormationPrint.Ink, 700, TextAnchor.MiddleCenter);
                bool selected = guide.Id == LineupGuides.SelectedId;
                GuideBookLabel(new Rect(rect.x + 6, 96, 237, 17), selected ? "已选用" : $"{guide.FinalCards.Length} 人成型",
                    11, selected ? FormationPrint.Red : FormationPrint.Muted, alignment: TextAnchor.MiddleCenter);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) FocusLineupGuide(guide.Id);
            }

            if (FormationPrint.Action(new Rect(1110, 77, 33, 36), "‹", 25, FormationPrint.Red, lineupBookPage > 0,
                TextAnchor.MiddleCenter)) TurnLineupBookPage(-1);
            GuideBookLabel(new Rect(1140, 79, 49, 33), $"{lineupBookPage + 1}/{pages}", 14, FormationPrint.Muted,
                alignment: TextAnchor.MiddleCenter);
            if (FormationPrint.Action(new Rect(1188, 77, 36, 36), "›", 25, FormationPrint.Red, lineupBookPage + 1 < pages,
                TextAnchor.MiddleCenter)) TurnLineupBookPage(1);
            FormationPrint.RuleLine(54, 116, 1172);
        }

        void DrawLineupBookSpread(FormationLineupGuide guide, bool outsideRun)
        {
            var carry = FormationCampaignRules.Find(guide.FinalCards[0]);
            if (carry == null) return;
            Fill(new Rect(486, 117, 5, 547), GuideLightWash);
            Fill(new Rect(491, 117, 1, 547), FormationPrint.Rule);
            DrawLineupBookCover(guide, carry, outsideRun);
            for (int i = 0; i < GuideSections.Length; i++)
            {
                var tab = new Rect(520 + i * 145, 124, 130, 35);
                bool active = lineupGuideSection == i;
                if (FormationPrint.Action(tab, GuideSections[i], 20, active ? FormationPrint.Red : FormationPrint.Muted))
                {
                    lineupGuideSection = i;
                    lineupGuideDetailScroll = Vector2.zero;
                }
                if (active) Fill(new Rect(tab.x, 159, Mathf.Min(108, GuideSections[i].Length * 22), outsideRun ? 2 : 3), FormationPrint.Red);
            }
            FormationPrint.RuleLine(520, 162, 706);
            if (lineupGuideSection == 2) DrawLineupBookStrategy(guide);
            else DrawLineupBookRoster(guide, outsideRun);
        }

        static string GuideFirstSentence(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return string.Empty;
            int end = text.IndexOfAny(SentenceEnds);
            return end < 0 ? text : text.Substring(0, end + 1);
        }

        void DrawLineupBookCover(FormationLineupGuide guide, FormationCampaignRules.UnitDefinition carry, bool outsideRun)
        {
            string title, traits, tactic, opening;
            switch (guide.Id)
            {
                case "snow-control":
                    title = "冻结控场"; traits = "4 雪怪   /   4 爆破"; tactic = "凿冰人先接敌，霜星与雪怪术师从同侧铺开寒冷。";
                    opening = "雪怪狙击手、W、游击队传令兵"; break;
                case "mudrock-colossus":
                    title = "巨像养成"; traits = "泥岩小队   /   6 萨卡兹"; tactic = "先让践行者穿坦装，掷能者组长到场后一起培养巨像。";
                    opening = "宿主士兵、W，4 级找践行者"; break;
                case "black-snake-trenches":
                    title = "战壕法伤"; traits = "接棒   /   同频"; tactic = "黑蛇与最后的圣愚站同一侧，让战壕和国度覆盖同一批守军。";
                    opening = "W、方阵战士、逐火战士"; break;
                default:
                    title = lineupGuideShowCustom ? "自编阵容" : "推荐阵容";
                    traits = string.Join("   /   ", carry.Factions.Concat(carry.Styles));
                    tactic = GuideFirstSentence(string.IsNullOrWhiteSpace(guide.Positioning) ? guide.Operation : guide.Positioning);
                    opening = string.Join("、", guide.TransitionCards.Take(3).Select(id => FormationCampaignRules.Find(id)?.Name));
                    break;
            }
            GuideBookLabel(new Rect(71, 132, 402, 25), $"{title}   /   {guide.FinalCards.Length} 人成型", 14, FormationPrint.Blue, 650);
            int size = guide.Name.Length > 32 ? 19 : guide.Name.Length > 16 ? 23 : guide.Name.Length > 10 ? 29 : 37;
            GuideBookLabel(new Rect(69, 154, 403, 62), guide.Name, size, FormationPrint.Ink, 700, TextAnchor.UpperLeft, true);
            string portrait = carry.Id switch { "M14" => "lead-snow", "M28" => "lead-mudrock", "B24" => "lead-trench", _ => null };
            var imageRect = new Rect(81, 211, 375, 303);
            if (portrait != null && FormationPrint.Asset(portrait) != null) FormationPrint.Image(imageRect, portrait);
            else DrawFormationPortrait(imageRect, carry.CardId);
            GuideBookLabel(new Rect(70, 454, 115, 23), "主C", 14, FormationPrint.Red, 700);
            GuideBookLabel(new Rect(69, 474, 145, 35), carry.Name, carry.Name.Length > 7 ? 15 : 20, FormationPrint.Blue, 700);
            if (GUI.Button(imageRect, GUIContent.none, GUIStyle.none))
            {
                OpenLineupGuideCharacter(carry.Id);
                lineupGuideCharacterFinal = true;
            }
            GuideBookLabel(new Rect(71, 520, 401, 25), traits, 15, FormationPrint.Blue, 650);
            GuideBookLabel(new Rect(71, 546, 398, 47), ShortGuideName(tactic, 49), 16, FormationPrint.Ink, 700,
                TextAnchor.UpperLeft, true);
            if (!string.IsNullOrWhiteSpace(opening))
            {
                GuideBookLabel(new Rect(71, 594, 72, 22), "前期过渡", 14, FormationPrint.Red, 700);
                GuideBookLabel(new Rect(150, 594, 313, 23), ShortGuideName(opening, 22), 14, FormationPrint.Muted);
            }
            if (!outsideRun)
            {
                bool applied = guide.Id == LineupGuides.SelectedId;
                GuideBookLabel(new Rect(71, 621, 214, 32), applied ? "商店已显示成型与过渡推荐" : "战前整备", 13, FormationPrint.Muted);
                if (FormationPrint.Action(new Rect(327, 620, 138, 32), applied ? "取消选用" : "选用这套", true, !applied, FormationPrint.Red))
                    ApplyFormationLineupGuide(applied ? null : guide.Id);
            }
            else
            {
                if (lineupGuideShowCustom && FormationPrint.Action(new Rect(70, 620, 90, 32), "删除阵容", 14, FormationPrint.Red))
                    lineupGuideConfirmDelete = true;
                if (FormationPrint.Action(new Rect(295, 620, 170, 32), lineupGuideShowCustom ? "编辑阵容 ›" : "复制为自编 ›",
                    15, FormationPrint.Red, true, TextAnchor.MiddleRight)) lineupGuideDraft = LineupGuides.CreateDraft(guide);
            }
        }

        void DrawLineupBookRoster(FormationLineupGuide guide, bool outsideRun)
        {
            bool final = lineupGuideSection == 0;
            string[] ids = final ? guide.FinalCards : guide.TransitionCards;
            GuideBookLabel(new Rect(522, 169, 464, 25), $"{(final ? "成型阵容" : "过渡阵容")}   {ids.Length} 人", 15, FormationPrint.Blue, 650);
            GuideBookLabel(new Rect(1004, 169, 218, 25), "★ 推荐星级", 12, FormationPrint.Muted, alignment: TextAnchor.MiddleRight);
            var viewport = new Rect(519, 196, 709, 460);
            int columns = Math.Clamp((ids.Length + 1) / 2, 3, 5);
            int rows = (ids.Length + columns - 1) / columns;
            const float rowHeight = 151, width = 687;
            var bodyStyle = GuideBookBodyStyle(16);
            string note = final ? guide.Equipment : guide.Transition;
            float noteHeight = string.IsNullOrWhiteSpace(note) ? 0 : bodyStyle.CalcHeight(new GUIContent(note), width - 6) + 35;
            float rosterHeight = Mathf.Max(rows * rowHeight, 40);
            var loadouts = final ? guide.Loadouts : null;
            float gearHeight = (loadouts?.Count(l => l?.ItemKeys?.Length > 0) ?? 0) * 57;
            lineupGuideDetailScroll = BeginGuideBookScroll(viewport, lineupGuideDetailScroll,
                new Rect(0, 0, width, rosterHeight + gearHeight + noteHeight + 11));
            try
            {
                if (ids.Length == 0) GuideBookLabel(new Rect(4, 0, width, 35), "尚未填写过渡角色", 15, FormationPrint.Muted);
                for (int i = 0; i < ids.Length; i++)
                {
                    var unit = FormationCampaignRules.Find(ids[i]);
                    if (unit == null) continue;
                    float w = width / columns;
                    var card = new Rect(i % columns * w, i / columns * rowHeight, w - 3, rowHeight - 1);
                    int stars = guide.RecommendedStars(unit.Id, final);
                    DrawLineupBookMember(card, unit, guide.LoadoutFor(unit.Id), stars, final && i == 0, outsideRun);
                }
                float y = rosterHeight + 5;
                if (loadouts != null)
                    foreach (var loadout in loadouts)
                    {
                        if (loadout?.ItemKeys == null || loadout.ItemKeys.Length == 0) continue;
                        DrawLineupBookLoadout(y, width, loadout, loadout.CardId == guide.FinalCards[0]);
                        y += 57;
                    }
                if (noteHeight > 0)
                {
                    FormationPrint.RuleLine(0, y, width);
                    GuideBookLabel(new Rect(3, y + 3, width, 23), final ? "配装说明" : "过渡换人", 16, FormationPrint.Red, 650);
                    GUI.Label(new Rect(3, y + 29, width - 6, noteHeight - 29), note, bodyStyle);
                }
            }
            finally { GUI.EndScrollView(); }
        }

        static string GuideRole(string note, string fallback)
        {
            if (string.IsNullOrWhiteSpace(note)) return fallback;
            int end = note.IndexOf('，');
            return end > 0 && end <= 8 ? note.Substring(0, end) : fallback;
        }

        void DrawLineupBookMember(Rect card, FormationCampaignRules.UnitDefinition unit, FormationGuideLoadout loadout,
            int stars, bool carry, bool outsideRun)
        {
            DrawFormationPortrait(new Rect(card.x + 4, card.y + 1, card.width - 8, 92), unit.CardId);
            Fill(new Rect(card.x + card.width * .17f, card.y + 94, card.width * .66f, 1), GuideLightWash);
            GuideBookLabel(new Rect(card.x, card.y + 96, card.width, 24), unit.Name, unit.Name.Length > 8 ? 12 : 16,
                carry ? FormationPrint.Red : FormationPrint.Ink, 700, TextAnchor.MiddleCenter);
            GuideBookLabel(new Rect(card.x, card.y + 119, card.width, 16), $"{GuideUnitCost(unit, outsideRun)}费   {new string('★', stars)}",
                12, FormationPrint.Red, alignment: TextAnchor.MiddleCenter);
            GuideBookLabel(new Rect(card.x, card.y + 134, card.width, 16), carry ? "主C" : GuideRole(loadout?.Note, unit.Role),
                12, FormationPrint.Blue, alignment: TextAnchor.MiddleCenter);
            if (GUI.Button(card, GUIContent.none, GUIStyle.none)) OpenLineupGuideCharacter(unit.Id);
        }

        void DrawLineupBookLoadout(float y, float width, FormationGuideLoadout loadout, bool carry)
        {
            FormationPrint.RuleLine(0, y, width, carry ? 2 : 1);
            GuideBookLabel(new Rect(3, y + 5, 128, 23), carry ? "主C 配装" : GuideRole(loadout.Note, "推荐") + "配装",
                16, FormationPrint.Ink, 700);
            GuideBookLabel(new Rect(3, y + 28, 131, 20), FormationCampaignRules.Find(loadout.CardId)?.Name ?? loadout.CardId,
                12, FormationPrint.Muted);
            float col = (width - 139) / 3;
            for (int i = 0; i < loadout.ItemKeys.Length && i < 3; i++)
            {
                string key = loadout.ItemKeys[i];
                var rect = new Rect(139 + i * col, y + 4, col - 3, 49);
                DrawSupplyItem(new Rect(rect.x, rect.y + 6, 34, 34), key);
                GuideBookLabel(new Rect(rect.x + 39, rect.y, rect.width - 39, 25), FormationCampaignRun.ItemName(key),
                    14, FormationPrint.Ink, 700);
                string hint = key switch
                {
                    "CF" => "提前开出主技", "AF" => "多目标叠能力强度", "FF" => "每四次主技重演",
                    "DD" => "受击叠护甲与法抗", "EE" => "跨节点叠最大生命", "CE" => "有效治疗后回技力",
                    "AE" => "承受伤害后叠攻击", _ => "查看装备效果"
                };
                GuideBookLabel(new Rect(rect.x + 39, rect.y + 24, rect.width - 39, 20), hint, 12, FormationPrint.Muted);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) lineupGuideItem = key;
            }
        }

        void DrawLineupBookStrategy(FormationLineupGuide guide)
        {
            float top = 177;
            if (BookPositions.TryGetValue(guide.Id, out var positions))
            {
                GuideBookLabel(new Rect(524, top, 305, 26), "相对站位示意", 17, FormationPrint.Ink, 700);
                GuideBookLabel(new Rect(1009, top, 209, 26), "守军方向 →", 13, FormationPrint.Muted, alignment: TextAnchor.MiddleRight);
                var map = new Rect(524, top + 30, 693, 94);
                Fill(map, GuideWash);
                for (int i = 1; i < 12; i++) Fill(new Rect(map.x + map.width * i / 12, map.y, 1, map.height), GuideLightWash);
                for (int i = 1; i < 4; i++) Fill(new Rect(map.x, map.y + map.height * i / 4, map.width, 1), GuideLightWash);
                foreach (var slot in positions)
                {
                    float x = map.x + slot.x * map.width - 31;
                    float y = map.y + slot.y * 40;
                    DrawFormationPortrait(new Rect(x, y, 62, 48), FormationCampaignRules.Find(slot.id).CardId);
                    GuideBookLabel(new Rect(x - 24, y + 46, 110, 18), slot.label, 12, FormationPrint.Ink, 650, TextAnchor.MiddleCenter);
                }
                top = map.yMax + 12;
            }
            DrawGuideWriting(new Rect(525, top, 700, 650 - top), ("搜牌与升人口", guide.Operation),
                ("布阵与搭档", guide.Positioning), ("来牌后怎么变", guide.NextSteps));
        }

        void DrawLineupBookModal(FormationLineupGuide guide, bool outsideRun)
        {
            var panel = new Rect(224, 97, 832, 525);
            Fill(panel, FormationPrint.Paper);
            ApprovedUi.Border(panel, FormationPrint.Ink);
            var unit = FormationCampaignRules.Find(lineupGuideCharacter);
            if (lineupGuideItem != null)
            {
                string key = lineupGuideItem;
                DrawSupplyItem(new Rect(263, 144, 83, 83), key);
                GuideBookLabel(new Rect(367, 147, 507, 30), "推荐装备", 16, FormationPrint.Blue, 650);
                GuideBookLabel(new Rect(367, 176, 535, 49), FormationCampaignRun.ItemName(key), 31, FormationPrint.Ink, 700);
                FormationPrint.RuleLine(263, 245, 748);
                GuideBookLabel(new Rect(263, 258, 744, 34), "装备效果", 20, FormationPrint.Red, 700);
                GuideBookLabel(new Rect(263, 307, 744, 257), CampaignItemDescription(key), 20, FormationPrint.Ink, 400,
                    TextAnchor.UpperLeft, true);
            }
            else if (unit != null) DrawGuideCharacterDetails(panel, guide, unit, outsideRun);
            if (FormationPrint.Action(new Rect(891, 110, 148, 34),
                lineupGuideItem != null && unit != null ? "‹ 返回角色" : "‹ 返回阵容", 16, FormationPrint.Red, true, TextAnchor.MiddleRight))
                BackFromFormationLineupGuide();
        }
    }
}
