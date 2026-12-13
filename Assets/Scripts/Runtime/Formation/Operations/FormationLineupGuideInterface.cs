using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal static readonly Rect FormationGuideButtonRect = new Rect(1155, 20, 59, 36);
        static readonly Rect TrialLineupGuideButtonRect = new Rect(763, 79, 221, 25);
        internal static readonly Rect FormationTitleGuideButtonRect = new Rect(55, 388, 235, 49);
        static readonly Color GuideFinalOfferStar = new Color32(255, 161, 85, 255);
        static readonly Color GuideTransitionOfferStar = new Color32(88, 187, 255, 255);
        static readonly string[] GuideSections = { "成型角色", "过渡角色", "运营与站位" };

        FormationLineupGuideLibrary lineupGuideLibrary;
        FormationLineupGuide lineupGuideDraft;
        bool formationLineupGuideOpen, lineupGuideShowCustom, lineupGuideConfirmDelete;
        int lineupGuideSection;
        bool lineupGuideCharacterFinal;
        string lineupGuideViewed, lineupGuideCharacter, lineupGuideItem;
        Vector2 lineupGuideDetailScroll, lineupGuideCharacterScroll;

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
            lineupBookPopulation = 0;
            RebuildLineupBookIndex();
            FocusLineupGuide(selected.Id);
        }

        void CloseFormationLineupGuide()
        {
            formationLineupGuideOpen = false;
            lineupGuideDraft = null;
            lineupGuideCharacter = lineupGuideItem = null;
            lineupGuideConfirmDelete = false;
        }

        void BackFromFormationLineupGuide()
        {
            if (lineupGuideConfirmDelete) { lineupGuideConfirmDelete = false; return; }
            if (lineupGuideDraft != null) { CloseLineupGuideEditor(null); return; }
            if (lineupGuideItem != null) { lineupGuideItem = null; return; }
            if (lineupGuideCharacter != null) { lineupGuideCharacter = null; return; }
            CloseFormationLineupGuide();
            if (formationStartPage == FormationStartPage.LineupGuides)
                formationStartPage = FormationStartPage.Title;
        }

        void FocusLineupGuide(string id)
        {
            lineupGuideViewed = id;
            int index = lineupBookEntries.FindIndex(entry => entry.Id == id);
            lineupBookPage = Math.Max(0, index) / BookEntriesPerPage;
            lineupGuideCharacter = lineupGuideItem = null;
            lineupGuideSection = 0;
            lineupGuideDetailScroll = Vector2.zero;
            lineupGuideConfirmDelete = false;
        }

        void CloseLineupGuideEditor(string selectedId)
        {
            lineupGuideDraft = null;
            if (string.IsNullOrEmpty(selectedId)) return;
            lineupGuideShowCustom = true;
            lineupBookPopulation = 0;
            RebuildLineupBookIndex();
            FocusLineupGuide(selectedId);
        }

        bool ApplyFormationLineupGuide(string id)
        {
            if (!formationLineupGuideOpen || FormationStartOverlayVisible ||
                Model.Phase != FormationPhase.Preparation || !LineupGuides.Select(id)) return false;
            RememberFormationAchievementGuide(Campaign);
            return true;
        }

        void RememberFormationAchievementGuide(FormationCampaignRun campaign)
        {
            if (campaign?.AchievementTracker is not { } tracker || campaign.CurrentNode.Plane != 1) return;
            var guide = LineupGuides.Custom.FirstOrDefault(entry => entry.Id == LineupGuides.SelectedId);
            tracker.RecordCustomGuide(guide?.FinalCards.FirstOrDefault(), guide?.FinalCards);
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
            int recommendation = LineupGuides.ShopRecommendation(id, Shop?.Bench);
            if (recommendation == 0) return;
            Color previous = GUI.color;
            GUI.color = new Color32(45, 55, 64, 255);
            GUI.DrawTexture(new Rect(card.x + 7.5f, card.y + 40, 25, 25), formationStar);
            GUI.color = recommendation == 2 ? GuideFinalOfferStar : GuideTransitionOfferStar;
            GUI.DrawTexture(new Rect(card.x + 8.5f, card.y + 41, 23, 23), formationStar);
            GUI.color = previous;
        }

        void OpenLineupGuideCharacter(string id)
        {
            lineupGuideCharacter = FormationCampaignRules.Find(id)?.Id;
            lineupGuideCharacterFinal = lineupGuideSection != 1;
            lineupGuideItem = null;
            lineupGuideCharacterScroll = Vector2.zero;
        }

        int GuideUnitCost(FormationCampaignRules.UnitDefinition unit, bool outsideRun) =>
            unit.Id == "TAL" && !outsideRun ? Campaign?.TalulahCost ?? unit.Cost : unit.Cost;

        void DrawGuideCharacterDetails(Rect panel, FormationLineupGuide guide, FormationCampaignRules.UnitDefinition unit,
            bool outsideRun)
        {
            float x = panel.x + 24;
            int cost = GuideUnitCost(unit, outsideRun);
            bool final = lineupGuideCharacterFinal;
            int stars = guide.RecommendedStars(unit.Id, final);
            GuideBookLabel(new Rect(x, panel.y + 12, panel.width - 48, 22), guide.Name, 14, FormationPrint.Muted);
            GuideBookLabel(new Rect(x, panel.y + 37, panel.width - 48, 39), unit.Name, 28, FormationPrint.Ink, 700);

            var portrait = new Rect(x, panel.y + 84, 188, 204);
            Fill(portrait, Color.Lerp(GuideWash, stars >= 3 ? FormationPrint.Red : FormationPrint.Blue, .16f));
            DrawFormationPortrait(new Rect(portrait.x + 7, portrait.y + 7, portrait.width - 14, portrait.height - 14), unit.CardId);
            ApprovedUi.Border(portrait, FormationPrint.Rule);
            string starLabel = final ? "成型推荐" : "过渡推荐";
            GuideBookLabel(new Rect(portrait.x, portrait.yMax + 7, portrait.width, 24),
                $"{starLabel}  {new string('★', stars)}", 16, stars >= 3 ? FormationPrint.Red : FormationPrint.Muted, 650);
            GuideBookLabel(new Rect(portrait.x, portrait.yMax + 33, portrait.width, 24), unit.Role, 14, FormationPrint.Ink, 650);
            string[] traits = unit.Factions.Concat(unit.Styles)
                .Select(tag => FormationCampaignRules.FindRecord(tag)?.Name ?? tag).ToArray();
            GuideBookLabel(new Rect(portrait.x, portrait.yMax + 60, portrait.width, 57), string.Join(" / ", traits), 14,
                FormationPrint.Blue, alignment: TextAnchor.UpperLeft, wrap: true);

            float detailX = portrait.xMax + 24;
            var stats = new Rect(detailX, portrait.y, panel.xMax - 24 - detailX, 105);
            DrawGuideCharacterStats(stats, unit, cost);
            var body = new Rect(stats.x, stats.yMax + 15, stats.width, panel.yMax - stats.yMax - 35);
            DrawGuideCharacterBody(body, guide, unit, cost);
        }

        void DrawGuideCharacterStats(Rect stats, FormationCampaignRules.UnitDefinition unit, int cost)
        {
            Fill(stats, GuideWash);
            ApprovedUi.Border(stats, FormationPrint.Rule);
            var (attack, armor, mr) = unit.Id == "TAL" && cost > 3 ? cost == 5 ? (560f, 26f, 40f) : (310f, 18f, 30f) :
                (unit.Attack, unit.Armor, unit.MagicResistance);
            float health = FormationCampaignRules.BaseHealthAtStar(unit, 1, cost);
            GuideBookLabel(new Rect(stats.x + 12, stats.y + 6, stats.width - 24, 24), "一星基础面板", 15, FormationPrint.Red, 650);
            float column = (stats.width - 24) / 4;
            string[] values = { $"生命  {health:0}", $"攻击  {attack:0}", $"护甲  {armor:0}", $"法抗  {mr:0}" };
            for (int i = 0; i < values.Length; i++)
                GuideBookLabel(new Rect(stats.x + 12 + i * column, stats.y + 32, column, 24), values[i], 16, FormationPrint.Ink, 650);
            string attacks = unit.Interval > 0 ? $"{unit.DamageType}   攻距 {unit.Range:0.#}格   间隔 {unit.Interval:0.##}秒" : "无常规普攻";
            GuideBookLabel(new Rect(stats.x + 12, stats.y + 58, stats.width - 24, 21), attacks, 14, FormationPrint.Muted);
            GuideBookLabel(new Rect(stats.x + 12, stats.y + 80, stats.width - 24, 21), GuideSkillCharge(unit, cost), 14, FormationPrint.Muted);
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
            string skill = unit.Id != "TAL" ? FormationAssaultTuning.Describe(unit.Id, unit.Effect, PvpModeActive) : cost switch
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
            var style = GuideBookBodyStyle(15);
            var skillContent = new GUIContent(skill ?? string.Empty);
            var noteContent = new GUIContent(loadoutNote ?? string.Empty);
            float skillHeight = style.CalcHeight(skillContent, width);
            float noteHeight = string.IsNullOrWhiteSpace(loadoutNote) ? 0 : style.CalcHeight(noteContent, width);
            var itemDescriptions = items.Select(key => new GUIContent(CampaignItemDescription(key))).ToArray();
            float itemTextWidth = width - 47;
            var itemHeights = itemDescriptions.Select(item => 34 + style.CalcHeight(item, itemTextWidth)).ToArray();
            float total = skillHeight + 70 + itemHeights.Sum() + noteHeight;
            lineupGuideCharacterScroll = BeginGuideBookScroll(area, lineupGuideCharacterScroll,
                new Rect(0, 0, width, total));
            try
            {
                GuideBookLabel(new Rect(0, 0, width, 23), "技能", 16, FormationPrint.Red, 650);
                GUI.Label(new Rect(0, 25, width, skillHeight), skillContent, style);
                float y = 38 + skillHeight;
                GuideBookLabel(new Rect(0, y, width, 23), useGuideNote ? "阵容配装说明" : "推荐配装", 16, FormationPrint.Red, 650);
                y += 26;
                for (int i = 0; i < items.Length; i++)
                {
                    var tile = new Rect(0, y, width, itemHeights[i] - 3);
                    Fill(tile, GuideWash);
                    DrawSupplyItem(new Rect(5, y + 6, 32, 32), items[i]);
                    GuideBookLabel(new Rect(43, y + 4, itemTextWidth, 25), FormationCampaignRun.ItemName(items[i]),
                        15, FormationPrint.Ink, 650);
                    GUI.Label(new Rect(43, y + 28, itemTextWidth, itemHeights[i] - 31), itemDescriptions[i], style);
                    if (GUI.Button(tile, GUIContent.none, GUIStyle.none)) lineupGuideItem = items[i];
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
            var bodyStyle = GuideBookBodyStyle(17);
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
                GuideBookLabel(new Rect(area.x, area.y, area.width, 36), "尚未填写", 15, FormationPrint.Muted);
                return;
            }

            lineupGuideDetailScroll = BeginGuideBookScroll(area, lineupGuideDetailScroll,
                new Rect(0, 0, width, total));
            try
            {
                float y = 0;
                foreach (var section in sections)
                {
                    if (string.IsNullOrWhiteSpace(section.body)) continue;
                    sizing.text = section.body;
                    float height = bodyStyle.CalcHeight(sizing, width);
                    GuideBookLabel(new Rect(0, y, width, 25), section.title, 15, FormationPrint.Red, 650);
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
            Fill(box, FormationPrint.Paper);
            ApprovedUi.Border(box, FormationPrint.Red);
            GuideBookLabel(new Rect(395, 501, 760, 37), $"删除「{guide.Name}」？", 21, FormationPrint.Ink, 650);
            if (GuideBookButton(new Rect(930, 577, 104, 36), "取消")) lineupGuideConfirmDelete = false;
            if (GuideBookButton(new Rect(1044, 577, 123, 36), "确认删除", accent: true) && LineupGuides.DeleteCustom(guide.Id))
            {
                RebuildLineupBookIndex();
                FocusLineupGuide(lineupBookEntries.FirstOrDefault()?.Id);
            }
        }
    }
}
