using System;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        // The same button occupies the free middle of the market header when the market is open.
        internal static readonly Rect FormationGuideButtonRect = new Rect(763, 79, 221, 25);
        internal static readonly Rect FormationTitleGuideButtonRect = new Rect(342, 544, 156, 40);
        static readonly Rect LineupGuidePanel = new Rect(52, 49, 1176, 622);
        static readonly Color GuideTeal = new Color32(156, 218, 212, 255);
        static readonly Color GuideRecess = new Color32(18, 27, 31, 255);
        static readonly string[] GuideSections = { "成型角色", "装备搭配", "过渡角色", "运营与站位" };

        FormationLineupGuideLibrary lineupGuideLibrary;
        FormationLineupGuide lineupGuideDraft;
        bool formationLineupGuideOpen, lineupGuideShowCustom, lineupGuideConfirmDelete;
        int lineupGuideSection;
        string lineupGuideViewed;
        Vector2 lineupGuideListScroll, lineupGuideDetailScroll;

        FormationLineupGuideLibrary LineupGuides => lineupGuideLibrary ??= new FormationLineupGuideLibrary();
        bool FormationGuideAvailable => Campaign != null && Model.Phase == FormationPhase.Preparation &&
            !CampaignInteractionBlocked && !formationMenuOpen && !shopOddsVisible && !rewardHistoryOpen &&
            !FormationBoardUnfoldActive && !Campaign.Finished;

        void OpenFormationLineupGuide(bool outsideRun)
        {
            CloseCampaignPanels();
            CloseFormationTraitDetails();
            if (outsideRun) formationStartPage = FormationStartPage.LineupGuides;
            else formationLineupGuideOpen = true;
            var selected = LineupGuides.Find(LineupGuides.SelectedId) ?? FormationLineupGuideCatalog.All[0];
            lineupGuideShowCustom = Array.FindIndex(FormationLineupGuideCatalog.All, guide => guide.Id == selected.Id) < 0;
            FocusLineupGuide(selected.Id);
            lineupGuideListScroll = Vector2.zero;
        }

        void CloseFormationLineupGuide()
        {
            formationLineupGuideOpen = false;
            lineupGuideDraft = null;
            lineupGuideConfirmDelete = false;
        }

        void BackFromFormationLineupGuide()
        {
            if (lineupGuideConfirmDelete) { lineupGuideConfirmDelete = false; return; }
            if (lineupGuideDraft != null) { CloseLineupGuideEditor(null); return; }
            CloseFormationLineupGuide();
            if (formationStartPage == FormationStartPage.LineupGuides)
                formationStartPage = FormationStartPage.Title;
        }

        void FocusLineupGuide(string id)
        {
            lineupGuideViewed = id;
            lineupGuideSection = 0;
            lineupGuideDetailScroll = Vector2.zero;
            lineupGuideConfirmDelete = false;
        }

        void CloseLineupGuideEditor(string selectedId)
        {
            lineupGuideDraft = null;
            if (string.IsNullOrEmpty(selectedId)) return;
            lineupGuideShowCustom = true;
            lineupGuideListScroll = Vector2.zero;
            FocusLineupGuide(selectedId);
        }

        void DrawFormationGuideButton()
        {
            if (!FormationGuideAvailable) return;
            var rect = FormationGuideButtonRect;
            var selected = LineupGuides.Find(LineupGuides.SelectedId);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            var edge = selected == null ? OperationsEdge : OperationsGold;
            Fill(rect, hover ? OperationsRail : OperationsSurface);
            ApprovedUi.Border(rect, edge);
            if (selected != null) Fill(new Rect(rect.x + 1, rect.y + 1, 3, rect.height - 2), edge);
            OperationsLabel(new Rect(rect.x + 9, rect.y, 58, rect.height), "阵容攻略", 12, OperationsInk, true);
            var selectedLabel = selected == null ? "查看推荐" : selected.Name;
            GUI.Label(new Rect(rect.x + 72, rect.y, rect.width - 82, rect.height),
                new GUIContent(ShortGuideName(selectedLabel, 12), selectedLabel),
                approvedShop.LoopText(11, TextAnchor.MiddleRight, selected == null ? OperationsMuted : OperationsGold));
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) OpenFormationLineupGuide(false);
        }

        void DrawFormationGuideShopMark(Rect card, string id)
        {
            if (Campaign == null) return;
            int recommendation = LineupGuides.Recommendation(id);
            if (recommendation == 0) return;
            bool final = recommendation == 2;
            Color color = final ? StartGold : GuideTeal;
            ApprovedUi.Border(card, color, 2);
            var tag = new Rect(card.x + 7, card.y + 42, 64, 21);
            Fill(tag, GuideRecess);
            ApprovedUi.Border(tag, color);
            EconomyLabel(tag, final ? "成型推荐" : "过渡推荐", 11, color, true, TextAnchor.MiddleCenter);
        }

        void DrawFormationLineupGuide(bool outsideRun)
        {
            Fill(BattleRect, outsideRun ? StartBackground : new Color32(8, 16, 20, 210));
            var panel = LineupGuidePanel;
            Fill(panel, StartBackground);
            ApprovedUi.Border(panel, StartLine);
            Fill(new Rect(panel.x, panel.y, panel.width, 3), StartGold);

            if (outsideRun && lineupGuideDraft != null)
            {
                StartLabel(new Rect(77, 55, 670, 28), "阵容攻略  /  编辑阵容", 17, StartMuted, 650);
                DrawLineupGuideEditor(new Rect(52, 84, 1176, 585));
                return;
            }

            StartLabel(new Rect(78, 62, 360, 48), "阵容攻略", 32, StartInk, 700);
            if (outsideRun && StartButton(new Rect(982, 71, 114, 34), "新建阵容", !lineupGuideConfirmDelete))
                lineupGuideDraft = LineupGuides.CreateDraft();
            if (StartButton(new Rect(1106, 71, 92, 34), outsideRun ? "返回" : "关闭"))
            {
                BackFromFormationLineupGuide();
                return;
            }

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !lineupGuideConfirmDelete;
            DrawLineupGuideList();
            var guide = LineupGuides.Find(lineupGuideViewed);
            if (guide == null)
            {
                StartLabel(new Rect(384, 168, 749, 36), "还没有自编阵容", 24, StartInk, 700);
                StartLabel(new Rect(384, 206, 749, 44),
                    outsideRun ? "新建阵容，或从推荐阵容复制后编辑。" : "回标题页可新建阵容，保存后会显示在这里。",
                    16, StartMuted, wrap: true);
                GUI.enabled = enabled;
                return;
            }

            DrawLineupGuideDetails(guide, outsideRun);
            GUI.enabled = enabled;
            if (lineupGuideConfirmDelete) DrawLineupGuideDeleteConfirmation(guide);
        }

        void DrawLineupGuideList()
        {
            if (StartButton(new Rect(78, 126, 125, 34), "推荐阵容", accent: !lineupGuideShowCustom))
                SwitchLineupGuideList(false);
            if (StartButton(new Rect(209, 126, 125, 34), "我的阵容", accent: lineupGuideShowCustom))
                SwitchLineupGuideList(true);

            var guides = lineupGuideShowCustom ? LineupGuides.Custom : FormationLineupGuideCatalog.All;
            var viewport = new Rect(78, 172, 262, 468);
            Fill(viewport, GuideRecess);
            lineupGuideListScroll = ApprovedUi.BeginDragScrollView(viewport, lineupGuideListScroll,
                new Rect(0, 0, 241, guides.Count * 51 + 5));
            try
            {
                for (int i = 0; i < guides.Count; i++)
                {
                    var guide = guides[i];
                    var row = new Rect(5, i * 51 + 5, 232, 46);
                    bool viewed = guide.Id == lineupGuideViewed;
                    bool applied = guide.Id == LineupGuides.SelectedId;
                    bool hover = row.Contains(Event.current.mousePosition);
                    Fill(row, viewed ? StartSurface : hover ? Color.Lerp(GuideRecess, StartSurface, .65f) : GuideRecess);
                    if (viewed || applied) Fill(new Rect(row.x, row.y + 4, 3, row.height - 8), viewed ? StartGold : GuideTeal);
                    StartLabel(new Rect(row.x + 12, row.y + 3, row.width - 20, 23),
                        ShortGuideName(guide.Name, 13), 15, StartInk, 650);
                    StartLabel(new Rect(row.x + 12, row.y + 25, row.width - 20, 17),
                        applied ? "已选用" : $"{guide.FinalCards.Length} 人成型", 11, applied ? GuideTeal : StartMuted);
                    if (GUI.Button(row, GUIContent.none, GUIStyle.none)) FocusLineupGuide(guide.Id);
                }
            }
            finally { GUI.EndScrollView(); }
        }

        void SwitchLineupGuideList(bool custom)
        {
            if (lineupGuideShowCustom == custom) return;
            lineupGuideShowCustom = custom;
            lineupGuideListScroll = Vector2.zero;
            FocusLineupGuide(custom ? (LineupGuides.Custom.Count == 0 ? null : LineupGuides.Custom[0].Id) :
                FormationLineupGuideCatalog.All[0].Id);
        }

        void DrawLineupGuideDetails(FormationLineupGuide guide, bool outsideRun)
        {
            var detail = new Rect(357, 124, 841, 516);
            Fill(detail, StartSurface);
            Fill(new Rect(detail.x, detail.y, 3, detail.height), StartLine);
            bool longName = guide.Name.Length > 22;
            StartLabel(new Rect(379, 130, 632, longName ? 57 : 42), guide.Name, longName ? 22 : 26,
                StartInk, 700, wrap: longName);
            var carry = FormationCampaignRules.Find(guide.FinalCards[0]);
            string note = carry == null ? $"{guide.FinalCards.Length} 人成型" :
                $"{guide.FinalCards.Length} 人成型   /   主C {carry.Name}";
            StartLabel(new Rect(381, longName ? 185 : 175, 576, 25), note, 15, StartMuted);
            bool applied = guide.Id == LineupGuides.SelectedId;
            if (StartButton(new Rect(1039, 147, 140, 42), applied ? "取消选用" : "选用这套", accent: !applied))
                LineupGuides.Select(applied ? null : guide.Id);

            for (int i = 0; i < GuideSections.Length; i++)
            {
                if (!StartButton(new Rect(380 + i * 201, 214, 195, 37), GuideSections[i], accent: i == lineupGuideSection)) continue;
                lineupGuideSection = i;
                lineupGuideDetailScroll = Vector2.zero;
            }

            var content = new Rect(380, 266, 800, 318);
            switch (lineupGuideSection)
            {
                case 0:
                    DrawGuideRoster(content, guide.FinalCards, final: true);
                    break;
                case 1:
                    DrawGuideWriting(content, ("配装优先级", guide.Equipment));
                    break;
                case 2:
                    DrawGuideRoster(new Rect(content.x, content.y, content.width, 114), guide.TransitionCards, final: false);
                    DrawGuideWriting(new Rect(content.x, content.y + 124, content.width, content.height - 124),
                        ("谁先上场", guide.Transition));
                    break;
                case 3:
                    DrawGuideWriting(content, ("搜牌与升人口", guide.Operation), ("布阵与搭档", guide.Positioning),
                        ("来牌后怎么变", guide.NextSteps));
                    break;
            }

            StartLabel(new Rect(382, 592, 465, 33), "商店标记   金色 · 成型   青色 · 过渡", 13, StartMuted);
            if (!outsideRun) return;
            bool custom = lineupGuideShowCustom;
            if (custom && StartButton(new Rect(948, 594, 91, 32), "删除"))
                lineupGuideConfirmDelete = true;
            if (StartButton(new Rect(1047, 594, 132, 32), custom ? "编辑阵容" : "复制为自编"))
                lineupGuideDraft = LineupGuides.CreateDraft(guide);
        }

        void DrawGuideRoster(Rect area, string[] ids, bool final)
        {
            if (ids.Length == 0)
            {
                StartLabel(new Rect(area.x, area.y, area.width, 36), "尚未填写过渡角色", 15, StartMuted);
                return;
            }

            int columns = final ? 7 : Mathf.Min(14, ids.Length);
            float cardWidth = (area.width - (columns - 1) * 6) / columns;
            float cardHeight = final ? 139 : 106;
            if (!final) cardWidth = Mathf.Min(cardWidth, 108);
            for (int i = 0; i < ids.Length; i++)
            {
                var unit = FormationCampaignRules.Find(ids[i]);
                if (unit == null) continue;
                var card = new Rect(area.x + i % columns * (cardWidth + 6), area.y + i / columns * (cardHeight + 8),
                    cardWidth, cardHeight);
                Fill(card, GuideRecess);
                Color accent = final && i == 0 ? StartGold : final ? StartLine : GuideTeal;
                ApprovedUi.Border(card, accent);
                if (cardWidth >= 69)
                {
                    DrawFormationPortrait(new Rect(card.x + 3, card.y + 11, card.width - 6, card.height - 41), unit.CardId);
                    Fill(new Rect(card.x + 1, card.yMax - 32, card.width - 2, 30), GuideRecess);
                    StartLabel(new Rect(card.x + 4, card.yMax - 33, card.width - 8, 30), unit.Name,
                        unit.Name.Length > 8 ? 11 : 13, StartInk, 650, TextAnchor.MiddleCenter, wrap: true);
                }
                else
                    StartLabel(new Rect(card.x + 4, card.y + 29, card.width - 8, 65), unit.Name,
                        11, StartInk, 650, TextAnchor.MiddleCenter, wrap: true);
                StartLabel(new Rect(card.x + 5, card.y + 4, 35, 19), $"{unit.Cost}费", 11, StartGold, 650);
                if (final && i == 0)
                    StartLabel(new Rect(card.xMax - 37, card.y + 4, 31, 19), "主C", 11, StartGold, 650, TextAnchor.MiddleRight);
            }
        }

        void DrawGuideWriting(Rect area, params (string title, string body)[] sections)
        {
            float width = area.width - 22;
            var bodyStyle = new GUIStyle(Text(17, StartInk, TextAnchor.UpperLeft)) { wordWrap = true };
            var sizing = new GUIContent();
            float total = 0;
            foreach (var section in sections)
            {
                if (string.IsNullOrWhiteSpace(section.body)) continue;
                sizing.text = section.body;
                total += 42 + bodyStyle.CalcHeight(sizing, width);
            }

            if (total <= 0)
            {
                StartLabel(new Rect(area.x, area.y, area.width, 36), "尚未填写", 15, StartMuted);
                return;
            }

            lineupGuideDetailScroll = ApprovedUi.BeginDragScrollView(area, lineupGuideDetailScroll,
                new Rect(0, 0, width, total));
            try
            {
                float y = 0;
                foreach (var section in sections)
                {
                    if (string.IsNullOrWhiteSpace(section.body)) continue;
                    sizing.text = section.body;
                    float height = bodyStyle.CalcHeight(sizing, width);
                    StartLabel(new Rect(0, y, width, 25), section.title, 15, StartGold, 650);
                    GUI.Label(new Rect(0, y + 27, width, height), sizing, bodyStyle);
                    y += height + 42;
                }
            }
            finally { GUI.EndScrollView(); }
        }

        static string ShortGuideName(string value, int limit) =>
            value.Length <= limit ? value : value.Substring(0, limit - 1) + "…";

        void DrawLineupGuideDeleteConfirmation(FormationLineupGuide guide)
        {
            var box = new Rect(372, 483, 819, 152);
            Fill(box, GuideRecess);
            ApprovedUi.Border(box, StartGold);
            StartLabel(new Rect(395, 501, 760, 37), $"删除「{guide.Name}」？", 21, StartInk, 650);
            if (StartButton(new Rect(930, 577, 104, 36), "取消")) lineupGuideConfirmDelete = false;
            if (StartButton(new Rect(1044, 577, 123, 36), "确认删除", accent: true) && LineupGuides.DeleteCustom(guide.Id))
            {
                lineupGuideListScroll = Vector2.zero;
                FocusLineupGuide(LineupGuides.Custom.Count == 0 ? null : LineupGuides.Custom[0].Id);
            }
        }
    }
}
