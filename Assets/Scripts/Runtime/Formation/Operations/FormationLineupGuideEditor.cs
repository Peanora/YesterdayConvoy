using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Color LineupEditorField = new Color32(255, 239, 212, 255);
        static readonly Color LineupEditorRow = new Color32(217, 195, 159, 255);
        static readonly FormationCampaignRules.UnitDefinition[] LineupEditorUnits = FormationCampaignRules.AllUnits
            .OrderBy(unit => unit.Cost).ThenBy(unit => unit.Name, StringComparer.Ordinal).ToArray();
        static readonly string[] LineupEditorEquipment = FormationCampaignRules.AllItems.Select(item => item.Id)
            .Concat(FormationCampaignRules.AllComponents.Select(item => item.Id))
            .Concat(FormationCampaignRules.AllPopulationItems.Select(item => item.Id))
            .Concat(FormationCampaignRun.BadgeTraits.Select(trait => "徽章:" + trait))
            .ToArray();

        FormationLineupGuide lineupEditorActiveDraft;
        GUIStyle lineupEditorFieldStyle;
        GUIStyle lineupEditorAreaStyle;
        Vector2 lineupEditorRosterScroll;
        Vector2 lineupEditorPoolScroll;
        Vector2 lineupEditorNotesScroll;
        Vector2 lineupEditorGearScroll;
        string lineupEditorSearch = string.Empty;
        string lineupEditorError = string.Empty;
        bool lineupEditorTransition;
        bool lineupEditorPickingGear;
        string lineupEditorGearOwner;

        void DrawLineupGuideEditor(Rect area)
        {
            var draft = lineupGuideDraft;
            if (draft == null) return;
            if (!ReferenceEquals(draft, lineupEditorActiveDraft))
            {
                lineupEditorActiveDraft = draft;
                lineupEditorRosterScroll = Vector2.zero;
                lineupEditorPoolScroll = Vector2.zero;
                lineupEditorNotesScroll = Vector2.zero;
                lineupEditorGearScroll = Vector2.zero;
                lineupEditorSearch = string.Empty;
                lineupEditorError = string.Empty;
                lineupEditorTransition = false;
                lineupEditorPickingGear = false;
                lineupEditorGearOwner = null;
            }

            Fill(area, FormationPrint.Paper);
            ApprovedUi.Border(area, FormationPrint.Rule);
            Fill(new Rect(area.x, area.y, area.width, 2), FormationPrint.Red);
            float left = area.x + 16;
            float right = area.xMax - 16;
            float nameY = area.y + 16;
            GuideBookLabel(new Rect(left, nameY, 92, 36), "攻略名称", 16, FormationPrint.Red, 650);
            draft.Name = LineupEditorInput(new Rect(left + 96, nameY, right - left - 96, 36), draft.Name,
                FormationLineupGuideLibrary.MaxNameLength, "输入攻略名称");

            float contentY = nameY + 50;
            float contentHeight = area.yMax - contentY - 66;
            float rosterWidth = (right - left - 14) * .43f;
            var roster = new Rect(left, contentY, rosterWidth, contentHeight);
            var notes = new Rect(roster.xMax + 14, contentY, right - roster.xMax - 14, contentHeight);
            DrawLineupEditorRoster(roster, draft);
            DrawLineupEditorNotes(notes, draft);

            float footerY = area.yMax - 51;
            bool validName = !string.IsNullOrWhiteSpace(draft.Name);
            bool canSave = validName && draft.FinalCards.Length > 0;
            string validation = !validName ? "填写攻略名称后可保存" :
                draft.FinalCards.Length == 0 ? "至少加入一名成型角色" : lineupEditorError;
            if (!string.IsNullOrEmpty(validation))
                GuideBookLabel(new Rect(left, footerY, right - left - 234, 38), validation, 15, FormationPrint.Muted);
            if (GuideBookButton(new Rect(right - 218, footerY, 94, 38), "取消"))
            {
                CloseLineupGuideEditor(null);
                return;
            }
            if (!GuideBookButton(new Rect(right - 114, footerY, 114, 38), "保存攻略", canSave, accent: true)) return;
            if (lineupGuideLibrary.SaveCustom(draft)) CloseLineupGuideEditor(draft.Id);
            else lineupEditorError = "无法保存这套攻略，请重试。";
        }

        void DrawLineupEditorRoster(Rect panel, FormationLineupGuide draft)
        {
            Fill(panel, GuideWash);
            float x = panel.x + 12;
            float w = panel.width - 24;
            float tabWidth = (w - 8) * .5f;
            var finalTab = new Rect(x, panel.y + 12, tabWidth, 32);
            var transitionTab = new Rect(finalTab.xMax + 8, finalTab.y, tabWidth, finalTab.height);
            if (GuideBookButton(finalTab, $"成型角色  {draft.FinalCards.Length}", accent: !lineupEditorTransition))
                SelectLineupEditorPhase(false);
            if (GuideBookButton(transitionTab, $"过渡角色  {draft.TransitionCards.Length}", accent: lineupEditorTransition))
                SelectLineupEditorPhase(true);

            string[] cards = lineupEditorTransition ? draft.TransitionCards : draft.FinalCards;
            var list = new Rect(x, finalTab.yMax + 8, w, (panel.height - 128) * .53f);
            cards = DrawLineupEditorSelectedCards(list, cards, draft);

            var search = new Rect(x, list.yMax + 8, w, 32);
            string query = LineupEditorInput(search, lineupEditorSearch, 32, "搜索角色名称");
            if (query != lineupEditorSearch)
            {
                lineupEditorSearch = query;
                lineupEditorPoolScroll = Vector2.zero;
            }
            var pool = new Rect(x, search.yMax + 6, w, panel.yMax - search.yMax - 18);
            var added = DrawLineupEditorCardPool(pool, cards);
            if (added != null)
            {
                cards = cards.Append(added).ToArray();
                lineupEditorRosterScroll.y = Mathf.Max(0f, cards.Length * 32f - list.height);
            }
            if (lineupEditorTransition) draft.TransitionCards = cards;
            else draft.FinalCards = cards;
        }

        void SelectLineupEditorPhase(bool transition)
        {
            if (transition == lineupEditorTransition) return;
            lineupEditorTransition = transition;
            lineupEditorRosterScroll = Vector2.zero;
            lineupEditorPoolScroll = Vector2.zero;
        }

        string[] DrawLineupEditorSelectedCards(Rect viewport, string[] cards, FormationLineupGuide draft)
        {
            Fill(viewport, LineupEditorField);
            if (cards.Length == 0)
            {
                string empty = lineupEditorTransition ? "从下方加入过渡角色" : "从下方加入角色，首位为主C";
                GuideBookLabel(viewport, empty, 15, FormationPrint.Muted, alignment: TextAnchor.MiddleCenter);
                return cards;
            }

            float width = viewport.width - 18;
            lineupEditorRosterScroll = BeginGuideBookScroll(viewport, lineupEditorRosterScroll,
                new Rect(0, 0, width, cards.Length * 32), dragBody: false);
            int remove = -1;
            for (int index = 0; index < cards.Length; index++)
            {
                var unit = FormationCampaignRules.Find(cards[index]);
                float y = index * 32;
                var row = new Rect(2, y, width - 2, 30);
                bool carry = index == 0 && !lineupEditorTransition;
                Fill(row, LineupEditorRow);
                Fill(new Rect(row.x, row.y + 3, 3, 24), carry ? FormationPrint.Red : FormationPrint.Rule);
                string cardId = cards[index];
                int stars = draft.RecommendedStars(cardId, final: !lineupEditorTransition);
                if (GuideBookButton(new Rect(10, y + 1, 60, 28), new string('★', stars)))
                    draft.SetRecommendedStars(cardId, final: !lineupEditorTransition, stars: stars % 3 + 1);
                if (carry) GuideBookLabel(new Rect(77, y, 39, 30), "主C", 13, FormationPrint.Red, 650);
                float nameLeft = carry ? 116 : 77;
                var character = new Rect(nameLeft, y, width - 115 - nameLeft, 30);
                bool hover = character.Contains(Event.current.mousePosition);
                GuideBookLabel(character, unit?.Name ?? cards[index], 15, hover ? FormationPrint.Red : FormationPrint.Ink);
                if (GUI.Button(character, new GUIContent(string.Empty, "为该角色配置推荐装备"), GUIStyle.none))
                    SelectLineupEditorGearOwner(cards[index]);
                int target = index;
                if (GuideBookButton(new Rect(width - 106, y + 1, 30, 28), "↑", index > 0)) target--;
                if (GuideBookButton(new Rect(width - 72, y + 1, 30, 28), "↓", index < cards.Length - 1)) target++;
                if (GuideBookButton(new Rect(width - 38, y + 1, 38, 28), "移除")) remove = index;
                if (target != index) (cards[index], cards[target]) = (cards[target], cards[index]);
            }
            GUI.EndScrollView();
            return remove < 0 ? cards : cards.Where((_, index) => index != remove).ToArray();
        }

        string DrawLineupEditorCardPool(Rect viewport, string[] cards)
        {
            Fill(viewport, LineupEditorField);
            var matches = LineupEditorUnits.Where(unit => unit.Name.Contains(lineupEditorSearch.Trim(),
                StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length == 0)
            {
                GuideBookLabel(viewport, "没有匹配的角色", 15, FormationPrint.Muted, alignment: TextAnchor.MiddleCenter);
                return null;
            }

            const int columns = 2;
            const int rowPitch = 34;
            float width = viewport.width - 18;
            float cardWidth = (width - 8) / columns;
            float height = ((matches.Length + columns - 1) / columns) * rowPitch;
            lineupEditorPoolScroll = BeginGuideBookScroll(viewport, lineupEditorPoolScroll,
                new Rect(0, 0, width, height), dragBody: false);
            string added = null;
            for (int index = 0; index < matches.Length; index++)
            {
                var unit = matches[index];
                var cell = new Rect(4 + index % columns * cardWidth, index / columns * rowPitch, cardWidth - 4, 30);
                bool included = cards.Contains(unit.Id);
                bool available = !included && cards.Length < FormationLineupGuideLibrary.MaxCards;
                bool hover = available && cell.Contains(Event.current.mousePosition);
                Fill(cell, hover ? Color.Lerp(LineupEditorRow, FormationPrint.Red, .15f) : LineupEditorRow);
                Fill(new Rect(cell.x, cell.y, 3, cell.height), included ? FormationPrint.Red : FormationPrint.Rule);
                GuideBookLabel(new Rect(cell.x + 10, cell.y, cell.width - 48, cell.height), unit.Name, 14,
                    included ? FormationPrint.Muted : FormationPrint.Ink);
                string action = included ? "已选" : "+";
                GuideBookLabel(new Rect(cell.xMax - 36, cell.y, 30, cell.height), action, 13,
                    available ? FormationPrint.Red : FormationPrint.Muted, alignment: TextAnchor.MiddleRight);
                bool enabled = GUI.enabled;
                GUI.enabled = enabled && available;
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none)) added = unit.Id;
                GUI.enabled = enabled;
            }
            GUI.EndScrollView();
            return added;
        }

        void DrawLineupEditorNotes(Rect panel, FormationLineupGuide draft)
        {
            Fill(panel, GuideWash);
            if (lineupEditorPickingGear)
            {
                DrawLineupEditorGear(panel, draft);
                return;
            }

            float x = panel.x + 12;
            float width = panel.width - 24;
            GuideBookLabel(new Rect(x, panel.y + 10, width - 162, 32), "攻略内容", 18, FormationPrint.Red, 650);
            string firstCard = draft.FinalCards.Concat(draft.TransitionCards).FirstOrDefault();
            if (GuideBookButton(new Rect(x + width - 149, panel.y + 10, 149, 32), "编辑角色装备", firstCard != null))
            {
                SelectLineupEditorGearOwner(firstCard);
                return;
            }

            var notes = new Rect(x, panel.y + 53, width, panel.height - 65);
            float contentWidth = notes.width - 18;
            bool hasLegacyNote = !string.IsNullOrWhiteSpace(draft.Equipment);
            float legacyHeight = hasLegacyNote ? LineupEditorTextHeight(draft.Equipment, contentWidth) + 35 : 0;
            float transitionHeight = LineupEditorTextHeight(draft.Transition, contentWidth);
            float operationHeight = LineupEditorTextHeight(draft.Operation, contentWidth);
            float positionHeight = LineupEditorTextHeight(draft.Positioning, contentWidth);
            float stepHeight = LineupEditorTextHeight(draft.NextSteps, contentWidth);
            float height = transitionHeight + operationHeight + positionHeight + stepHeight + 4 * 35 + legacyHeight;
            lineupEditorNotesScroll = BeginGuideBookScroll(notes, lineupEditorNotesScroll,
                new Rect(0, 0, contentWidth, height), dragBody: false);
            float y = 0;
            draft.Transition = LineupEditorNote(ref y, contentWidth, transitionHeight, "过渡换人", draft.Transition);
            draft.Operation = LineupEditorNote(ref y, contentWidth, operationHeight, "运营思路", draft.Operation);
            draft.Positioning = LineupEditorNote(ref y, contentWidth, positionHeight, "站位与搭档", draft.Positioning);
            draft.NextSteps = LineupEditorNote(ref y, contentWidth, stepHeight, "适用局势与转阵", draft.NextSteps);
            if (hasLegacyNote)
                draft.Equipment = LineupEditorNote(ref y, contentWidth, legacyHeight - 35, "通用配装备忘", draft.Equipment);
            GUI.EndScrollView();
        }

        void SelectLineupEditorGearOwner(string cardId)
        {
            lineupEditorGearOwner = cardId;
            lineupEditorGearScroll = Vector2.zero;
            lineupEditorPickingGear = true;
        }

        void DrawLineupEditorGear(Rect panel, FormationLineupGuide draft)
        {
            var roster = draft.FinalCards.Concat(draft.TransitionCards).Distinct().ToArray();
            if (roster.Length == 0)
            {
                lineupEditorPickingGear = false;
                return;
            }
            int index = Mathf.Max(0, Array.IndexOf(roster, lineupEditorGearOwner));
            float x = panel.x + 12;
            float width = panel.width - 24;
            float y = panel.y + 10;
            if (GuideBookButton(new Rect(x, y, 28, 32), "‹", index > 0))
                SelectLineupEditorGearOwner(roster[--index]);
            if (GuideBookButton(new Rect(x + 33, y, 28, 32), "›", index + 1 < roster.Length))
                SelectLineupEditorGearOwner(roster[++index]);
            var unit = FormationCampaignRules.Find(roster[index]);
            GuideBookLabel(new Rect(x + 73, y, width - 172, 32), unit.Name + " · 推荐装备", 17, FormationPrint.Red, 650);
            if (GuideBookButton(new Rect(x + width - 92, y, 92, 32), "完成"))
            {
                lineupEditorPickingGear = false;
                return;
            }

            var loadout = draft.LoadoutFor(unit.Id);
            if (loadout == null)
            {
                loadout = new FormationGuideLoadout { CardId = unit.Id };
                draft.Loadouts = draft.Loadouts.Append(loadout).ToArray();
            }
            float slotWidth = (width - 12) / 3;
            for (int slot = 0; slot < 3; slot++)
            {
                var rect = new Rect(x + slot * (slotWidth + 6), y + 42, slotWidth, 39);
                if (slot >= loadout.ItemKeys.Length)
                {
                    Fill(rect, LineupEditorField);
                    GuideBookLabel(rect, "空槽", 13, FormationPrint.Muted, alignment: TextAnchor.MiddleCenter);
                    continue;
                }
                string key = loadout.ItemKeys[slot];
                Fill(rect, LineupEditorRow);
                DrawSupplyItem(new Rect(rect.x + 5, rect.y + 4, 31, 31), key);
                GuideBookLabel(new Rect(rect.x + 41, rect.y, rect.width - 75, rect.height),
                    FormationCampaignRun.ItemName(key), 13, FormationPrint.Ink);
                if (GuideBookButton(new Rect(rect.xMax - 28, rect.y + 5, 23, 29), "×"))
                    loadout.ItemKeys = loadout.ItemKeys.Where((_, at) => at != slot).ToArray();
            }
            loadout.Note = LineupEditorInput(new Rect(x, y + 91, width, 54), loadout.Note,
                FormationLineupGuideLibrary.MaxTextLength, "填写本角色的配装取舍", multiline: true);

            var picker = new Rect(x, y + 155, width, panel.yMax - y - 166);
            float contentWidth = picker.width - 18;
            const int rowHeight = 33;
            lineupEditorGearScroll = BeginGuideBookScroll(picker, lineupEditorGearScroll,
                new Rect(0, 0, contentWidth, rowHeight * LineupEditorEquipment.Length), dragBody: false);
            for (int i = 0; i < LineupEditorEquipment.Length; i++)
            {
                string key = LineupEditorEquipment[i];
                float row = i * rowHeight;
                string badge = FormationCampaignRun.BadgeTrait(key);
                bool allowed = loadout.ItemKeys.Length < 3 && !loadout.ItemKeys.Contains(key) &&
                    (badge == null || !unit.Factions.Contains(badge) && !unit.Styles.Contains(badge) &&
                        !loadout.ItemKeys.Any(item => FormationCampaignRun.BadgeTrait(item) != null));
                DrawSupplyItem(new Rect(2, row + 2, 27, 27), key);
                if (GuideBookButton(new Rect(34, row, 123, 30), FormationCampaignRun.ItemName(key), allowed))
                    loadout.ItemKeys = loadout.ItemKeys.Append(key).ToArray();
                string description = CampaignItemDescription(key) ?? string.Empty;
                int newline = description.IndexOf('\n');
                if (newline >= 0) description = description.Substring(0, newline);
                GuideBookLabel(new Rect(169, row, contentWidth - 173, 31), description, 12, FormationPrint.Muted);
            }
            GUI.EndScrollView();
        }

        float LineupEditorTextHeight(string text, float width)
        {
            lineupEditorAreaStyle ??= CreateLineupEditorInputStyle(multiline: true);
            float wanted = lineupEditorAreaStyle.CalcHeight(new GUIContent(text ?? string.Empty), width) + 9;
            return Mathf.Clamp(wanted, 63, 220);
        }

        string LineupEditorNote(ref float y, float width, float height, string label, string value)
        {
            GuideBookLabel(new Rect(0, y, width, 24), label, 16, FormationPrint.Ink, 650);
            var field = new Rect(0, y + 25, width, height);
            y += height + 35;
            return LineupEditorInput(field, value, FormationLineupGuideLibrary.MaxTextLength, multiline: true);
        }

        string LineupEditorInput(Rect rect, string value, int limit, string hint = null, bool multiline = false)
        {
            value ??= string.Empty;
            Fill(rect, LineupEditorField);
            ApprovedUi.Border(rect, FormationPrint.Rule);
            if (multiline)
            {
                lineupEditorAreaStyle ??= CreateLineupEditorInputStyle(multiline: true);
                value = GUI.TextArea(rect, value, limit, lineupEditorAreaStyle);
            }
            else
            {
                lineupEditorFieldStyle ??= CreateLineupEditorInputStyle(multiline: false);
                value = GUI.TextField(rect, value, limit, lineupEditorFieldStyle);
            }
            if (value.Length == 0 && !string.IsNullOrEmpty(hint))
                GuideBookLabel(new Rect(rect.x + 10, rect.y + 3, rect.width - 20, 24), hint, 14, FormationPrint.Muted);
            return value;
        }

        static GUIStyle CreateLineupEditorInputStyle(bool multiline)
        {
            var style = new GUIStyle(multiline ? GUI.skin.textArea : GUI.skin.textField)
            {
                font = ApprovedUi.Font(GUI.skin.font), fontSize = 16, wordWrap = multiline,
                alignment = multiline ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 7, 7), clipping = TextClipping.Clip
            };
            foreach (var state in new[] { style.normal, style.hover, style.active, style.focused })
            {
                state.background = null;
                state.textColor = FormationPrint.Ink;
            }
            return style;
        }
    }
}
