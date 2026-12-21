using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal static readonly Rect FormationTitleAchievementButtonRect = new(55, 498, 235, 49);
        internal static readonly Rect FormationAchievementBackButtonRect = new(52, 24, 140, 36);
        static readonly Rect AchievementToastCorner = new(1004, 500, 260, 62);
        static readonly Rect AchievementToastSummaryCorner = new(1004, 610, 260, 62);
        const float AchievementToastDuration = 6f;
        const float AchievementStampEnd = .44f;
        const string AchievementBatch = "本次获得";
        static readonly Rect AchievementListRect = new(56, 176, 615, 486);
        static readonly Rect AchievementDetailRect = new(702, 176, 522, 486);
        static readonly string[] AchievementFilters = { "全部", "征程", "运营", "阵容", "招牌打法", "挑战" };

        readonly List<FormationAchievementId> formationAchievementNotice = new();
        FormationAchievementId[] formationAchievementBatch = System.Array.Empty<FormationAchievementId>();
        FormationAchievementDefinition formationAchievementSelection;
        FormationStartPage formationAchievementReturn;
        string formationAchievementFilter;
        Vector2 formationAchievementScroll;
        float formationAchievementAge, formationAchievementLastTick = -1f;

        internal bool FormationAchievementsVisible => formationStartPage == FormationStartPage.Achievements;
        internal int FormationAchievementNoticeCount => formationAchievementNotice.Count;
        internal Rect FormationAchievementToastRect => campaignResultSummaryOpen ? AchievementToastSummaryCorner : AchievementToastCorner;
        internal bool FormationAchievementToastVisible => CanShowFormationAchievementNotice &&
            formationAchievementNotice.Count > 0 && formationAchievementAge < AchievementToastDuration;

        // The stamp and the review timeline share the right margin. Pause its lifetime
        // while reading the report, then resume the same batch on return.
        bool CanShowFormationAchievementNotice => Ready && !FormationStartOverlayVisible && !BattleReviewVisible &&
            Campaign?.AchievementTracker != null && !FormationBoardUnfoldActive && !CombatViewActive &&
            !CampaignSettlementKeepsBattleView && !formationMenuOpen && !formationExitOpen && !shopOddsVisible &&
            !formationLineupGuideOpen && !FormationDecisionVisible && !FormationDecisionClosing &&
            Campaign.SupplyPicksRemaining == 0 && (!CampaignModalOpen || campaignResultSummaryOpen) &&
            (CampaignSettlementActionsVisible || campaignResultSummaryOpen ||
                Model.Phase == FormationPhase.Preparation && !CampaignInteractionBlocked && OverflowCount <= 4);

        internal void OpenFormationAchievements() => OpenFormationAchievementBook(System.Array.Empty<FormationAchievementId>());

        void OpenFormationAchievementBook(FormationAchievementId[] batch)
        {
            formationAchievementReturn = formationStartPage;
            formationAchievementBatch = batch;
            formationAchievementFilter = batch.Length == 0 ? AchievementFilters[0] : AchievementBatch;
            formationAchievementSelection = batch.Length == 0 ? FormationAchievements.All.First() : FormationAchievements.Find(batch[0]);
            formationAchievementScroll = Vector2.zero;
            CancelFormationDrag();
            ApprovedUi.ReleaseScrollDrag();
            formationStartPage = FormationStartPage.Achievements;
        }

        internal void CloseFormationAchievements()
        {
            ApprovedUi.ReleaseScrollDrag();
            formationStartPage = formationAchievementReturn;
        }

        void DrawFormationAchievements()
        {
            FormationPrint.Page();
            string returnLabel = formationAchievementReturn == FormationStartPage.Title ? "‹  返回标题" : "‹  返回本局";
            if (FormationPrint.Action(FormationAchievementBackButtonRect, returnLabel, 17, FormationPrint.Blue))
            { CloseFormationAchievements(); return; }

            FormationPrint.Text(new Rect(55, 61, 330, 59), "成就册", 47, FormationPrint.Ink, true);
            FormationPrint.Text(new Rect(909, 75, 313, 38),
                $"已获得 {AchievementArchive.Count} / {FormationAchievements.All.Count} 枚印章", 23,
                FormationPrint.Blue, true, TextAnchor.MiddleRight);
            FormationPrint.RuleLine(56, 123, 1168, 2);
            DrawFormationAchievementFilters();
            DrawFormationAchievementList();
            DrawFormationAchievementDetail();
            FormationPrint.Text(new Rect(56, 674, 1168, 23),
                "成就仅记录正式挑战。计分战斗包括普通战（含战备节点）、遭遇战和首领战。", 13, FormationPrint.Muted);
        }

        void DrawFormationAchievementFilters()
        {
            for (int i = 0; i < AchievementFilters.Length; ++i)
                DrawFormationAchievementFilter(new Rect(56 + 106 * i, 133, 99, 30), AchievementFilters[i]);
            if (formationAchievementBatch.Length > 0)
                DrawFormationAchievementFilter(new Rect(702, 133, 113, 30), AchievementBatch);
        }

        void DrawFormationAchievementFilter(Rect rect, string filter)
        {
            bool active = formationAchievementFilter == filter;
            if (!GuideBookButton(rect, filter, accent: active) || active) return;
            formationAchievementFilter = filter;
            formationAchievementScroll = Vector2.zero;
            formationAchievementSelection = FormationAchievements.All.First(FormationAchievementInFilter);
        }

        bool FormationAchievementInFilter(FormationAchievementDefinition definition) =>
            formationAchievementFilter == AchievementFilters[0] ||
            (formationAchievementFilter == AchievementBatch ? formationAchievementBatch.Contains(definition.Id) :
                formationAchievementFilter == definition.Category);

        void DrawFormationAchievementList()
        {
            float contentHeight = 0;
            foreach (var definition in FormationAchievements.All)
                if (FormationAchievementInFilter(definition)) contentHeight += AchievementRowHeight(definition);

            var content = new Rect(0, 0, AchievementListRect.width - 15, contentHeight);
            formationAchievementScroll = BeginGuideBookScroll(AchievementListRect, formationAchievementScroll, content);
            float y = 0;
            foreach (var definition in FormationAchievements.All)
            {
                if (!FormationAchievementInFilter(definition)) continue;
                float rowHeight = AchievementRowHeight(definition);
                var row = new Rect(0, y, content.width - 5, rowHeight - 6);
                if (row.yMax >= formationAchievementScroll.y && row.yMin <= formationAchievementScroll.y + AchievementListRect.height)
                    DrawFormationAchievementRow(row, definition);
                y += rowHeight;
            }
            GUI.EndScrollView();
        }

        static float AchievementRowHeight(FormationAchievementDefinition definition) =>
            Mathf.Max(82, 45 + FormationPrint.WrappedTextHeight(definition.Requirement, 14, AchievementListRect.width - 113));

        void DrawFormationAchievementRow(Rect row, FormationAchievementDefinition definition)
        {
            var record = AchievementArchive.Get(definition.Id);
            bool selected = formationAchievementSelection?.Id == definition.Id;
            FormationPrint.Panel(row);
            if (selected) Fill(new Rect(row.x, row.y, 3, row.height), FormationPrint.Blue);
            DrawFormationAchievementSeal(new Rect(row.x + 13, row.y + 15, 50, 38),
                record == null ? "待印" : "已获", 14, record != null);
            FormationPrint.Text(new Rect(row.x + 77, row.y + 5, row.width - 164, 29), definition.Title, 21,
                selected ? FormationPrint.Blue : FormationPrint.Ink, true);
            FormationPrint.Text(new Rect(row.xMax - 91, row.y + 9, 78, 22), definition.Category, 13,
                FormationPrint.Muted, false, TextAnchor.MiddleRight);
            FormationPrint.Text(new Rect(row.x + 77, row.y + 35, row.width - 93, row.height - 38),
                definition.Requirement, 14, FormationPrint.Ink, align: TextAnchor.UpperLeft, wrap: true);
            if (GUI.Button(row, GUIContent.none, GUIStyle.none)) formationAchievementSelection = definition;
        }

        void DrawFormationAchievementDetail()
        {
            var definition = formationAchievementSelection;
            if (definition == null) return;
            var record = AchievementArchive.Get(definition.Id);
            var panel = AchievementDetailRect;
            float x = panel.x + 24, y = panel.y + 14, width = panel.width - 48;
            FormationPrint.Panel(panel);
            FormationPrint.Text(new Rect(x, y, 246, 26), definition.Category, 15, FormationPrint.Blue, true);
            FormationPrint.Text(new Rect(x, y + 30, 278, 49), definition.Title, 32, FormationPrint.Ink, true);
            DrawFormationAchievementSeal(new Rect(panel.xMax - 199, y + 11, 164, 63), definition.Title, 20, record != null);
            FormationPrint.RuleLine(x, y + 91, width);

            string status = record != null ? FormationAchievementRecordLabel(record) : "未解锁";
            FormationPrint.Text(new Rect(x, y + 103, width, 31), status, 16,
                record != null ? FormationPrint.Red : FormationPrint.Muted, true);
            FormationPrint.Text(new Rect(x, y + 144, width, 105), definition.Requirement, 20,
                FormationPrint.Ink, align: TextAnchor.UpperLeft, wrap: true);
            FormationPrint.Text(new Rect(x, y + 249, width, 27), FormationAchievementProgress(definition.Id), 16,
                FormationPrint.Blue, true);
            FormationPrint.RuleLine(x, y + 285, width);
            DrawFormationAchievementRecent(x, y + 295, width);
        }

        void DrawFormationAchievementRecent(float x, float y, float width)
        {
            var recent = AchievementArchive.Recent;
            FormationPrint.Text(new Rect(x, y, width, 30), "最近获得", 20, FormationPrint.Ink, true);
            if (recent.Count == 0)
                FormationPrint.Text(new Rect(x, y + 35, width, 25), "尚无印章", 16, FormationPrint.Muted);

            for (int i = 0; i < Mathf.Min(recent.Count, 4); ++i)
            {
                var entry = recent[i];
                var item = FormationAchievements.Find(entry.Id);
                var row = new Rect(x, y + 33 + 31 * i, width, 29);
                if (FormationPrint.Action(new Rect(row.x, row.y, 190, row.height), item.Title, 16, FormationPrint.Red))
                {
                    formationAchievementFilter = item.Category;
                    formationAchievementScroll = Vector2.zero;
                    formationAchievementSelection = item;
                }
                FormationPrint.Text(new Rect(row.x + 193, row.y, width - 193, row.height),
                    FormationAchievementRecordLabel(entry), 13, FormationPrint.Muted, align: TextAnchor.MiddleRight);
            }
        }

        string FormationAchievementProgress(FormationAchievementId id)
        {
            int target = id switch
            {
                FormationAchievementId.MapBossWins => 5,
                FormationAchievementId.PreplanBossWins => 3,
                FormationAchievementId.AdvancedGearCollection => 6,
                _ => 0
            };
            if (target > 0) return $"累计进度  {Mathf.Min(AchievementArchive.Progress(id), target)} / {target}";
            if (Campaign?.AchievementTracker is not { } tracker) return null;
            return id switch
            {
                FormationAchievementId.WinningStreak => $"本局最佳连胜  {Mathf.Min(tracker.BestWinStreak, 6)} / 6",
                FormationAchievementId.AllPlaneBosses => $"本局已击败位面首领  {tracker.BossWins} / 3",
                _ => null
            };
        }

        static string FormationAchievementRecordLabel(FormationAchievementRecord record) => record.Historical ?
            $"历史达成  ·  难度 {record.Difficulty:00}" : $"{record.EarnedDate}  ·  难度 {record.Difficulty:00}";

        static void DrawFormationAchievementSeal(Rect rect, string text, int size, bool earned, float rotation = -3f)
        {
            if (Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            var ink = earned ? FormationPrint.Red : FormationPrint.Rule;
            GUIUtility.RotateAroundPivot(rotation, rect.center);
            ApprovedUi.Border(rect, ink * GUI.color, 2);
            ApprovedUi.Border(new Rect(rect.x + 4, rect.y + 4, rect.width - 8, rect.height - 8), ink * GUI.color);
            FormationPrint.Text(rect, text, size, ink, true, TextAnchor.MiddleCenter);
            GUI.matrix = matrix;
        }

        internal void TickFormationAchievementNotices()
        {
            float now = Time.unscaledTime;
            float elapsed = formationAchievementLastTick < 0 ? 0 : now - formationAchievementLastTick;
            formationAchievementLastTick = now;
            if (!CanShowFormationAchievementNotice) return;

            formationAchievementAge += Mathf.Min(elapsed, .1f);
            if (formationAchievementAge >= AchievementToastDuration) formationAchievementNotice.Clear();
            var tracker = Campaign.AchievementTracker;
            var battle = tracker.TakeUnlocks(afterBattle: true);
            var preparation = tracker.TakeUnlocks(afterBattle: false);
            if (battle.Count == 0 && preparation.Count == 0) return;

            formationAchievementNotice.AddRange(battle);
            formationAchievementNotice.AddRange(preparation);
            formationAchievementAge = 0;
        }

        void ResetFormationAchievementNotice()
        {
            formationAchievementNotice.Clear();
            formationAchievementAge = 0;
            formationAchievementLastTick = -1f;
        }

        bool FormationAchievementToastBlocksPoint(Vector2 point) =>
            FormationAchievementToastVisible && FormationAchievementToastRect.Contains(point);

        void DrawFormationAchievementToast()
        {
            if (!FormationAchievementToastVisible) return;
            var rect = FormationAchievementToastRect;
            float age = formationAchievementAge;
            float appear = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, .18f, age));
            float fade = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.68f, AchievementToastDuration, age));
            float ink = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, .24f, age));
            const float impressionAt = .29f;
            float press = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.15f, impressionAt, age));
            float release = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(impressionAt, AchievementStampEnd, age));
            var oldColor = GUI.color;
            GUI.color = new Color(oldColor.r, oldColor.g, oldColor.b, oldColor.a * appear * fade);
            FormationPrint.Panel(rect);
            float size = Mathf.Lerp(55, 34.5f, press) + 2.5f * release;
            float center = rect.y + Mathf.Lerp(17, 32.5f, press) - 1.5f * release;
            if (ink > 0)
            {
                GUI.color = new Color(oldColor.r, oldColor.g, oldColor.b, oldColor.a * ink * fade);
                DrawFormationAchievementSeal(new Rect(rect.x + 37 - size / 2, center - size / 2, size, size),
                    "获", 19, true, Mathf.Lerp(-11, -4, press));
            }
            GUI.color = new Color(oldColor.r, oldColor.g, oldColor.b, oldColor.a * appear * fade);
            int count = formationAchievementNotice.Count;
            string caption = count == 1 ? FormationAchievements.Find(formationAchievementNotice[0]).Title : $"获得 {count} 项成就";
            FormationPrint.Text(new Rect(rect.x + 68, rect.y + 6, 179, 19), "成就解锁  ›", 13, FormationPrint.Red, true);
            FormationPrint.Text(new Rect(rect.x + 68, rect.y + 25, 179, 32), caption, 21, FormationPrint.Ink, true);
            GUI.color = oldColor;
            if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
            {
                OpenFormationAchievementBook(formationAchievementNotice.ToArray());
                ResetFormationAchievementNotice();
            }
        }
    }
}
