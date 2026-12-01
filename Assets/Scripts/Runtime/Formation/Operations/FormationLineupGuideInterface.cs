using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal static readonly Rect FormationGuideButtonRect = new Rect(1155, 20, 59, 36);
        static readonly Rect TrialLineupGuideButtonRect = new Rect(763, 79, 221, 25);
        internal static readonly Rect FormationTitleGuideButtonRect = new Rect(342, 544, 156, 40);
        static readonly Rect LineupGuidePanel = new Rect(52, 49, 1176, 622);
        static readonly Color GuideTeal = new Color32(156, 218, 212, 255);
        static readonly Color GuideRecess = new Color32(18, 27, 31, 255);
        static readonly Color GuidePaleStar = new Color32(233, 225, 194, 255);
        static readonly Color GuideFinalOfferStar = new Color32(255, 161, 85, 255);
        static readonly Color GuideTransitionOfferStar = new Color32(88, 187, 255, 255);
        static readonly string[] GuideSections = { "成型角色", "过渡角色", "运营与站位" };

        FormationLineupGuideLibrary lineupGuideLibrary;
        FormationLineupGuide lineupGuideDraft;
        bool formationLineupGuideOpen, lineupGuideShowCustom, lineupGuideConfirmDelete;
        int lineupGuideSection;
        string lineupGuideViewed, lineupGuideCharacter;
        Vector2 lineupGuideListScroll, lineupGuideDetailScroll, lineupGuideCharacterScroll;

        FormationLineupGuideLibrary LineupGuides => lineupGuideLibrary ??= new FormationLineupGuideLibrary();
        bool FormationTrialHasGuideButton => Campaign?.SynergyTrial != null || Campaign?.IsStandaloneBossTrial == true;
        Rect LineupGuideEntryRect => FormationTrialHasGuideButton ? TrialLineupGuideButtonRect : FormationGuideButtonRect;
        bool FormationGuideAvailable => Campaign != null && Model.Phase == FormationPhase.Preparation &&
            !FormationStartOverlayVisible &&
            !CampaignInteractionBlocked && !formationMenuOpen && !shopOddsVisible && !rewardHistoryOpen &&
            !FormationBoardUnfoldActive && !Campaign.Finished;

        void OpenFormationLineupGuide(bool outsideRun)
        {
            if (!outsideRun && !FormationGuideAvailable) return;
            CloseCampaignPanels();
            CloseFormationTraitDetails();
            if (outsideRun) formationStartPage = FormationStartPage.LineupGuides;
            else formationLineupGuideOpen = true;
            var selected = (outsideRun ? null : LineupGuides.Find(LineupGuides.SelectedId)) ?? FormationLineupGuideCatalog.All[0];
            lineupGuideShowCustom = Array.FindIndex(FormationLineupGuideCatalog.All, guide => guide.Id == selected.Id) < 0;
            FocusLineupGuide(selected.Id);
            lineupGuideListScroll = Vector2.zero;
        }

        void CloseFormationLineupGuide()
        {
            formationLineupGuideOpen = false;
            lineupGuideDraft = null;
            lineupGuideCharacter = null;
            lineupGuideConfirmDelete = false;
        }

        void BackFromFormationLineupGuide()
        {
            if (lineupGuideConfirmDelete) { lineupGuideConfirmDelete = false; return; }
            if (lineupGuideDraft != null) { CloseLineupGuideEditor(null); return; }
            if (lineupGuideCharacter != null) { lineupGuideCharacter = null; return; }
            CloseFormationLineupGuide();
            if (formationStartPage == FormationStartPage.LineupGuides)
                formationStartPage = FormationStartPage.Title;
        }

        void FocusLineupGuide(string id)
        {
            lineupGuideViewed = id;
            lineupGuideCharacter = null;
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

        bool ApplyFormationLineupGuide(string id)
        {
            return formationLineupGuideOpen && !FormationStartOverlayVisible &&
                Model.Phase == FormationPhase.Preparation && LineupGuides.Select(id);
        }

        void DrawTrialLineupGuideButton()
        {
            if (!FormationTrialHasGuideButton || !FormationGuideAvailable) return;
            var rect = TrialLineupGuideButtonRect;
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
            Color previous = GUI.color;
            GUI.color = new Color32(45, 55, 64, 255);
            GUI.DrawTexture(new Rect(card.x + 7.5f, card.y + 40, 25, 25), formationStar);
            GUI.color = recommendation == 2 ? GuideFinalOfferStar : GuideTransitionOfferStar;
            GUI.DrawTexture(new Rect(card.x + 8.5f, card.y + 41, 23, 23), formationStar);
            GUI.color = previous;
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
            if (outsideRun && lineupGuideCharacter == null &&
                StartButton(new Rect(982, 71, 114, 34), "新建阵容", !lineupGuideConfirmDelete))
                lineupGuideDraft = LineupGuides.CreateDraft();
            string back = lineupGuideCharacter != null ? "返回阵容" : outsideRun ? "返回" : "关闭";
            if (StartButton(new Rect(1106, 71, 92, 34), back))
            {
                BackFromFormationLineupGuide();
                return;
            }

            bool enabled = GUI.enabled;
            GUI.enabled = enabled && !lineupGuideConfirmDelete;
            DrawLineupGuideList(outsideRun);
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

        void DrawLineupGuideList(bool outsideRun)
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
                    bool applied = !outsideRun && guide.Id == LineupGuides.SelectedId;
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
            var character = FormationCampaignRules.Find(lineupGuideCharacter);
            if (character != null)
            {
                DrawGuideCharacterDetails(detail, guide, character, outsideRun);
                return;
            }
            bool longName = guide.Name.Length > 22;
            StartLabel(new Rect(379, 130, 632, longName ? 57 : 42), guide.Name, longName ? 22 : 26,
                StartInk, 700, wrap: longName);
            var carry = FormationCampaignRules.Find(guide.FinalCards[0]);
            string note = carry == null ? $"{guide.FinalCards.Length} 人成型" :
                $"{guide.FinalCards.Length} 人成型   /   主C {carry.Name}";
            StartLabel(new Rect(381, longName ? 185 : 175, 576, 25), note, 15, StartMuted);
            if (!outsideRun)
            {
                bool applied = guide.Id == LineupGuides.SelectedId;
                if (StartButton(new Rect(1039, 147, 140, 42), applied ? "取消选用" : "选用这套", accent: !applied))
                    ApplyFormationLineupGuide(applied ? null : guide.Id);
            }

            float tabWidth = (800f - (GuideSections.Length - 1) * 7) / GuideSections.Length;
            for (int i = 0; i < GuideSections.Length; i++)
            {
                if (!StartButton(new Rect(380 + i * (tabWidth + 7), 214, tabWidth, 37),
                    GuideSections[i], accent: i == lineupGuideSection)) continue;
                lineupGuideSection = i;
                lineupGuideDetailScroll = Vector2.zero;
            }

            var content = new Rect(380, 266, 800, 318);
            switch (lineupGuideSection)
            {
                case 0:
                    DrawGuideRoster(content, guide, final: true);
                    break;
                case 1:
                    DrawGuideRoster(content, guide, final: false);
                    break;
                case 2:
                    DrawGuideWriting(content, ("搜牌与升人口", guide.Operation), ("布阵与搭档", guide.Positioning),
                        ("来牌后怎么变", guide.NextSteps));
                    break;
            }

            if (!outsideRun)
            {
                StartLabel(new Rect(382, 592, 465, 33), "商店标记   金色 · 成型   青色 · 过渡", 13, StartMuted);
                return;
            }
            bool custom = lineupGuideShowCustom;
            if (custom && StartButton(new Rect(948, 594, 91, 32), "删除"))
                lineupGuideConfirmDelete = true;
            if (StartButton(new Rect(1047, 594, 132, 32), custom ? "编辑阵容" : "复制为自编"))
                lineupGuideDraft = LineupGuides.CreateDraft(guide);
        }

        void OpenLineupGuideCharacter(string id)
        {
            lineupGuideCharacter = FormationCampaignRules.Find(id)?.Id;
            lineupGuideCharacterScroll = Vector2.zero;
        }

        void DrawGuideRoster(Rect area, FormationLineupGuide guide, bool final)
        {
            const int columns = 5;
            const float gap = 8, cardHeight = 150;
            string[] ids = final ? guide.FinalCards : guide.TransitionCards;
            float contentWidth = area.width - 20;
            float cardWidth = (contentWidth - (columns - 1) * gap) / columns;
            int rows = (ids.Length + columns - 1) / columns;
            float rosterHeight = rows == 0 ? 34 : rows * (cardHeight + gap) - gap;

            string note = final ? guide.Equipment : guide.Transition;
            var noteStyle = new GUIStyle(Text(16, StartInk, TextAnchor.UpperLeft)) { wordWrap = true };
            var noteContent = new GUIContent(note ?? string.Empty);
            float noteHeight = string.IsNullOrWhiteSpace(note) ? 0 : noteStyle.CalcHeight(noteContent, contentWidth);
            float contentHeight = rosterHeight + (noteHeight > 0 ? 48 + noteHeight : 0);
            lineupGuideDetailScroll = ApprovedUi.BeginDragScrollView(area, lineupGuideDetailScroll,
                new Rect(0, 0, contentWidth, contentHeight));
            try
            {
                if (ids.Length == 0)
                    StartLabel(new Rect(0, 0, contentWidth, 30), "尚未填写过渡角色", 15, StartMuted);
                for (int i = 0; i < ids.Length; i++)
                {
                    var unit = FormationCampaignRules.Find(ids[i]);
                    if (unit == null) continue;
                    var card = new Rect(i % columns * (cardWidth + gap), i / columns * (cardHeight + gap),
                        cardWidth, cardHeight);
                    DrawGuideRosterCard(card, unit, guide.LoadoutFor(unit.Id), guide.RecommendedStars(unit.Id, final),
                        final, i == 0);
                }
                if (noteHeight > 0)
                {
                    StartLabel(new Rect(0, rosterHeight + 14, contentWidth, 23), final ? "配装说明" : "过渡换人",
                        16, StartGold, 650);
                    GUI.Label(new Rect(0, rosterHeight + 41, contentWidth, noteHeight), noteContent, noteStyle);
                }
            }
            finally { GUI.EndScrollView(); }
        }

        void DrawGuideRosterCard(Rect card, FormationCampaignRules.UnitDefinition unit, FormationGuideLoadout loadout,
            int stars, bool final, bool first)
        {
            bool hover = GUI.enabled && card.Contains(Event.current.mousePosition);
            bool carry = final && first;
            Color edge = carry ? StartGold : final ? StartLine : GuideTeal;
            Color starInk = carry || stars >= 3 ? StartGold : GuidePaleStar;
            Fill(card, GuideRecess);
            var art = new Rect(card.x + 1, card.y + 1, card.width - 2, 69);
            Fill(art, Color.Lerp(StartSurface, carry || stars >= 3 ? StartGold : GuideTeal, hover ? .24f : .08f));
            DrawFormationPortrait(new Rect(art.x + 5, art.y + 2, art.width - 10, art.height - 4), unit.CardId);
            ApprovedUi.Border(card, hover ? StartGold : edge);
            var starsBadge = new Rect(card.x + 6, card.y + 6, stars * 12 + 9, 18);
            Fill(starsBadge, GuideRecess);
            StartLabel(starsBadge, new string('★', stars), 12, starInk, 650, TextAnchor.MiddleCenter);
            if (carry)
            {
                var tag = new Rect(card.xMax - 37, card.y + 6, 31, 18);
                Fill(tag, GuideRecess);
                StartLabel(tag, "主C", 11, StartGold, 650, TextAnchor.MiddleCenter);
            }
            StartLabel(new Rect(card.x + 4, card.y + 70, card.width - 8, 24), unit.Name,
                unit.Name.Length > 8 ? 12 : 14, StartInk, 650, TextAnchor.MiddleCenter);
            Fill(new Rect(card.x + 7, card.y + 95, card.width - 14, 1), StartLine);

            var items = loadout?.ItemKeys ?? Array.Empty<string>();
            if (items.Length == 0)
                StartLabel(new Rect(card.x + 5, card.y + 106, card.width - 10, 27),
                    string.IsNullOrWhiteSpace(loadout?.Note) ? "—" : "查看配装说明", 12, StartMuted,
                    alignment: TextAnchor.MiddleCenter);
            for (int i = 0; i < Mathf.Min(3, items.Length); i++)
            {
                float y = card.y + 98 + i * 16;
                DrawSupplyItem(new Rect(card.x + 10, y, 16, 16), items[i]);
                StartLabel(new Rect(card.x + 32, y, card.width - 40, 16), FormationCampaignRun.ItemName(items[i]),
                    12, StartInk);
            }
            if (GUI.Button(card, GUIContent.none, GUIStyle.none)) OpenLineupGuideCharacter(unit.Id);
        }

        int GuideUnitCost(FormationCampaignRules.UnitDefinition unit, bool outsideRun) =>
            unit.Id == "TAL" && !outsideRun ? Campaign?.TalulahCost ?? unit.Cost : unit.Cost;

        void DrawGuideCharacterDetails(Rect panel, FormationLineupGuide guide, FormationCampaignRules.UnitDefinition unit,
            bool outsideRun)
        {
            float x = panel.x + 24;
            int cost = GuideUnitCost(unit, outsideRun);
            bool final = lineupGuideSection == 0;
            int stars = guide.RecommendedStars(unit.Id, final);
            StartLabel(new Rect(x, panel.y + 12, panel.width - 48, 22), guide.Name, 14, StartMuted);
            StartLabel(new Rect(x, panel.y + 37, panel.width - 48, 39), unit.Name, 28, StartInk, 700);

            var portrait = new Rect(x, panel.y + 84, 188, 204);
            Fill(portrait, Color.Lerp(GuideRecess, stars >= 3 ? StartGold : GuideTeal, .16f));
            DrawFormationPortrait(new Rect(portrait.x + 7, portrait.y + 7, portrait.width - 14, portrait.height - 14), unit.CardId);
            ApprovedUi.Border(portrait, StartLine);
            string starLabel = final ? "成型推荐" : "过渡推荐";
            StartLabel(new Rect(portrait.x, portrait.yMax + 7, portrait.width, 24),
                $"{starLabel}  {new string('★', stars)}", 16, stars >= 3 ? StartGold : GuidePaleStar, 650);
            StartLabel(new Rect(portrait.x, portrait.yMax + 33, portrait.width, 24), unit.Role, 14, StartInk, 650);
            string[] traits = unit.Factions.Concat(unit.Styles)
                .Select(tag => FormationCampaignRules.FindRecord(tag)?.Name ?? tag).ToArray();
            StartLabel(new Rect(portrait.x, portrait.yMax + 60, portrait.width, 57), string.Join(" / ", traits), 14,
                GuideTeal, alignment: TextAnchor.UpperLeft, wrap: true);

            float detailX = portrait.xMax + 24;
            var stats = new Rect(detailX, portrait.y, panel.xMax - 24 - detailX, 105);
            DrawGuideCharacterStats(stats, unit, cost);
            var body = new Rect(stats.x, stats.yMax + 15, stats.width, panel.yMax - stats.yMax - 35);
            DrawGuideCharacterBody(body, guide, unit, cost);
        }

        void DrawGuideCharacterStats(Rect stats, FormationCampaignRules.UnitDefinition unit, int cost)
        {
            Fill(stats, GuideRecess);
            ApprovedUi.Border(stats, StartLine);
            var (attack, armor, mr) = unit.Id == "TAL" && cost > 3 ? cost == 5 ? (560f, 26f, 40f) : (310f, 18f, 30f) :
                (unit.Attack, unit.Armor, unit.MagicResistance);
            float health = FormationCampaignRules.BaseHealthAtStar(unit, 1, cost);
            StartLabel(new Rect(stats.x + 12, stats.y + 6, stats.width - 24, 24), "一星基础面板", 15, StartGold, 650);
            float column = (stats.width - 24) / 4;
            string[] values = { $"生命  {health:0}", $"攻击  {attack:0}", $"护甲  {armor:0}", $"法抗  {mr:0}" };
            for (int i = 0; i < values.Length; i++)
                StartLabel(new Rect(stats.x + 12 + i * column, stats.y + 32, column, 24), values[i], 16, StartInk, 650);
            string attacks = unit.Interval > 0 ? $"{unit.DamageType}   攻距 {unit.Range:0.#}格   间隔 {unit.Interval:0.##}秒" : "无常规普攻";
            StartLabel(new Rect(stats.x + 12, stats.y + 58, stats.width - 24, 21), attacks, 14, StartMuted);
            StartLabel(new Rect(stats.x + 12, stats.y + 80, stats.width - 24, 21), GuideSkillCharge(unit, cost), 14, StartMuted);
        }

        static string GuideSkillCharge(FormationCampaignRules.UnitDefinition unit, int cost)
        {
            if (unit.Id == "TAL" && cost > 3) return cost == 5 ? "技力 16/28 · 自然回复" : "技力 12/24 · 自然回复";
            if (unit.Id == "WIS") return "S1 技力 0/3（攻击）   S2 12/24   S3 16/28（自然）";
            return unit.RequiredSP > 0 ? $"技力 {unit.InitialSP:0.#}/{unit.RequiredSP:0.#} · {unit.Recovery}回复" :
                unit.Recovery;
        }

        void DrawGuideCharacterBody(Rect area, FormationLineupGuide guide, FormationCampaignRules.UnitDefinition unit, int cost)
        {
            var loadout = guide.LoadoutFor(unit.Id);
            var items = loadout?.ItemKeys ?? Array.Empty<string>();
            string skill = unit.Id != "TAL" ? unit.Effect : cost switch
            {
                5 => "火雨分六波落下，每波造成 200% 攻击力的法术伤害。灼烧持续 8 秒，每秒造成 40% 攻击力的法术伤害。每行仅命中最前方存活守军。三星每波改为 2500% 真伤，首次施法免伤。",
                4 => "焚城对半径 2.5 格内至多 6 人造成三段各 280% 攻击力的法术伤害。灼烧持续 6 秒，每秒造成 35% 攻击力的法术伤害。选择强化后增加一段，并获得 20% 最大生命护盾。",
                _ => "点燃对半径 2 格内至多 5 人造成 500% 攻击力的法术伤害。灼烧持续 6 秒，每秒造成 20% 攻击力的法术伤害。可以进阶换技能，或强化当前形态。"
            };
            bool useGuideNote = items.Length == 0 && string.IsNullOrWhiteSpace(loadout?.Note) &&
                !string.IsNullOrWhiteSpace(guide.Equipment);
            string loadoutNote = useGuideNote ? guide.Equipment : loadout?.Note;
            if (items.Length == 0 && string.IsNullOrWhiteSpace(loadoutNote)) loadoutNote = "这名角色没有固定推荐装备。";

            float width = area.width - 20;
            var style = new GUIStyle(Text(15, StartInk, TextAnchor.UpperLeft)) { wordWrap = true };
            var skillContent = new GUIContent(skill ?? string.Empty);
            var noteContent = new GUIContent(loadoutNote ?? string.Empty);
            float skillHeight = style.CalcHeight(skillContent, width);
            float noteHeight = string.IsNullOrWhiteSpace(loadoutNote) ? 0 : style.CalcHeight(noteContent, width);
            var itemDescriptions = items.Select(key => new GUIContent(CampaignItemDescription(key))).ToArray();
            float itemTextWidth = width - 47;
            var itemHeights = itemDescriptions.Select(item => 34 + style.CalcHeight(item, itemTextWidth)).ToArray();
            float total = skillHeight + 70 + itemHeights.Sum() + noteHeight;
            lineupGuideCharacterScroll = ApprovedUi.BeginDragScrollView(area, lineupGuideCharacterScroll,
                new Rect(0, 0, width, total));
            try
            {
                StartLabel(new Rect(0, 0, width, 23), "技能", 16, StartGold, 650);
                GUI.Label(new Rect(0, 25, width, skillHeight), skillContent, style);
                float y = 38 + skillHeight;
                StartLabel(new Rect(0, y, width, 23), useGuideNote ? "阵容配装说明" : "推荐配装", 16, StartGold, 650);
                y += 26;
                for (int i = 0; i < items.Length; i++)
                {
                    var tile = new Rect(0, y, width, itemHeights[i] - 3);
                    Fill(tile, GuideRecess);
                    DrawSupplyItem(new Rect(5, y + 6, 32, 32), items[i]);
                    StartLabel(new Rect(43, y + 4, itemTextWidth, 25), FormationCampaignRun.ItemName(items[i]),
                        15, StartInk, 650);
                    GUI.Label(new Rect(43, y + 28, itemTextWidth, itemHeights[i] - 31), itemDescriptions[i], style);
                    y += itemHeights[i];
                }
                if (noteHeight > 0)
                    GUI.Label(new Rect(0, y + 4, width, noteHeight), noteContent, style);
            }
            finally { GUI.EndScrollView(); }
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
