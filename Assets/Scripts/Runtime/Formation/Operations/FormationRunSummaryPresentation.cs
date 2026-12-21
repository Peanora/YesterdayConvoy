using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        internal static readonly Rect FormationTitleMatchHistoryButtonRect = new(55, 553, 235, 49);
        static readonly string[] MatchHistoryFilterLabels = { "全部", "仅通关", "未通关" };

        FormationMatchHistoryArchive formationMatchHistoryArchive;
        FormationMatchRecord activeFinishedMatchRecord;
        FormationCampaignRun activeRecordedCampaignRun;
        float campaignRunSummaryElapsed;
        bool campaignRunSummaryWasOpen;
        Vector2 runSummaryDamageScroll;
        Vector2 matchHistoryListScroll;
        Vector2 matchHistoryDamageScroll;
        int matchHistoryFilterIndex;
        string matchHistorySelectedId;

        internal FormationMatchHistoryArchive MatchHistoryArchive =>
            formationMatchHistoryArchive ??= FormationMatchHistoryArchive.Load();
        internal bool FormationMatchHistoryVisible => formationStartPage == FormationStartPage.MatchHistory;
        internal FormationMatchRecord ActiveFinishedMatchRecord => activeFinishedMatchRecord;

        internal void AttachMatchHistoryArchive(FormationMatchHistoryArchive archive)
        {
            formationMatchHistoryArchive = archive;
        }

        internal void OpenFormationMatchHistory()
        {
            CancelFormationDrag();
            ApprovedUi.ReleaseScrollDrag();
            matchHistoryFilterIndex = 0;
            matchHistoryListScroll = Vector2.zero;
            matchHistoryDamageScroll = Vector2.zero;
            matchHistorySelectedId = MatchHistoryArchive.Records.FirstOrDefault()?.Id;
            formationStartPage = FormationStartPage.MatchHistory;
        }

        internal void CloseFormationMatchHistory()
        {
            ApprovedUi.ReleaseScrollDrag();
            formationStartPage = FormationStartPage.Title;
        }

        internal FormationMatchRecord CaptureFinishedRunRecord(bool persist = true)
        {
            if (Campaign == null || !Campaign.Finished) return null;
            if (activeRecordedCampaignRun == Campaign && activeFinishedMatchRecord != null)
                return activeFinishedMatchRecord;

            var record = BuildCurrentRunMatchRecord();
            activeRecordedCampaignRun = Campaign;
            activeFinishedMatchRecord = record;
            if (persist && !Campaign.IsPractice && record != null)
                MatchHistoryArchive.Record(record);
            return record;
        }

        FormationMatchRecord BuildCurrentRunMatchRecord()
        {
            if (Campaign == null) return null;
            var diffResult = Campaign.DifficultyResult;
            var board = maps != null ? maps.ActiveBoard : Campaign.CurrentBoard;
            string nodeKind = Campaign.CurrentNode.Kind == "战斗战备" ? "战斗" : Campaign.CurrentNode.Kind;
            if (nodeKind == "奖励") nodeKind = "奖励战";

            string bossName = "";
            if (Model != null)
            {
                var bossGuard = Model.Defenders.FirstOrDefault(d => Model.IsBossDefender(d));
                if (bossGuard != null) bossName = bossGuard.Name;
            }

            // Build deployed lineup records with stars & equipped item keys
            var lineupUnits = new List<FormationMatchUnitRecord>();
            if (Session != null && Shop != null)
            {
                var deployed = Session.Seats.Lineup(Shop.Bench)
                    .OrderByDescending(p => Shop.Definition(p.Id)?.Cost ?? 1)
                    .ThenByDescending(p => p.Star)
                    .ThenBy(p => Shop.Definition(p.Id)?.Name ?? p.Id, StringComparer.Ordinal);
                foreach (var piece in deployed)
                {
                    var def = Shop.Definition(piece.Id);
                    var unitDef = FormationUnitCatalog.Find(piece.Id);
                    var equipKeys = Campaign.Equipment(piece.Instance).Select(e => e.Key).ToArray();
                    lineupUnits.Add(new FormationMatchUnitRecord
                    {
                        CardId = piece.Id,
                        ArtId = unitDef?.ArtId ?? piece.Id,
                        Name = def?.Name ?? unitDef?.Name ?? piece.Id,
                        Cost = def?.Cost ?? 1,
                        Star = piece.Star,
                        EquipmentKeys = equipKeys
                    });
                }
            }
            if (lineupUnits.Count == 0 && Model != null)
            {
                foreach (var unit in Model.Units.Where(u => u.Enabled))
                {
                    var unitDef = FormationUnitCatalog.Find(unit.ArtId);
                    string cardId = unitDef?.CardId ?? ("CARD_" + unit.ArtId);
                    lineupUnits.Add(new FormationMatchUnitRecord
                    {
                        CardId = cardId,
                        ArtId = unit.ArtId,
                        Name = unit.Name,
                        Cost = Shop?.Definition(cardId)?.Cost ?? 1,
                        Star = unit.Star,
                        EquipmentKeys = Array.Empty<string>()
                    });
                }
            }

            // Build active synergy trait records
            var traitRecords = new List<FormationMatchTraitRecord>();
            if (Shop != null)
            {
                foreach (var view in FormationTraitView.List(Campaign, Shop, includeEmpty: false))
                {
                    if (!view.Active) continue;
                    traitRecords.Add(new FormationMatchTraitRecord
                    {
                        Id = view.Id,
                        Name = view.Name,
                        Count = view.Count,
                        ActiveLevel = view.ActiveLevel,
                        Grade = (int)view.Grade
                    });
                }
            }

            // Build final stage damage leaderboard
            var damageRecords = new List<FormationMatchDamageRecord>();
            if (Model != null)
            {
                var rows = FormationDamageRankingRows();
                foreach (var row in rows)
                {
                    var unit = Model.Units.FirstOrDefault(u => u.Enabled &&
                        (FormationUnitCatalog.Find(u.ArtId)?.CardId ?? "CARD_" + u.ArtId) == row.CardId);
                    bool commander = IsCommanderRanking(row.CardId);
                    var catalogDef = FormationUnitCatalog.Find(row.CardId);
                    damageRecords.Add(new FormationMatchDamageRecord
                    {
                        CardId = row.CardId,
                        ArtId = commander ? row.CardId : unit?.ArtId ?? catalogDef?.ArtId ?? (row.Shared ? "B13" : row.CardId),
                        Name = row.Name,
                        Cost = DamageRowCost(row.CardId),
                        Star = commander ? 0 : unit?.Star ?? 1,
                        Damage = Mathf.Max(0f, row.Damage),
                        Shared = row.Shared
                    });
                }
            }

            var preplanRecord = FormationCampaignRules.FindRecord(Campaign.PreplanId);
            var augmentNames = Campaign.AugmentIds
                .Select(id => FormationCampaignRules.FindRecord(id)?.Name ?? id)
                .Where(name => !string.IsNullOrEmpty(name))
                .ToArray();
            var tagNames = (diffResult?.Tags ?? Campaign.DifficultyTags)
                .Select(tag => tag.Name)
                .Where(name => !string.IsNullOrEmpty(name))
                .ToArray();

            var record = new FormationMatchRecord
            {
                Id = Guid.NewGuid().ToString("N"),
                FinishedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                Seed = seed,
                Won = Campaign.Won,
                Difficulty = diffResult?.Difficulty ?? Campaign.Difficulty,
                Grade = diffResult?.Grade ?? (Campaign.Won ? FormationDifficultyProgress.GradeFor(Campaign.SquadHP) : ""),
                SquadHP = diffResult?.SquadHP ?? Campaign.SquadHP,
                PointsAwarded = diffResult?.PointsAwarded ?? 0,
                UnlockedDifficulty = diffResult?.UnlockedDifficulty ?? 0,
                FinalNodeId = Campaign.CurrentNode.Id,
                FinalNodeKind = nodeKind,
                FinalBoardName = FormationBattleMaps.DisplayName(board),
                FinalBossName = bossName,
                FinalBattleSeconds = Model != null ? (float)Model.Clock : 0f,
                Level = Shop?.Level ?? 1,
                Gold = Shop?.Gold ?? 0,
                Hope = Campaign.Hope,
                WinStreak = Shop?.WinStreak ?? 0,
                PreplanName = preplanRecord?.Name ?? "无",
                AugmentNames = augmentNames,
                DifficultyTags = tagNames,
                Lineup = lineupUnits.ToArray(),
                Traits = traitRecords.ToArray(),
                FinalDamageRanking = damageRecords.ToArray(),
                TotalFinalDamage = damageRecords.Sum(r => r.Damage)
            };
            record.Normalize();
            return record;
        }

        static readonly Color PrintPaperCard = new Color32(248, 241, 226, 255);
        static readonly Color PrintPaperWarm = new Color32(241, 231, 208, 255);
        static readonly Color PrintPaperSelected = new Color32(236, 222, 192, 255);
        static readonly Color PrintPaperHover = new Color32(244, 235, 214, 255);
        static readonly Color PrintTrackBg = new Color32(223, 211, 186, 255);
        static readonly Color PrintTeal = new Color32(47, 108, 99, 255);
        static readonly Color PrintGoldInk = new Color32(146, 98, 24, 255);

        static void SummaryText(Rect rect, string text, int size, Color color, float alpha = 1f,
            int weight = 400, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text) || alpha <= .001f) return;
            var prev = GUI.color;
            GUI.color = new Color(prev.r, prev.g, prev.b, prev.a * alpha);
            FormationPrint.Text(rect, text, size, color, weight >= 600, align, wrap);
            GUI.color = prev;
        }

        static void DrawPrintAlphaPanel(Rect rect, float alpha, bool warm = false, Color? borderColor = null)
        {
            if (Event.current.type != EventType.Repaint || alpha <= .001f) return;
            var prev = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            if (!warm)
            {
                FormationPrint.Panel(rect);
            }
            else
            {
                Fill(rect, PrintPaperWarm);
                var grain = FormationPrint.Asset("paper");
                if (grain != null)
                {
                    GUI.color = new Color(1f, 1f, 1f, alpha * .18f);
                    GUI.DrawTextureWithTexCoords(rect, grain,
                        new Rect(rect.x / 350f, -rect.yMax / 350f, rect.width / 350f, rect.height / 350f));
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                }
                ApprovedUi.Border(rect, borderColor ?? FormationPrint.Rule);
            }
            if (borderColor.HasValue && !warm)
                ApprovedUi.Border(rect, borderColor.Value);
            GUI.color = prev;
        }

        static string FormatSummaryDamage(float damage)
        {
            if (damage >= 1000000f) return FormattableString.Invariant($"{damage / 10000f:0.0}万");
            if (damage >= 100000f) return FormattableString.Invariant($"{damage / 10000f:0.00}万");
            return FormattableString.Invariant($"{damage:N0}");
        }

        static Texture2D RunSummaryDamageBarTexture(int rank) =>
            FormationHudChrome.BuildTexture("run-summary-print-bar-" + Math.Min(rank, 3), 128, 12, (x, y) =>
            {
                float u = (x + .5f) / 128f;
                Color left, right;
                if (rank == 0) { left = new Color32(158, 57, 41, 255); right = new Color32(194, 92, 54, 255); }
                else if (rank == 1) { left = new Color32(51, 71, 95, 255); right = new Color32(78, 108, 140, 255); }
                else if (rank == 2) { left = new Color32(47, 108, 99, 255); right = new Color32(74, 138, 126, 255); }
                else { left = new Color32(118, 106, 88, 255); right = new Color32(146, 132, 110, 255); }
                Color c = Color.Lerp(left, right, u);
                c.a = 1f;
                return c;
            });

        void DrawCampaignFinishedSummary()
        {
            var record = CaptureFinishedRunRecord(persist: true);
            if (record == null) return;

            if (!campaignRunSummaryWasOpen)
            {
                campaignRunSummaryWasOpen = true;
                campaignRunSummaryElapsed = 0f;
                runSummaryDamageScroll = Vector2.zero;
            }
            if (Event.current.type == EventType.Layout)
                campaignRunSummaryElapsed = Mathf.Min(6f, campaignRunSummaryElapsed + Mathf.Min(Time.unscaledDeltaTime, .05f));

            float elapsed = campaignRunSummaryElapsed;
            float appear = SettlementMotion(elapsed, 0f, .28f);
            bool won = record.Won;

            // 1. Warm printed paper canvas matching all out-of-run pages
            if (Event.current.type == EventType.Repaint)
            {
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, appear);
                FormationPrint.Page();
                Fill(new Rect(0, 0, 1280, 3), SettlementFade(won ? FormationPrint.Red : FormationPrint.Ink, appear * .92f));
                Fill(new Rect(0, 717, 1280, 3), SettlementFade(FormationPrint.Rule, appear * .85f));
                GUI.color = prev;
            }

            // 2. Printed Archival Header Banner
            var headerRect = new Rect(40, 22, 1200, 110);
            DrawMatchReportHeader(headerRect, record, elapsed, appear, compact: false);

            if (AwaitingOptionalRewards && FormationPrint.Action(new Rect(headerRect.xMax - 44, headerRect.y + 10, 32, 28), "×", 18, FormationPrint.Muted, align: TextAnchor.MiddleCenter))
            {
                CloseCampaignPanels();
                return;
            }

            // 3. Left Column: Final Stage Output Ranking (最终关输出排行榜)
            float contentReveal = SettlementMotion(elapsed, .12f, .44f);
            float contentRise = 8f * (1f - contentReveal);
            var dmgRect = new Rect(40, 146 + contentRise, 484, 486);
            DrawMatchDamageRankingPanel(dmgRect, record, elapsed, contentReveal, ref runSummaryDamageScroll, compact: false);

            // 4. Right Column: Lineup + Equipment + Active Synergies + Strategic Build
            var lineupRect = new Rect(540, 146 + contentRise, 700, 250);
            DrawMatchLineupPanel(lineupRect, record, contentReveal, compact: false);

            var synergyRect = new Rect(540, 406 + contentRise, 700, 104);
            DrawMatchSynergyPanel(synergyRect, record, contentReveal, compact: false);

            var buildRect = new Rect(540, 520 + contentRise, 700, 112);
            DrawMatchBuildPanel(buildRect, record, contentReveal, compact: false);

            // 5. Bottom Action Bar
            float actionAlpha = SettlementMotion(elapsed, .26f, .54f);
            DrawRunSummaryBottomBar(record, actionAlpha);
        }

        void DrawRunSummaryBottomBar(FormationMatchRecord record, float alpha)
        {
            if (alpha <= .001f) return;
            var bar = new Rect(40, 646, 1200, 54);
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(bar.x, bar.y, bar.width, 1), SettlementFade(FormationPrint.Rule, alpha));

            if (!Campaign.IsPractice)
            {
                SummaryText(new Rect(bar.x + 2, bar.y + 12, 500, 32),
                    "本局阵容、配装与最终关输出已自动归档至「对局记录」", 13, FormationPrint.Muted, alpha, 500);
            }

            var prevColor = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            try
            {
                if (Campaign.DifficultyResult is { } result)
                {
                    int next = result.Difficulty + 1;
                    bool canAdvance = result.Won && FormationProgress.CanPlay(next);
                    var homeRect = new Rect(bar.xMax - 432, bar.y + 10, 184, 38);
                    var nextRect = new Rect(bar.xMax - 232, bar.y + 10, 232, 38);
                    if (FormationPrint.Action(homeRect, "返回主页", active: true, accent: false))
                    {
                        campaignRunSummaryWasOpen = false;
                        OpenFormationStart(canAdvance ? next : result.Difficulty);
                        return;
                    }
                    if (FormationPrint.Action(nextRect, canAdvance ? $"挑战难度 {next:00}  ›" : "再来一局  ›",
                        active: true, accent: true, accentColor: record.Won ? FormationPrint.Red : FormationPrint.Blue))
                    {
                        campaignRunSummaryWasOpen = false;
                        LaunchFormationDifficulty(canAdvance ? next : result.Difficulty);
                    }
                    return;
                }

                var restartRect = new Rect(bar.xMax - 232, bar.y + 10, 232, 38);
                if (FormationPrint.Action(restartRect, "重新开始  ›",
                    active: true, accent: true, accentColor: FormationPrint.Red))
                {
                    campaignRunSummaryWasOpen = false;
                    ResetDemo();
                }
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        void DrawMatchReportHeader(Rect rect, FormationMatchRecord record, float elapsed, float alpha, bool compact)
        {
            bool won = record.Won;
            if (Event.current.type == EventType.Repaint)
            {
                DrawPrintAlphaPanel(rect, alpha, warm: false, borderColor: won ? FormationPrint.Red : FormationPrint.Rule);
                Fill(new Rect(rect.x + 1, rect.y + 1, 4, rect.height - 2),
                    SettlementFade(won ? FormationPrint.Red : FormationPrint.Ink, alpha));

                // Subtle printed seal watermark in right background on victory
                if (won && !compact)
                {
                    var seal = FormationPrint.Asset("battle-order-seal");
                    if (seal != null)
                    {
                        var prev = GUI.color;
                        var m = GUI.matrix;
                        var sRect = new Rect(rect.xMax - 116, rect.y + 6, 94, 94);
                        GUI.color = new Color(1f, 1f, 1f, alpha * .14f);
                        GUIUtility.RotateAroundPivot(-9f, sRect.center);
                        GUI.DrawTexture(sRect, seal, ScaleMode.ScaleToFit, true);
                        GUI.matrix = m;
                        GUI.color = prev;
                    }
                }
            }

            // Printed Stamp / Grade Seal on left
            float embSize = compact ? 70f : 82f;
            float stampScale = compact ? 1f : Mathf.Lerp(1.22f, 1f, SettlementOvershoot(elapsed, .06f, .38f));
            var emblem = new Rect(rect.x + 18f, rect.center.y - embSize * .5f, embSize, embSize);
            Color sealColor = won ? FormationPrint.Red : FormationPrint.Ink;
            if (Event.current.type == EventType.Repaint)
            {
                var prevM = GUI.matrix;
                if (!compact && Mathf.Abs(stampScale - 1f) > .002f)
                    GUIUtility.ScaleAroundPivot(new Vector2(stampScale, stampScale), emblem.center);
                Fill(emblem, SettlementFade(won ? new Color32(250, 240, 224, 255) : PrintPaperWarm, alpha));
                ApprovedUi.Border(emblem, SettlementFade(sealColor, alpha), 2f);
                ApprovedUi.Border(new Rect(emblem.x + 4, emblem.y + 4, emblem.width - 8, emblem.height - 8),
                    SettlementFade(sealColor, alpha * .65f), 1f);
                GUI.matrix = prevM;
            }
            SummaryText(new Rect(emblem.x, emblem.y + 6, emblem.width, 16), won ? "综合评级" : "终局",
                10, FormationPrint.Muted, alpha, 700, TextAnchor.MiddleCenter);
            string gradeLabel = won ? (string.IsNullOrEmpty(record.Grade) ? "胜" : record.Grade) : "败";
            SummaryText(new Rect(emblem.x, emblem.y + (compact ? 18 : 20), emblem.width, embSize - 24),
                gradeLabel, compact ? 34 : 42, sealColor, alpha, 700, TextAnchor.MiddleCenter);

            // Title & operational tags
            float tx = emblem.xMax + 18f;
            var diffPill = new Rect(tx, rect.y + (compact ? 12 : 16), 72, 22);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(diffPill, SettlementFade(won ? FormationPrint.Red : FormationPrint.Blue, alpha));
            }
            SummaryText(diffPill, $"难度 {record.Difficulty:00}", 12,
                FormationPrint.PanelPaper, alpha, 700, TextAnchor.MiddleCenter);

            string stageInfo = $"{record.FinalNodeId} {record.FinalNodeKind} · {record.FinalBoardName}";
            if (!string.IsNullOrEmpty(record.FinalBossName)) stageInfo += $" · 首领 {record.FinalBossName}";
            if (record.FinalBattleSeconds > .05f) stageInfo += $" · 终战 {record.FinalBattleSeconds:0.0}秒";
            SummaryText(new Rect(diffPill.xMax + 10, diffPill.y, rect.xMax - diffPill.xMax - (compact ? 344 : 454), 22),
                stageInfo, compact ? 12 : 13, FormationPrint.Blue, alpha, 600);

            string mainTitle = won ? "全线突破 · 挑战通关" : "征程止步 · 挑战结束";
            SummaryText(new Rect(tx, rect.y + (compact ? 36 : 42), 460, 42), mainTitle, compact ? 26 : 34,
                FormationPrint.Ink, alpha, 700);

            if (!compact)
                SummaryText(new Rect(tx, rect.yMax - 24, 480, 18),
                    won ? "三面全线贯通 · 战报归档" : "本轮推演结束 · 战报归档",
                    11, FormationPrint.Muted, alpha, 500);
            else if (!string.IsNullOrEmpty(record.FinishedAt))
                SummaryText(new Rect(tx, rect.yMax - 22, 320, 18), $"记录时间  {record.FinishedAt}", 11,
                    FormationPrint.Muted, alpha);

            // Right KPI readings (matching FormationStartConsole.DrawDifficultyReadings)
            float w1 = compact ? 96f : 134f;
            float w2 = compact ? 74f : 108f;
            float w3 = compact ? 148f : 184f;
            float metricsW = w1 + w2 + w3;
            float mx = rect.xMax - metricsW - (compact ? 12f : (AwaitingOptionalRewards ? 58f : 22f));
            DrawSummaryKpi(new Rect(mx, rect.y + (compact ? 14 : 18), w1 - 4, rect.height - 28),
                "队伍生命", $"{record.SquadHP}/100",
                record.SquadHP >= 80 ? PrintTeal : record.SquadHP > 0 ? FormationPrint.Blue : FormationPrint.Red,
                alpha, compact);
            DrawSummaryKpi(new Rect(mx + w1, rect.y + (compact ? 14 : 18), w2 - 4, rect.height - 28),
                "属性点", $"+{record.PointsAwarded}", FormationPrint.Red, alpha, compact);
            DrawSummaryKpi(new Rect(mx + w1 + w2, rect.y + (compact ? 14 : 18), w3, rect.height - 28),
                "军团等级", $"{record.Level}级 · {record.Gold}金", FormationPrint.Ink, alpha, compact);

            if (record.UnlockedDifficulty > 0 && !compact)
            {
                var unlockPill = new Rect(mx, rect.yMax - 26, 168, 20);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(unlockPill, SettlementFade(new Color32(250, 238, 218, 255), alpha));
                    ApprovedUi.Border(unlockPill, SettlementFade(FormationPrint.Red, alpha * .85f));
                }
                SummaryText(unlockPill, $"◆ 已解锁难度 {record.UnlockedDifficulty:00}", 11,
                    FormationPrint.Red, alpha, 700, TextAnchor.MiddleCenter);
            }
        }

        static void DrawSummaryKpi(Rect rect, string caption, string value, Color valueColor, float alpha, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(rect.x - 4, rect.y + 8, 1, rect.height - 16), SettlementFade(FormationPrint.Hairline, alpha));
            SummaryText(new Rect(rect.x + 6, rect.y + 4, rect.width - 8, 18), caption, 11, FormationPrint.Muted, alpha, 600);
            SummaryText(new Rect(rect.x + 6, rect.y + (compact ? 24 : 26), rect.width - 8, 34), value, compact ? 18 : 22, valueColor, alpha, 700);
        }

        void DrawMatchDamageRankingPanel(Rect rect, FormationMatchRecord record, float elapsed, float alpha,
            ref Vector2 scroll, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
            {
                DrawPrintAlphaPanel(rect, alpha);
                Fill(new Rect(rect.x + 1, rect.y + 10, 3, 22), SettlementFade(FormationPrint.Red, alpha));
            }

            float pad = compact ? 14f : 18f;
            SummaryText(new Rect(rect.x + pad, rect.y + 10, 220, 24), "最终关输出排行榜", compact ? 15 : 17,
                FormationPrint.Ink, alpha, 700);
            SummaryText(new Rect(rect.xMax - 190 - pad, rect.y + 10, 190, 24),
                $"总伤害 {FormatSummaryDamage(record.TotalFinalDamage)}", compact ? 13 : 14,
                FormationPrint.Red, alpha, 700, TextAnchor.MiddleRight);
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(rect.x + pad, rect.y + 40, rect.width - pad * 2f, 1), SettlementFade(FormationPrint.Rule, alpha));

            var rows = record.FinalDamageRanking ?? Array.Empty<FormationMatchDamageRecord>();
            if (rows.Length == 0)
            {
                SummaryText(new Rect(rect.x + pad, rect.y + 80, rect.width - pad * 2f, 40),
                    "暂无本关输出数据", 14, FormationPrint.Muted, alpha, 500, TextAnchor.MiddleCenter);
                return;
            }

            float topDamage = Mathf.Max(1f, rows[0].Damage);
            float totalDamage = Mathf.Max(1f, record.TotalFinalDamage > 0f ? record.TotalFinalDamage : rows.Sum(r => r.Damage));
            float barAnim = compact ? 1f : SettlementMotion(elapsed, .22f, .92f);

            // MVP #1 Hero Row
            float curY = rect.y + 48f;
            float mvpH = compact ? 76f : 86f;
            var mvpRect = new Rect(rect.x + pad, curY, rect.width - pad * 2f, mvpH);
            DrawDamageRankingRow(mvpRect, rows[0], 0, topDamage, totalDamage, barAnim, alpha, isMvp: true, compact);
            curY = mvpRect.yMax + 8f;

            // Remaining rows in scrollable well
            var listView = new Rect(rect.x + pad, curY, rect.width - pad * 2f, rect.yMax - curY - 12f);
            float rowH = compact ? 48f : 54f;
            float rowGap = 6f;
            int restCount = Math.Max(0, rows.Length - 1);
            float contentH = Math.Max(listView.height, restCount * (rowH + rowGap));
            bool needsScroll = contentH > listView.height + 1f;
            scroll = ApprovedUi.BeginDragScrollView(listView, scroll, new Rect(0, 0, listView.width - (needsScroll ? 16f : 0f), contentH));
            try
            {
                float rowW = listView.width - (needsScroll ? 18f : 0f);
                for (int i = 1; i < rows.Length; i++)
                {
                    var rowRect = new Rect(0, (i - 1) * (rowH + rowGap), rowW, rowH);
                    if (rowRect.yMax < scroll.y - 10f || rowRect.yMin > scroll.y + listView.height + 10f) continue;
                    DrawDamageRankingRow(rowRect, rows[i], i, topDamage, totalDamage, barAnim, alpha, isMvp: false, compact);
                }
            }
            finally
            {
                GUI.EndScrollView();
            }
        }

        static Sprite DamageRecordPortrait(FormationMatchDamageRecord row)
        {
            if (!IsCommanderRanking(row.CardId))
                return FormationUnitArt.For(row.ArtId)?.Portrait ?? FormationUnitArt.For(row.CardId)?.Portrait;
            // History may be viewed after switching to a different commander.
            var key = row.CardId.Substring(CommanderRankingPrefix.Length);
            var commander = FormationCommanderCatalog.All.FirstOrDefault(c => c.Key == key);
            return commander != null ? FormationCommanderArt.HudSprite(commander.Id) : null;
        }

        void DrawDamageRankingRow(Rect rect, FormationMatchDamageRecord row, int rank, float topDamage, float totalDamage,
            float barAnim, float alpha, bool isMvp, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
            {
                if (isMvp)
                {
                    Fill(rect, SettlementFade(new Color32(246, 234, 206, 255), alpha));
                    ApprovedUi.Border(rect, SettlementFade(FormationPrint.Red, alpha * .75f), 1.3f);
                    Fill(new Rect(rect.x + 1, rect.y + 4, 3, rect.height - 8), SettlementFade(FormationPrint.Red, alpha));
                }
                else
                {
                    Fill(rect, SettlementFade(PrintPaperCard, alpha));
                    ApprovedUi.Border(rect, SettlementFade(FormationPrint.Hairline, alpha));
                }
            }

            float pSize = isMvp ? (compact ? 54f : 62f) : (compact ? 36f : 40f);
            float pX = isMvp ? rect.x + 12f : rect.x + 34f;
            float pY = rect.center.y - pSize * .5f;

            if (!isMvp)
            {
                Color rankColor = rank == 1 ? FormationPrint.Blue :
                    rank == 2 ? PrintTeal : FormationPrint.Muted;
                SummaryText(new Rect(rect.x + 4, rect.y, 26, rect.height), (rank + 1).ToString(),
                    compact ? 14 : 15, rankColor, alpha, 700, TextAnchor.MiddleCenter);
            }

            var portraitRect = new Rect(pX, pY, pSize, pSize);
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(portraitRect,
                    FormationHudChrome.BenchOccupiedBackdrop(row.Cost, Mathf.RoundToInt(pSize), Mathf.RoundToInt(pSize)),
                    new Color(1f, 1f, 1f, alpha));
                var sprite = DamageRecordPortrait(row);
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                ApprovedShopPresentation.DrawTestPortrait(new Rect(portraitRect.x + 2, portraitRect.y + 2, pSize - 4, pSize - 4), sprite);
                GUI.color = prev;
                ApprovedUi.Border(portraitRect, SettlementFade(isMvp ? FormationPrint.Red : FormationPrint.Rule, alpha),
                    isMvp ? 1.5f : 1f);
                if (isMvp)
                {
                    var mvpTag = new Rect(portraitRect.x - 1, portraitRect.y - 1, 34, 15);
                    Fill(mvpTag, SettlementFade(FormationPrint.Red, alpha));
                    SummaryText(mvpTag, "MVP", 10, FormationPrint.PanelPaper, alpha, 700, TextAnchor.MiddleCenter);
                }
            }

            float infoX = portraitRect.xMax + 10f;
            float infoW = rect.xMax - infoX - 12f;
            string stars = !row.Shared && row.Star > 0 ? " " + new string('★', Mathf.Clamp(row.Star, 1, 4)) : "";
            SummaryText(new Rect(infoX, rect.y + (isMvp ? 8 : 5), infoW - 108f, 22), row.Name + stars,
                isMvp ? (compact ? 15 : 16) : (compact ? 13 : 14),
                isMvp ? FormationPrint.Red : FormationPrint.Ink, alpha, 700);

            float share = Mathf.Clamp01(row.Damage / totalDamage);
            float shownDmg = row.Damage * barAnim;
            SummaryText(new Rect(rect.xMax - 126f, rect.y + (isMvp ? 6 : 4), 114f, 24),
                FormatSummaryDamage(shownDmg), isMvp ? (compact ? 18 : 21) : (compact ? 14 : 15),
                isMvp ? FormationPrint.Red : FormationPrint.Ink, alpha, 700, TextAnchor.MiddleRight);

            float barY = isMvp ? rect.y + (compact ? 42 : 46) : rect.y + (compact ? 30 : 33);
            float barH = isMvp ? 10f : 7f;
            float barW = infoW - 52f;
            if (Event.current.type == EventType.Repaint)
            {
                var track = new Rect(infoX, barY, barW, barH);
                Fill(track, SettlementFade(PrintTrackBg, alpha));
                float ratio = Mathf.Clamp01(row.Damage / topDamage) * barAnim;
                if (ratio > .005f)
                    FormationHudChrome.DrawTinted(new Rect(track.x, track.y, Mathf.Max(4f, track.width * ratio), track.height),
                        RunSummaryDamageBarTexture(rank), new Color(1f, 1f, 1f, alpha));
            }
            SummaryText(new Rect(infoX + barW + 4f, barY - 5f, 48f, barH + 10f), $"{share:P0}",
                isMvp ? 12 : 11, isMvp ? FormationPrint.Red : FormationPrint.Blue,
                alpha, 700, TextAnchor.MiddleRight);

            if (isMvp)
            {
                SummaryText(new Rect(infoX, rect.yMax - 22, infoW, 18),
                    $"终局最高输出 · 团队占比 {share:P1}", 11, FormationPrint.Muted, alpha, 500);
            }
        }

        void DrawMatchLineupPanel(Rect rect, FormationMatchRecord record, float alpha, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
            {
                DrawPrintAlphaPanel(rect, alpha);
                Fill(new Rect(rect.x + 1, rect.y + 10, 3, 20), SettlementFade(FormationPrint.Blue, alpha));
            }

            var lineup = record.Lineup ?? Array.Empty<FormationMatchUnitRecord>();
            int totalEquip = lineup.Sum(u => u?.EquipmentKeys?.Length ?? 0);
            float pad = compact ? 12f : 16f;
            SummaryText(new Rect(rect.x + pad, rect.y + 8, 220, 24), "本局阵容与配装", compact ? 15 : 17,
                FormationPrint.Ink, alpha, 700);
            SummaryText(new Rect(rect.xMax - 220 - pad, rect.y + 8, 220, 24),
                $"上阵 {lineup.Length} 人  ·  装备 {totalEquip} 件", 12, FormationPrint.Muted, alpha, 600, TextAnchor.MiddleRight);
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(rect.x + pad, rect.y + 36, rect.width - pad * 2f, 1), SettlementFade(FormationPrint.Rule, alpha));

            if (lineup.Length == 0)
            {
                SummaryText(new Rect(rect.x + pad, rect.y + 90, rect.width - pad * 2f, 40),
                    "未记录上阵阵容", 14, FormationPrint.Muted, alpha, 500, TextAnchor.MiddleCenter);
                return;
            }

            const int cols = 5;
            float gapX = compact ? 6f : 9f;
            float gapY = 8f;
            float cardW = (rect.width - pad * 2f - gapX * (cols - 1)) / cols;
            float cardH = (rect.height - 46f - gapY - 10f) * .5f;
            float startX = rect.x + pad;
            float startY = rect.y + 44f;

            int shown = Math.Min(10, lineup.Length);
            for (int i = 0; i < shown; i++)
            {
                var unit = lineup[i];
                int col = i % cols;
                int rowIdx = i / cols;
                var card = new Rect(startX + col * (cardW + gapX), startY + rowIdx * (cardH + gapY), cardW, cardH);
                DrawMatchLineupUnitCard(card, unit, alpha, compact);
            }
        }

        void DrawMatchLineupUnitCard(Rect rect, FormationMatchUnitRecord unit, float alpha, bool compact)
        {
            if (unit == null) return;
            float equipRowH = compact ? 22f : 24f;
            var portraitBox = new Rect(rect.x, rect.y, rect.width, rect.height - equipRowH - 3f);

            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(portraitBox,
                    FormationHudChrome.BenchOccupiedBackdrop(unit.Cost, Mathf.RoundToInt(portraitBox.width), Mathf.RoundToInt(portraitBox.height)),
                    new Color(1f, 1f, 1f, alpha));
                var sprite = FormationUnitArt.For(unit.ArtId)?.Portrait ?? FormationUnitArt.For(unit.CardId)?.Portrait;
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                ApprovedShopPresentation.DrawTestPortrait(new Rect(portraitBox.x + 2, portraitBox.y + 2,
                    portraitBox.width - 4, portraitBox.height - 4), sprite);
                GUI.color = prev;

                var nameBand = new Rect(portraitBox.x + 1, portraitBox.yMax - 20, portraitBox.width - 2, 19);
                Fill(nameBand, SettlementFade(new Color(.14f, .13f, .11f, .86f), alpha));
                ApprovedUi.Border(portraitBox, SettlementFade(FormationHudChrome.FeeColor(unit.Cost), alpha * .95f), 1.4f);
            }

            string stars = new string('★', Mathf.Clamp(unit.Star, 1, 4));
            SummaryText(new Rect(portraitBox.x + 3, portraitBox.y + 2, portraitBox.width - 6, 15), stars,
                compact ? 10 : 11, FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.UpperRight);

            int nameSize = unit.Name != null && unit.Name.Length >= 5 ? 10 : (compact ? 10 : 11);
            SummaryText(new Rect(portraitBox.x + 3, portraitBox.yMax - 20, portraitBox.width - 6, 19), unit.Name,
                nameSize, FormationPrint.PanelPaper, alpha, 650, TextAnchor.MiddleCenter);

            float slotSize = equipRowH;
            float slotGap = 3f;
            float totalSlotsW = slotSize * 3f + slotGap * 2f;
            float slotStartX = rect.center.x - totalSlotsW * .5f;
            float slotY = portraitBox.yMax + 3f;
            var keys = unit.EquipmentKeys ?? Array.Empty<string>();
            for (int e = 0; e < 3; e++)
            {
                var slot = new Rect(slotStartX + e * (slotSize + slotGap), slotY, slotSize, slotSize);
                bool hasItem = e < keys.Length && !string.IsNullOrEmpty(keys[e]);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(slot, SettlementFade(hasItem ? PrintPaperWarm : PrintPaperCard, alpha));
                    ApprovedUi.Border(slot, SettlementFade(hasItem ? FormationPrint.Rule : FormationPrint.Hairline, alpha));
                    if (hasItem)
                    {
                        var icon = SupplyItemArt(keys[e]);
                        if (icon != null)
                        {
                            var prev = GUI.color;
                            GUI.color = new Color(1f, 1f, 1f, alpha);
                            GUI.DrawTexture(new Rect(slot.x + 1, slot.y + 1, slot.width - 2, slot.height - 2), icon, ScaleMode.ScaleToFit, true);
                            GUI.color = prev;
                        }
                    }
                }
            }
        }

        void DrawMatchSynergyPanel(Rect rect, FormationMatchRecord record, float alpha, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
            {
                DrawPrintAlphaPanel(rect, alpha);
                Fill(new Rect(rect.x + 1, rect.y + 10, 3, 18), SettlementFade(PrintGoldInk, alpha));
            }

            float pad = compact ? 12f : 16f;
            var traits = record.Traits ?? Array.Empty<FormationMatchTraitRecord>();
            SummaryText(new Rect(rect.x + pad, rect.y + 7, 160, 22), "激活羁绊", compact ? 14 : 15,
                FormationPrint.Ink, alpha, 700);
            SummaryText(new Rect(rect.xMax - 180 - pad, rect.y + 7, 180, 22),
                traits.Length > 0 ? $"已激活 {traits.Length} 条羁绊" : "无激活羁绊", 11,
                FormationPrint.Muted, alpha, 500, TextAnchor.MiddleRight);

            if (traits.Length == 0)
            {
                SummaryText(new Rect(rect.x + pad, rect.y + 42, rect.width - pad * 2f, 36),
                    "本局未激活羁绊档位", 13, FormationPrint.Muted, alpha, 500, TextAnchor.MiddleCenter);
                return;
            }

            int maxShown = compact ? 6 : 8;
            int shown = Math.Min(maxShown, traits.Length);
            float cellW = (rect.width - pad * 2f) / Math.Max(shown, compact ? 5 : 7);
            float badgeSize = compact ? 38f : 42f;
            for (int i = 0; i < shown; i++)
            {
                var t = traits[i];
                float cx = rect.x + pad + i * cellW + cellW * .5f;
                var badgeRect = new Rect(cx - badgeSize * .5f, rect.y + 33f, badgeSize, badgeSize);
                if (Event.current.type == EventType.Repaint)
                {
                    var prev = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, alpha);
                    SynergyBadgePresentation.DrawBadge(badgeRect, t.Name, (SynergyVisualGrade)Mathf.Clamp(t.Grade, 0, 4),
                        t.Count, ApprovedUi.Font(null));
                    GUI.color = prev;
                }
                SummaryText(new Rect(cx - cellW * .5f, badgeRect.yMax + 2f, cellW, 18f),
                    $"{t.Name} {t.ActiveLevel}", compact ? 10 : 11, FormationPrint.Ink, alpha, 650, TextAnchor.MiddleCenter);
            }
        }

        void DrawMatchBuildPanel(Rect rect, FormationMatchRecord record, float alpha, bool compact)
        {
            float gap = 10f;
            float leftW = (rect.width - gap) * .52f;
            var left = new Rect(rect.x, rect.y, leftW, rect.height);
            var right = new Rect(left.xMax + gap, rect.y, rect.width - leftW - gap, rect.height);

            if (Event.current.type == EventType.Repaint)
            {
                DrawPrintAlphaPanel(left, alpha, warm: true, borderColor: FormationPrint.Hairline);
                DrawPrintAlphaPanel(right, alpha, warm: true, borderColor: FormationPrint.Hairline);
            }

            // Left: Preplan & Augments
            SummaryText(new Rect(left.x + 12, left.y + 8, left.width - 24, 20),
                $"战略预案 · {record.PreplanName}", 13, FormationPrint.Red, alpha, 700);
            string augText = record.AugmentNames is { Length: > 0 }
                ? "战略战备：" + string.Join("、", record.AugmentNames)
                : "战略战备：无";
            SummaryText(new Rect(left.x + 12, left.y + 32, left.width - 24, left.height - 40),
                augText, compact ? 11 : 12, FormationPrint.Ink, alpha, 400, TextAnchor.UpperLeft, wrap: true);

            // Right: Difficulty Tags & Run Metadata
            SummaryText(new Rect(right.x + 12, right.y + 8, right.width - 24, 20),
                "环境标签与战绩摘要", 13, FormationPrint.Blue, alpha, 700);
            string tagLine = record.DifficultyTags is { Length: > 0 }
                ? "负面标签：" + string.Join("、", record.DifficultyTags)
                : "负面标签：无";
            string metaLine = $"节点 {record.FinalNodeId} · 希望 {record.Hope} · 连胜 {record.WinStreak}";
            SummaryText(new Rect(right.x + 12, right.y + 32, right.width - 24, right.height - 58),
                tagLine, compact ? 11 : 12,
                record.DifficultyTags is { Length: > 0 } ? FormationPrint.Red : FormationPrint.Muted,
                alpha, 500, TextAnchor.UpperLeft, wrap: true);
            SummaryText(new Rect(right.x + 12, right.yMax - 24, right.width - 24, 18),
                metaLine, 11, FormationPrint.Muted, alpha, 500);
        }

        // ------------------------------------------------------------------
        // Out-of-Run Match History Browser (Title Page -> "对局记录")
        // ------------------------------------------------------------------
        void DrawFormationMatchHistory()
        {
            FormationPrint.Page();

            var all = MatchHistoryArchive.Records;
            var filtered = all.Where(r => matchHistoryFilterIndex switch
            {
                1 => r.Won,
                2 => !r.Won,
                _ => true
            }).ToArray();

            if (FormationPrint.Action(new Rect(40, 9, 105, 36), "‹ 返回标题", 14, FormationPrint.Blue))
            {
                CloseFormationMatchHistory();
                return;
            }

            // Filter tabs in top-right (matching FormationStartConsole & PvP Lobby print tabs)
            for (int f = 0; f < MatchHistoryFilterLabels.Length; f++)
            {
                var tabRect = new Rect(952 + f * 96, 9, 86, 36);
                bool active = matchHistoryFilterIndex == f;
                if (FormationPrint.Action(tabRect, MatchHistoryFilterLabels[f], 15,
                    active ? FormationPrint.Red : FormationPrint.Blue, align: TextAnchor.MiddleCenter) && !active)
                {
                    matchHistoryFilterIndex = f;
                    matchHistoryListScroll = Vector2.zero;
                    matchHistoryDamageScroll = Vector2.zero;
                }
                if (active && Event.current.type == EventType.Repaint)
                    DrawDecisionLine(new Vector2(tabRect.x + 10, tabRect.yMax - 3), new Vector2(tabRect.xMax - 10, tabRect.yMax - 4), FormationPrint.Red, 2f);
            }

            FormationPrint.Text(new Rect(40, 44, 220, 48), "对局记录", 38, FormationPrint.Ink, true);
            int total = MatchHistoryArchive.Count;
            int wins = MatchHistoryArchive.VictoryCount;
            string stats = total > 0
                ? $"共 {total} 局  ·  通关 {wins} 局  ·  胜率 {(float)wins / total:P0}"
                : "尚无历史正式挑战记录";
            FormationPrint.Text(new Rect(236, 56, 460, 30), stats, 14, FormationPrint.Muted);
            FormationPrint.RuleLine(40, 96, 1200, 1.5f);

            if (filtered.Length == 0)
            {
                var emptyBox = new Rect(300, 210, 680, 280);
                FormationPrint.Panel(emptyBox);
                FormationPrint.Text(new Rect(emptyBox.x + 30, emptyBox.y + 52, emptyBox.width - 60, 42),
                    total == 0 ? "暂无对局记录" : "当前筛选下暂无对局记录", 28, FormationPrint.Ink, true, TextAnchor.MiddleCenter);
                FormationPrint.Text(new Rect(emptyBox.x + 44, emptyBox.y + 112, emptyBox.width - 88, 56),
                    "完成任意一局正式挑战后，系统将自动归档本局阵容、配装、激活羁绊与最终关输出排行榜。",
                    14, FormationPrint.Muted, false, TextAnchor.MiddleCenter, wrap: true);
                if (FormationPrint.Action(new Rect(emptyBox.center.x - 110, emptyBox.yMax - 74, 220, 42),
                    "前往开始挑战  ›", active: true, accent: true, accentColor: FormationPrint.Red))
                    formationStartPage = FormationStartPage.Difficulty;
                return;
            }

            var selected = filtered.FirstOrDefault(r => r.Id == matchHistorySelectedId) ?? filtered[0];
            matchHistorySelectedId = selected.Id;

            // Left Master Run List
            var listPanel = new Rect(40, 108, 308, 590);
            FormationPrint.Panel(listPanel);

            var listView = new Rect(listPanel.x + 10, listPanel.y + 10, listPanel.width - 20, listPanel.height - 20);
            const float itemH = 98f;
            const float itemGap = 8f;
            float listContentH = Math.Max(listView.height, filtered.Length * (itemH + itemGap));
            bool listScrolls = listContentH > listView.height + 1f;
            matchHistoryListScroll = ApprovedUi.BeginDragScrollView(listView, matchHistoryListScroll,
                new Rect(0, 0, listView.width - (listScrolls ? 16f : 0f), listContentH));
            try
            {
                float cardW = listView.width - (listScrolls ? 18f : 0f);
                for (int i = 0; i < filtered.Length; i++)
                {
                    var rec = filtered[i];
                    var rowRect = new Rect(0, i * (itemH + itemGap), cardW, itemH);
                    if (rowRect.yMax < matchHistoryListScroll.y - 10f || rowRect.yMin > matchHistoryListScroll.y + listView.height + 10f)
                        continue;
                    if (DrawMatchHistoryListItem(rowRect, rec, rec.Id == selected.Id))
                    {
                        matchHistorySelectedId = rec.Id;
                        matchHistoryDamageScroll = Vector2.zero;
                        selected = rec;
                    }
                }
            }
            finally
            {
                GUI.EndScrollView();
            }

            // Right Full Match Detail Report
            var detailHeader = new Rect(362, 108, 878, 94);
            DrawMatchReportHeader(detailHeader, selected, 2f, 1f, compact: true);

            var detailDmg = new Rect(362, 212, 370, 486);
            DrawMatchDamageRankingPanel(detailDmg, selected, 2f, 1f, ref matchHistoryDamageScroll, compact: true);

            var detailLineup = new Rect(744, 212, 496, 244);
            DrawMatchLineupPanel(detailLineup, selected, 1f, compact: true);

            var detailSynergy = new Rect(744, 466, 496, 104);
            DrawMatchSynergyPanel(detailSynergy, selected, 1f, compact: true);

            var detailBuild = new Rect(744, 580, 496, 118);
            DrawMatchBuildPanel(detailBuild, selected, 1f, compact: true);
        }

        bool DrawMatchHistoryListItem(Rect rect, FormationMatchRecord rec, bool selected)
        {
            TrackFormationUiHover("hist-row:" + rec.Id, rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Color bg = selected ? PrintPaperSelected
                    : hover ? PrintPaperHover
                    : PrintPaperCard;
                Fill(rect, bg);
                ApprovedUi.Border(rect, selected ? FormationPrint.Red : FormationPrint.Hairline,
                    selected ? 1.5f : 1f);
                Fill(new Rect(rect.x + 1, rect.y + 4, 3, rect.height - 8),
                    rec.Won ? FormationPrint.Red : FormationPrint.Blue);
            }

            // Top row: Result tag + Difficulty + Date
            string badgeText = rec.Won ? $"通关 {rec.Grade}" : $"止步 {rec.FinalNodeId}";
            var badgeRect = new Rect(rect.x + 10, rect.y + 8, 68, 20);
            if (Event.current.type == EventType.Repaint)
                Fill(badgeRect, rec.Won ? FormationPrint.Red : FormationPrint.Blue);
            SummaryText(badgeRect, badgeText, 11, FormationPrint.PanelPaper, 1f, 700, TextAnchor.MiddleCenter);

            SummaryText(new Rect(badgeRect.xMax + 8, rect.y + 8, 62, 20), $"难度 {rec.Difficulty:00}", 11,
                FormationPrint.Ink, 1f, 700);
            string shortTime = rec.FinishedAt.Length >= 16 ? rec.FinishedAt.Substring(5) : rec.FinishedAt;
            SummaryText(new Rect(rect.xMax - 118, rect.y + 8, 110, 20), shortTime, 10,
                FormationPrint.Muted, 1f, 500, TextAnchor.MiddleRight);

            // Middle row: Mini lineup portraits (up to 7)
            var lineup = rec.Lineup ?? Array.Empty<FormationMatchUnitRecord>();
            int portraitCount = Math.Min(7, lineup.Length);
            float pSize = 32f;
            float pGap = 4f;
            for (int i = 0; i < portraitCount; i++)
            {
                var u = lineup[i];
                var pRect = new Rect(rect.x + 10 + i * (pSize + pGap), rect.y + 34, pSize, pSize);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(pRect, FormationHudChrome.BenchOccupiedBackdrop(u.Cost, 32, 32), Color.white);
                    var sprite = FormationUnitArt.For(u.ArtId)?.Portrait ?? FormationUnitArt.For(u.CardId)?.Portrait;
                    ApprovedShopPresentation.DrawTestPortrait(new Rect(pRect.x + 1, pRect.y + 1, pSize - 2, pSize - 2), sprite);
                    ApprovedUi.Border(pRect, FormationHudChrome.FeeColor(u.Cost), 1f);
                }
            }

            // Bottom row: Top traits + total damage
            string topTraits = rec.Traits is { Length: > 0 }
                ? string.Join(" · ", rec.Traits.Take(2).Select(t => $"{t.ActiveLevel}{t.Name}"))
                : rec.FinalBoardName;
            SummaryText(new Rect(rect.x + 10, rect.yMax - 24, 150, 18), topTraits, 11, FormationPrint.Blue, 1f, 600);
            SummaryText(new Rect(rect.xMax - 118, rect.yMax - 24, 110, 18),
                $"总伤 {FormatSummaryDamage(rec.TotalFinalDamage)}", 11, FormationPrint.Red, 1f, 650, TextAnchor.MiddleRight);

            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (clicked) PlayFormationUiSound(FormationUiSound.Click);
            return clicked;
        }
    }
}
