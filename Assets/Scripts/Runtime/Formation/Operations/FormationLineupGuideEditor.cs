using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        static readonly Color LineupEditorField = new Color32(17, 27, 35, 255);
        static readonly Color LineupEditorRow = new Color32(31, 46, 57, 255);
        static readonly FormationCampaignRules.UnitDefinition[] LineupEditorUnits = FormationCampaignRules.AllUnits
            .OrderBy(unit => unit.Cost).ThenBy(unit => unit.Name, StringComparer.Ordinal).ToArray();
        static readonly (string Name, string Detail)[] LineupEditorEquipment = FormationCampaignRules.AllItems
            .Select(item => (item.Name, string.Join(" + ", item.Recipe.Select(code =>
                FormationCampaignRules.AllComponents.FirstOrDefault(component => component.Id == code.ToString())?.Name
                    ?? code.ToString()))))
            .Concat(FormationCampaignRules.AllComponents.Select(item => (item.Name, item.Effect)))
            .Concat(FormationCampaignRules.AllPopulationItems.Select(item => (item.Name, item.Recipe)))
            .Concat(FormationCampaignRun.BadgeTraits.Select(trait => (trait + "徽章", "转职装备")))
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
            }

            Fill(area, StartBackground);
            ApprovedUi.Border(area, StartLine);
            Fill(new Rect(area.x, area.y, area.width, 2), StartGold);
            float left = area.x + 16;
            float right = area.xMax - 16;
            float nameY = area.y + 16;
            StartLabel(new Rect(left, nameY, 92, 36), "攻略名称", 16, StartGold, 650);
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
                StartLabel(new Rect(left, footerY, right - left - 234, 38), validation, 15, StartMuted);
            if (StartButton(new Rect(right - 218, footerY, 94, 38), "取消"))
            {
                CloseLineupGuideEditor(null);
                return;
            }
            if (!StartButton(new Rect(right - 114, footerY, 114, 38), "保存攻略", canSave, accent: true)) return;
            if (lineupGuideLibrary.SaveCustom(draft)) CloseLineupGuideEditor(draft.Id);
            else lineupEditorError = "无法保存这套攻略，请重试。";
        }

        void DrawLineupEditorRoster(Rect panel, FormationLineupGuide draft)
        {
            Fill(panel, StartSurface);
            float x = panel.x + 12;
            float w = panel.width - 24;
            float tabWidth = (w - 8) * .5f;
            var finalTab = new Rect(x, panel.y + 12, tabWidth, 32);
            var transitionTab = new Rect(finalTab.xMax + 8, finalTab.y, tabWidth, finalTab.height);
            if (StartButton(finalTab, $"成型角色  {draft.FinalCards.Length}", accent: !lineupEditorTransition))
                SelectLineupEditorPhase(false);
            if (StartButton(transitionTab, $"过渡角色  {draft.TransitionCards.Length}", accent: lineupEditorTransition))
                SelectLineupEditorPhase(true);

            string[] cards = lineupEditorTransition ? draft.TransitionCards : draft.FinalCards;
            var list = new Rect(x, finalTab.yMax + 8, w, (panel.height - 128) * .53f);
            cards = DrawLineupEditorSelectedCards(list, cards);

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

        string[] DrawLineupEditorSelectedCards(Rect viewport, string[] cards)
        {
            Fill(viewport, LineupEditorField);
            if (cards.Length == 0)
            {
                string empty = lineupEditorTransition ? "从下方加入过渡角色" : "从下方加入角色，首位为主C";
                StartLabel(viewport, empty, 15, StartMuted, alignment: TextAnchor.MiddleCenter);
                return cards;
            }

            float width = viewport.width - 18;
            lineupEditorRosterScroll = GUI.BeginScrollView(viewport, lineupEditorRosterScroll,
                new Rect(0, 0, width, cards.Length * 32), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            int remove = -1;
            for (int index = 0; index < cards.Length; index++)
            {
                var unit = FormationCampaignRules.Find(cards[index]);
                float y = index * 32;
                var row = new Rect(2, y, width - 2, 30);
                bool carry = index == 0 && !lineupEditorTransition;
                Fill(row, LineupEditorRow);
                Fill(new Rect(row.x, row.y + 3, 3, 24), carry ? StartGold : StartLine);
                StartLabel(new Rect(13, y, 54, 30), carry ? "主C" : $"{unit?.Cost ?? 0}费", 14,
                    carry ? StartGold : StartMuted, 650);
                StartLabel(new Rect(65, y, width - 181, 30), unit?.Name ?? cards[index], 15, StartInk);
                int target = index;
                if (StartButton(new Rect(width - 106, y + 1, 30, 28), "↑", index > 0)) target--;
                if (StartButton(new Rect(width - 72, y + 1, 30, 28), "↓", index < cards.Length - 1)) target++;
                if (StartButton(new Rect(width - 38, y + 1, 38, 28), "移除")) remove = index;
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
                StartLabel(viewport, "没有匹配的角色", 15, StartMuted, alignment: TextAnchor.MiddleCenter);
                return null;
            }

            const int columns = 2;
            const int rowPitch = 34;
            float width = viewport.width - 18;
            float cardWidth = (width - 8) / columns;
            float height = ((matches.Length + columns - 1) / columns) * rowPitch;
            lineupEditorPoolScroll = GUI.BeginScrollView(viewport, lineupEditorPoolScroll,
                new Rect(0, 0, width, height), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            string added = null;
            for (int index = 0; index < matches.Length; index++)
            {
                var unit = matches[index];
                var cell = new Rect(4 + index % columns * cardWidth, index / columns * rowPitch, cardWidth - 4, 30);
                bool included = cards.Contains(unit.Id);
                bool available = !included && cards.Length < FormationLineupGuideLibrary.MaxCards;
                bool hover = available && cell.Contains(Event.current.mousePosition);
                Fill(cell, hover ? Color.Lerp(LineupEditorRow, StartGold, .15f) : LineupEditorRow);
                Fill(new Rect(cell.x, cell.y, 3, cell.height), ApprovedUi.Tier(unit.Cost));
                StartLabel(new Rect(cell.x + 8, cell.y, 28, cell.height), $"{unit.Cost}费", 13, StartMuted);
                StartLabel(new Rect(cell.x + 38, cell.y, cell.width - 78, cell.height), unit.Name, 14,
                    included ? StartMuted : StartInk);
                string action = included ? "已选" : "+";
                StartLabel(new Rect(cell.xMax - 36, cell.y, 30, cell.height), action, 13,
                    available ? StartGold : StartMuted, alignment: TextAnchor.MiddleRight);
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
            Fill(panel, StartSurface);
            if (lineupEditorPickingGear)
            {
                DrawLineupEditorGear(panel, draft);
                return;
            }

            float x = panel.x + 12;
            float width = panel.width - 24;
            StartLabel(new Rect(x, panel.y + 10, width - 150, 32), "攻略内容", 18, StartGold, 650);
            if (StartButton(new Rect(x + width - 132, panel.y + 10, 132, 32), "插入装备名称"))
            {
                lineupEditorGearScroll = Vector2.zero;
                lineupEditorPickingGear = true;
                return;
            }

            var notes = new Rect(x, panel.y + 53, width, panel.height - 65);
            float contentWidth = notes.width - 18;
            float gearHeight = LineupEditorTextHeight(draft.Equipment, contentWidth);
            float transitionHeight = LineupEditorTextHeight(draft.Transition, contentWidth);
            float operationHeight = LineupEditorTextHeight(draft.Operation, contentWidth);
            float positionHeight = LineupEditorTextHeight(draft.Positioning, contentWidth);
            float stepHeight = LineupEditorTextHeight(draft.NextSteps, contentWidth);
            float height = gearHeight + transitionHeight + operationHeight + positionHeight + stepHeight + 5 * 35;
            lineupEditorNotesScroll = GUI.BeginScrollView(notes, lineupEditorNotesScroll,
                new Rect(0, 0, contentWidth, height), false, false, GUIStyle.none, GUI.skin.verticalScrollbar);
            float y = 0;
            draft.Equipment = LineupEditorNote(ref y, contentWidth, gearHeight, "装备搭配", draft.Equipment);
            draft.Transition = LineupEditorNote(ref y, contentWidth, transitionHeight, "过渡换人", draft.Transition);
            draft.Operation = LineupEditorNote(ref y, contentWidth, operationHeight, "运营思路", draft.Operation);
            draft.Positioning = LineupEditorNote(ref y, contentWidth, positionHeight, "站位与搭档", draft.Positioning);
            draft.NextSteps = LineupEditorNote(ref y, contentWidth, stepHeight, "适用局势与转阵", draft.NextSteps);
            GUI.EndScrollView();
        }

        void DrawLineupEditorGear(Rect panel, FormationLineupGuide draft)
        {
            float x = panel.x + 12;
            float width = panel.width - 24;
            StartLabel(new Rect(x, panel.y + 10, width - 120, 32), "点选装备，插入到搭配说明", 17, StartGold, 650);
            if (StartButton(new Rect(x + width - 92, panel.y + 10, 92, 32), "完成"))
            {
                lineupEditorPickingGear = false;
                return;
            }

            draft.Equipment = LineupEditorInput(new Rect(x, panel.y + 50, width, 86), draft.Equipment,
                FormationLineupGuideLibrary.MaxTextLength, "可直接填写装备的使用者与取舍", multiline: true);
            var picker = new Rect(x, panel.y + 144, width, panel.height - 156);
            float contentWidth = picker.width - 18;
            const int rowHeight = 35;
            lineupEditorGearScroll = GUI.BeginScrollView(picker, lineupEditorGearScroll,
                new Rect(0, 0, contentWidth, rowHeight * LineupEditorEquipment.Length), false, false,
                GUIStyle.none, GUI.skin.verticalScrollbar);
            for (int i = 0; i < LineupEditorEquipment.Length; i++)
            {
                var item = LineupEditorEquipment[i];
                float y = i * rowHeight;
                StartLabel(new Rect(147, y, contentWidth - 151, 32), item.Detail, 14, StartMuted);
                string separator = draft.Equipment.Length == 0 ? string.Empty : "、";
                bool room = draft.Equipment.Length + separator.Length + item.Name.Length <= FormationLineupGuideLibrary.MaxTextLength;
                if (StartButton(new Rect(0, y, 136, 31), item.Name, room))
                    draft.Equipment += separator + item.Name;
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
            StartLabel(new Rect(0, y, width, 24), label, 16, StartInk, 650);
            var field = new Rect(0, y + 25, width, height);
            y += height + 35;
            return LineupEditorInput(field, value, FormationLineupGuideLibrary.MaxTextLength, multiline: true);
        }

        string LineupEditorInput(Rect rect, string value, int limit, string hint = null, bool multiline = false)
        {
            value ??= string.Empty;
            Fill(rect, LineupEditorField);
            ApprovedUi.Border(rect, StartLine);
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
                StartLabel(new Rect(rect.x + 10, rect.y + 3, rect.width - 20, 24), hint, 14, StartMuted);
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
                state.textColor = StartInk;
            }
            return style;
        }
    }
}
