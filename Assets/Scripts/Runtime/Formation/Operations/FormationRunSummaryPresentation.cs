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
        static readonly Dictionary<(int, Color32, int, TextAnchor, bool), GUIStyle> RunSummaryStyles = new();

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
                    var catalogDef = FormationUnitCatalog.Find(row.CardId);
                    damageRecords.Add(new FormationMatchDamageRecord
                    {
                        CardId = row.CardId,
                        ArtId = unit?.ArtId ?? catalogDef?.ArtId ?? (row.Shared ? "B13" : row.CardId),
                        Name = row.Name,
                        Cost = Shop?.Definition(row.CardId)?.Cost ?? 1,
                        Star = unit?.Star ?? 1,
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

        static GUIStyle RunSummaryStyle(int size, Color color, int weight = 400,
            TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var key = (size, (Color32)color, weight, align, wrap);
            if (!RunSummaryStyles.TryGetValue(key, out var style))
            {
                style = ApprovedUi.Text(null, size, align, color, weight);
                style.wordWrap = wrap;
                style.clipping = TextClipping.Clip;
                RunSummaryStyles[key] = style;
            }
            return style;
        }

        static void SummaryText(Rect rect, string text, int size, Color color, float alpha = 1f,
            int weight = 400, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text) || alpha <= .001f) return;
            if (size >= 22 && !wrap)
            {
                var prev = GUI.color;
                GUI.color = new Color(prev.r, prev.g, prev.b, prev.a * alpha);
                FormationPrint.Text(rect, text, size, color, weight >= 600, align);
                GUI.color = prev;
                return;
            }
            GUI.Label(rect, text, RunSummaryStyle(size, new Color(color.r, color.g, color.b, color.a * alpha), weight, align, wrap));
        }

        static string FormatSummaryDamage(float damage)
        {
            if (damage >= 1000000f) return FormattableString.Invariant($"{damage / 10000f:0.0}万");
            if (damage >= 100000f) return FormattableString.Invariant($"{damage / 10000f:0.00}万");
            return FormattableString.Invariant($"{damage:N0}");
        }

        static Texture2D RunSummaryBackdropTexture(bool won) =>
            FormationHudChrome.BuildTexture(won ? "run-summary-bg-win-v1" : "run-summary-bg-loss-v1", 256, 144, (x, y) =>
            {
                float u = (x + .5f) / 256f;
                float v = (y + .5f) / 144f;
                Color deep = new Color(.032f, .045f, .082f, .96f);
                Color mid = won ? new Color(.065f, .085f, .145f, .96f) : new Color(.078f, .052f, .088f, .96f);
                Color c = Color.Lerp(mid, deep, Mathf.Clamp01(v * .75f + Mathf.Abs(u - .5f) * .45f));
                float dx = (u - .50f) * 1.4f;
                float dy = (v - .12f) * 2.2f;
                float bloom = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 2.2f);
                Color accent = won ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonAccent;
                c = Color.Lerp(c, accent, bloom * (won ? .22f : .14f));
                if ((x + y) % 20 == 0) c = Color.Lerp(c, new Color(.45f, .62f, .86f), .032f);
                c.a = .96f;
                return c;
            });

        static Texture2D RunSummaryDamageBarTexture(int rank) =>
            FormationHudChrome.BuildTexture("run-summary-dmg-bar-" + Math.Min(rank, 3), 128, 12, (x, y) =>
            {
                float u = (x + .5f) / 128f;
                float v = (y + .5f) / 12f;
                Color left, right;
                if (rank == 0) { left = new Color32(214, 152, 48, 255); right = FormationHudChrome.WarmGoldLight; }
                else if (rank == 1) { left = new Color32(46, 138, 214, 255); right = FormationHudChrome.TechCyan; }
                else if (rank == 2) { left = new Color32(62, 166, 154, 255); right = SettlementEmerald; }
                else { left = new Color32(68, 92, 126, 255); right = new Color32(118, 148, 192, 255); }
                Color c = Color.Lerp(left, right, u);
                float gloss = Mathf.Clamp01(1f - Mathf.Abs(v - .28f) * 2.8f) * .22f;
                c = Color.Lerp(c, Color.white, gloss);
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
            float appear = SettlementMotion(elapsed, 0f, .32f);
            bool won = record.Won;

            // 1. Full-screen Currency-Wars Grand Finale backdrop
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(BattleRect, RunSummaryBackdropTexture(won), new Color(1f, 1f, 1f, appear));
                if (won)
                {
                    float pulse = .86f + .14f * Mathf.Sin(elapsed * 2.1f);
                    FormationHudChrome.DrawTinted(new Rect(140, -68, 1000, 320), SettlementVictoryAura(),
                        new Color(1f, 1f, 1f, appear * pulse * .95f));
                    DrawRunSummaryCelebrationMotes(elapsed, appear);
                }
                // Crisp outer cinema gold trim
                Fill(new Rect(0, 0, 1280, 3), SettlementFade(won ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonAccent, appear * .90f));
                Fill(new Rect(0, 717, 1280, 3), SettlementFade(won ? (Color)FormationHudChrome.MutedGold : FormationHudChrome.CrimsonLip, appear * .75f));
            }

            // 2. Hero Victory/Defeat Header Banner
            var headerRect = new Rect(36, 22, 1208, 110);
            DrawMatchReportHeader(headerRect, record, elapsed, appear, compact: false);

            if (AwaitingOptionalRewards && Button(new Rect(headerRect.xMax - 46, headerRect.y + 10, 34, 28), "×"))
            {
                CloseCampaignPanels();
                return;
            }

            // 3. Left Column: Final Stage Output Ranking (最终关输出排行榜)
            float contentReveal = SettlementMotion(elapsed, .14f, .48f);
            float contentRise = 10f * (1f - contentReveal);
            var dmgRect = new Rect(36, 146 + contentRise, 486, 486);
            DrawMatchDamageRankingPanel(dmgRect, record, elapsed, contentReveal, ref runSummaryDamageScroll, compact: false);

            // 4. Right Column: Lineup + Equipment + Active Synergies + Strategic Build
            var lineupRect = new Rect(538, 146 + contentRise, 706, 250);
            DrawMatchLineupPanel(lineupRect, record, contentReveal, compact: false);

            var synergyRect = new Rect(538, 406 + contentRise, 706, 104);
            DrawMatchSynergyPanel(synergyRect, record, contentReveal, compact: false);

            var buildRect = new Rect(538, 520 + contentRise, 706, 112);
            DrawMatchBuildPanel(buildRect, record, contentReveal, compact: false);

            // 5. Bottom Action Bar
            float actionAlpha = SettlementMotion(elapsed, .32f, .62f);
            DrawRunSummaryBottomBar(record, actionAlpha);
        }

        void DrawRunSummaryCelebrationMotes(float elapsed, float alpha)
        {
            for (int i = 0; i < 20; i++)
            {
                float u = (i * 0.6180339f) % 1f;
                float speed = 22f + (i % 5) * 9f;
                float cycle = Mathf.Repeat(elapsed * (speed / 720f) + (i * .13f), 1f);
                float px = 40f + u * 1200f + Mathf.Sin(elapsed * 1.1f + i * 2.1f) * 18f;
                float py = Mathf.Lerp(700f, 30f, cycle);
                float mAlpha = Mathf.Sin(cycle * Mathf.PI) * (.22f + .20f * Mathf.Sin(elapsed * 2.8f + i)) * alpha;
                if (mAlpha <= .02f) continue;
                float size = (i % 3 == 0) ? 4.2f : 2.8f;
                Color col = (i % 4 == 0) ? (Color)FormationHudChrome.TechCyan : FormationHudChrome.WarmGoldLight;
                FormationHudChrome.DrawDiamond(new Vector2(px, py), size, SettlementFade(col, mAlpha));
            }
        }

        void DrawRunSummaryBottomBar(FormationMatchRecord record, float alpha)
        {
            if (alpha <= .001f) return;
            var bar = new Rect(36, 646, 1208, 52);
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(bar.x, bar.y, bar.width, 1), SettlementFade(SettlementRule, alpha));

            if (!Campaign.IsPractice)
            {
                if (Event.current.type == EventType.Repaint)
                    FormationHudChrome.DrawDiamond(new Vector2(bar.x + 8, bar.y + 28), 4f, SettlementFade(FormationHudChrome.WarmGold, alpha));
                SummaryText(new Rect(bar.x + 20, bar.y + 12, 460, 32),
                    "本局阵容、配装与最终关输出排行榜已自动收录至局外「对局记录」", 13, FormationHudChrome.MutedText, alpha, 500);
            }

            if (Campaign.DifficultyResult is { } result)
            {
                int next = result.Difficulty + 1;
                bool canAdvance = result.Won && FormationProgress.CanPlay(next);
                var homeRect = new Rect(bar.xMax - 446, bar.y + 8, 194, 42);
                var nextRect = new Rect(bar.xMax - 236, bar.y + 8, 236, 42);
                if (Button(homeRect, "返回主页"))
                {
                    campaignRunSummaryWasOpen = false;
                    OpenFormationStart(canAdvance ? next : result.Difficulty);
                    return;
                }
                if (DrawSummaryPrimaryCta(nextRect, canAdvance ? $"挑战难度 {next:00}" : "再来一局", record.Won, alpha))
                {
                    campaignRunSummaryWasOpen = false;
                    LaunchFormationDifficulty(canAdvance ? next : result.Difficulty);
                }
                return;
            }

            var restartRect = new Rect(bar.xMax - 240, bar.y + 8, 240, 42);
            if (DrawSummaryPrimaryCta(restartRect, "重新开始", record.Won, alpha))
            {
                campaignRunSummaryWasOpen = false;
                ResetDemo();
            }
        }

        bool DrawSummaryPrimaryCta(Rect rect, string label, bool golden, float alpha)
        {
            TrackFormationUiHover("summary-cta:" + label, rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                var face = FormationHudChrome.CtaFace("summary-cta-face", 472, 84, 6f, 12f, 6f, 12f);
                Color bg = golden
                    ? (hover ? new Color32(238, 190, 90, 255) : new Color32(206, 154, 60, 255))
                    : (hover ? (Color)FormationHudChrome.CrimsonHoverTop : FormationHudChrome.CrimsonTop);
                var drawRect = hover ? new Rect(rect.x, rect.y - 1f, rect.width, rect.height) : rect;
                FormationHudChrome.DrawTinted(drawRect, face, SettlementFade(bg, alpha));
                ApprovedUi.Border(drawRect, SettlementFade(FormationHudChrome.WarmGoldLight, alpha), hover ? 1.8f : 1.2f);
            }
            Color ink = golden ? new Color32(20, 24, 34, 255) : (Color)FormationHudChrome.IvoryText;
            SummaryText(new Rect(rect.x + 14, rect.y - (hover ? 1f : 0f), rect.width - 34, rect.height), label, 16, ink, alpha, 700, TextAnchor.MiddleCenter);
            SummaryText(new Rect(rect.xMax - 26, rect.y - (hover ? 1f : 0f), 18, rect.height), "›", 22,
                golden ? new Color32(42, 32, 12, 255) : (Color)FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.MiddleCenter);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (pressed) PlayFormationUiSound(FormationUiSound.Click);
            return pressed;
        }

        void DrawMatchReportHeader(Rect rect, FormationMatchRecord record, float elapsed, float alpha, bool compact)
        {
            bool won = record.Won;
            if (Event.current.type == EventType.Repaint)
            {
                Fill(new Rect(rect.x + 3, rect.y + 6, rect.width, rect.height), SettlementFade(new Color(.01f, .02f, .05f, .58f), alpha));
                FormationHudChrome.DrawTinted(rect,
                    FormationHudChrome.NavyConsoleBezel(compact ? "history-hdr-bezel" : "finale-hdr-bezel",
                        Mathf.RoundToInt(rect.width * .5f), Mathf.RoundToInt(rect.height), 6f, 16f, 6f, 16f),
                    new Color(1f, 1f, 1f, alpha));
                FormationHudChrome.DrawTinted(new Rect(rect.x + 2, rect.y + 2, rect.width - 4, rect.height - 4),
                    SettlementHeaderBanner(won), new Color(1f, 1f, 1f, alpha * .92f));

                if (won && !compact)
                {
                    float sheenT = Mathf.InverseLerp(.24f, 1.15f, elapsed);
                    if (sheenT > 0f && sheenT < 1f)
                    {
                        float sx = Mathf.Lerp(rect.x - 160f, rect.xMax + 40f, sheenT);
                        float x0 = Mathf.Max(rect.x, sx);
                        float x1 = Mathf.Min(rect.xMax, sx + 220f);
                        if (x1 > x0 + 2f)
                            FormationHudChrome.DrawTinted(new Rect(x0, rect.y, x1 - x0, rect.height),
                                SettlementSheenTexture(), new Color(1f, 1f, 1f, alpha * Mathf.Sin(sheenT * Mathf.PI)));
                    }
                }
            }

            // Grade emblem on left
            float embSize = compact ? 72f : 84f;
            var emblem = new Rect(rect.x + 16f, rect.center.y - embSize * .5f, embSize, embSize);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(emblem, SettlementFade(won ? new Color(.24f, .18f, .06f, .94f) : new Color(.22f, .07f, .09f, .92f), alpha));
                ApprovedUi.Border(emblem, SettlementFade(won ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.CrimsonAccent, alpha), 2f);
                ApprovedUi.Border(new Rect(emblem.x + 4, emblem.y + 4, emblem.width - 8, emblem.height - 8),
                    SettlementFade(won ? (Color)FormationHudChrome.MutedGold : FormationHudChrome.CrimsonLip, alpha * .85f), 1f);
            }
            SummaryText(new Rect(emblem.x, emblem.y + 6, emblem.width, 16), won ? "综合评级" : "终局",
                10, FormationHudChrome.MutedText, alpha, 700, TextAnchor.MiddleCenter);
            string gradeLabel = won ? (string.IsNullOrEmpty(record.Grade) ? "胜" : record.Grade) : "败";
            SummaryText(new Rect(emblem.x, emblem.y + (compact ? 18 : 20), emblem.width, embSize - 24),
                gradeLabel, compact ? 36 : 44, won ? FormationHudChrome.WarmGoldLight : FormationHudChrome.CrimsonAccent,
                alpha, 700, TextAnchor.MiddleCenter);

            // Title & operational pills
            float tx = emblem.xMax + 18f;
            var diffPill = new Rect(tx, rect.y + (compact ? 12 : 16), 74, 22);
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(diffPill, FormationHudChrome.Pill("sum-diff-pill", 148, 44, 5f),
                    SettlementFade(won ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonTop, alpha));
            }
            SummaryText(diffPill, $"难度 {record.Difficulty:00}", 12,
                won ? new Color32(18, 22, 34, 255) : Color.white, alpha, 700, TextAnchor.MiddleCenter);

            string stageInfo = $"{record.FinalNodeId} {record.FinalNodeKind} · {record.FinalBoardName}";
            if (!string.IsNullOrEmpty(record.FinalBossName)) stageInfo += $" · 首领 {record.FinalBossName}";
            if (record.FinalBattleSeconds > .05f) stageInfo += $" · 终战 {record.FinalBattleSeconds:0.0}秒";
            SummaryText(new Rect(diffPill.xMax + 10, diffPill.y, rect.xMax - diffPill.xMax - (compact ? 250 : 380), 22),
                stageInfo, 12, FormationHudChrome.TechCyan, alpha * .95f, 600);

            string mainTitle = won ? "全线突破 · 挑战通关" : "征程止步 · 挑战结束";
            SummaryText(new Rect(tx + 2, rect.y + (compact ? 37 : 43), 460, 42), mainTitle, compact ? 26 : 34,
                new Color(.02f, .03f, .07f, .72f), alpha, 700);
            SummaryText(new Rect(tx, rect.y + (compact ? 35 : 41), 460, 42), mainTitle, compact ? 26 : 34,
                won ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText, alpha, 700);

            if (!compact)
                SummaryText(new Rect(tx, rect.yMax - 24, 480, 16),
                    won ? "OPERATION COMPLETE  ·  THREE-PLANE CAMPAIGN VICTORY" : "CAMPAIGN CONCLUDED  ·  ARCHIVE RECORDED",
                    10, won ? (Color)FormationHudChrome.MutedGold : FormationHudChrome.MutedText, alpha * .86f, 650);
            else if (!string.IsNullOrEmpty(record.FinishedAt))
                SummaryText(new Rect(tx, rect.yMax - 20, 320, 16), $"记录时间  {record.FinishedAt}", 11,
                    FormationHudChrome.MutedText, alpha * .85f);

            // Right KPI strip
            float metricsW = compact ? 290f : 430f;
            float mx = rect.xMax - metricsW - (compact ? 14f : (AwaitingOptionalRewards ? 58f : 22f));
            float colW = metricsW / 3f;
            DrawSummaryKpi(new Rect(mx, rect.y + (compact ? 14 : 18), colW - 6, rect.height - 28),
                "队伍生命", $"{record.SquadHP}/100",
                record.SquadHP >= 80 ? SettlementEmerald : record.SquadHP > 0 ? FormationHudChrome.TechCyan : FormationHudChrome.CrimsonAccent,
                alpha, compact);
            DrawSummaryKpi(new Rect(mx + colW, rect.y + (compact ? 14 : 18), colW - 6, rect.height - 28),
                "属性点", $"+{record.PointsAwarded}", FormationHudChrome.WarmGoldLight, alpha, compact);
            DrawSummaryKpi(new Rect(mx + colW * 2f, rect.y + (compact ? 14 : 18), colW, rect.height - 28),
                "军团等级", $"{record.Level}级 · {record.Gold}金", FormationHudChrome.IvoryText, alpha, compact);

            if (record.UnlockedDifficulty > 0 && !compact)
            {
                var unlockPill = new Rect(mx, rect.yMax - 27, 174, 20);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(unlockPill, SettlementFade(new Color(.24f, .18f, .06f, .92f), alpha));
                    ApprovedUi.Border(unlockPill, SettlementFade(FormationHudChrome.WarmGold, alpha * .85f));
                }
                SummaryText(unlockPill, $"◆ 已解锁难度 {record.UnlockedDifficulty:00}", 11,
                    FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.MiddleCenter);
            }
        }

        static void DrawSummaryKpi(Rect rect, string caption, string value, Color valueColor, float alpha, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(rect.x - 4, rect.y + 8, 1, rect.height - 16), SettlementFade(SettlementRule, alpha * .75f));
            SummaryText(new Rect(rect.x + 6, rect.y + 4, rect.width - 8, 18), caption, 11, FormationHudChrome.MutedText, alpha, 600);
            SummaryText(new Rect(rect.x + 6, rect.y + (compact ? 24 : 26), rect.width - 8, 34), value, compact ? 18 : 22, valueColor, alpha, 700);
        }

        void DrawMatchDamageRankingPanel(Rect rect, FormationMatchRecord record, float elapsed, float alpha,
            ref Vector2 scroll, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(rect,
                    FormationHudChrome.NavyConsoleBezel(compact ? "hist-dmg-panel" : "finale-dmg-panel",
                        Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height), 6f, 16f, 6f, 16f),
                    new Color(1f, 1f, 1f, alpha));
                Fill(new Rect(rect.x + 2, rect.y + 10, 3, 22), SettlementFade(FormationHudChrome.WarmGold, alpha));
            }

            float pad = compact ? 14f : 18f;
            SummaryText(new Rect(rect.x + pad, rect.y + 10, 220, 24), "最终关输出排行榜", compact ? 15 : 17,
                FormationHudChrome.IvoryText, alpha, 700);
            SummaryText(new Rect(rect.xMax - 190 - pad, rect.y + 10, 190, 24),
                $"总伤害 {FormatSummaryDamage(record.TotalFinalDamage)}", compact ? 13 : 14,
                FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.MiddleRight);
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(rect.x + pad, rect.y + 40, rect.width - pad * 2f, 1), SettlementFade(SettlementRule, alpha));

            var rows = record.FinalDamageRanking ?? Array.Empty<FormationMatchDamageRecord>();
            if (rows.Length == 0)
            {
                SummaryText(new Rect(rect.x + pad, rect.y + 80, rect.width - pad * 2f, 40),
                    "暂无本关输出数据", 14, FormationHudChrome.MutedText, alpha, 500, TextAnchor.MiddleCenter);
                return;
            }

            float topDamage = Mathf.Max(1f, rows[0].Damage);
            float totalDamage = Mathf.Max(1f, record.TotalFinalDamage > 0f ? record.TotalFinalDamage : rows.Sum(r => r.Damage));
            float barAnim = compact ? 1f : SettlementMotion(elapsed, .26f, .96f);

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

        void DrawDamageRankingRow(Rect rect, FormationMatchDamageRecord row, int rank, float topDamage, float totalDamage,
            float barAnim, float alpha, bool isMvp, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
            {
                if (isMvp)
                {
                    FormationHudChrome.DrawTinted(rect,
                        FormationHudChrome.RecessedWell("dmg-mvp-well", Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height),
                            4f, 12f, 4f, 12f, FormationHudChrome.WarmGold), new Color(1f, 1f, 1f, alpha));
                    Fill(new Rect(rect.x + 1, rect.y + 6, 3, rect.height - 12), SettlementFade(FormationHudChrome.WarmGold, alpha));
                }
                else
                {
                    Fill(rect, SettlementFade(new Color(.07f, .10f, .17f, .86f), alpha));
                    ApprovedUi.Border(rect, SettlementFade(new Color(.34f, .44f, .62f, .42f), alpha));
                }
            }

            float pSize = isMvp ? (compact ? 54f : 62f) : (compact ? 36f : 40f);
            float pX = isMvp ? rect.x + 12f : rect.x + 34f;
            float pY = rect.center.y - pSize * .5f;

            if (!isMvp)
            {
                Color rankColor = rank == 1 ? (Color)FormationHudChrome.TechCyan :
                    rank == 2 ? SettlementEmerald : FormationHudChrome.MutedText;
                SummaryText(new Rect(rect.x + 4, rect.y, 26, rect.height), (rank + 1).ToString(),
                    compact ? 14 : 15, rankColor, alpha, 700, TextAnchor.MiddleCenter);
            }

            var portraitRect = new Rect(pX, pY, pSize, pSize);
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(portraitRect,
                    FormationHudChrome.BenchOccupiedBackdrop(row.Cost, Mathf.RoundToInt(pSize), Mathf.RoundToInt(pSize)),
                    new Color(1f, 1f, 1f, alpha));
                var sprite = FormationUnitArt.For(row.ArtId)?.Portrait ?? FormationUnitArt.For(row.CardId)?.Portrait;
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                ApprovedShopPresentation.DrawTestPortrait(new Rect(portraitRect.x + 2, portraitRect.y + 2, pSize - 4, pSize - 4), sprite);
                GUI.color = prev;
                ApprovedUi.Border(portraitRect, SettlementFade(isMvp ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.FeeColor(row.Cost), alpha),
                    isMvp ? 1.6f : 1f);
                if (isMvp)
                {
                    var mvpTag = new Rect(portraitRect.x - 1, portraitRect.y - 1, 34, 15);
                    Fill(mvpTag, SettlementFade(FormationHudChrome.WarmGold, alpha));
                    SummaryText(mvpTag, "MVP", 10, new Color32(18, 22, 34, 255), alpha, 700, TextAnchor.MiddleCenter);
                }
            }

            float infoX = portraitRect.xMax + 10f;
            float infoW = rect.xMax - infoX - 12f;
            string stars = !row.Shared && row.Star > 0 ? " " + new string('★', Mathf.Clamp(row.Star, 1, 4)) : "";
            SummaryText(new Rect(infoX, rect.y + (isMvp ? 8 : 5), infoW - 108f, 22), row.Name + stars,
                isMvp ? (compact ? 15 : 16) : (compact ? 13 : 14),
                isMvp ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText, alpha, 700);

            float share = Mathf.Clamp01(row.Damage / totalDamage);
            float shownDmg = row.Damage * barAnim;
            SummaryText(new Rect(rect.xMax - 126f, rect.y + (isMvp ? 6 : 4), 114f, 24),
                FormatSummaryDamage(shownDmg), isMvp ? (compact ? 18 : 21) : (compact ? 14 : 15),
                isMvp ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.IvoryText, alpha, 700, TextAnchor.MiddleRight);

            float barY = isMvp ? rect.y + (compact ? 42 : 46) : rect.y + (compact ? 30 : 33);
            float barH = isMvp ? 10f : 7f;
            float barW = infoW - 52f;
            if (Event.current.type == EventType.Repaint)
            {
                var track = new Rect(infoX, barY, barW, barH);
                Fill(track, SettlementFade(SettlementTrack, alpha));
                float ratio = Mathf.Clamp01(row.Damage / topDamage) * barAnim;
                if (ratio > .005f)
                    FormationHudChrome.DrawTinted(new Rect(track.x, track.y, Mathf.Max(4f, track.width * ratio), track.height),
                        RunSummaryDamageBarTexture(rank), new Color(1f, 1f, 1f, alpha));
            }
            SummaryText(new Rect(infoX + barW + 4f, barY - 5f, 48f, barH + 10f), $"{share:P0}",
                isMvp ? 12 : 11, isMvp ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.TechCyan,
                alpha, 700, TextAnchor.MiddleRight);

            if (isMvp)
            {
                SummaryText(new Rect(infoX, rect.yMax - 22, infoW, 18),
                    $"终局最高输出 · 团队占比 {share:P1}", 11, FormationHudChrome.MutedText, alpha * .92f, 500);
            }
        }

        void DrawMatchLineupPanel(Rect rect, FormationMatchRecord record, float alpha, bool compact)
        {
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(rect,
                    FormationHudChrome.NavyConsoleBezel(compact ? "hist-lineup-panel" : "finale-lineup-panel",
                        Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height), 6f, 16f, 6f, 16f),
                    new Color(1f, 1f, 1f, alpha));
                Fill(new Rect(rect.x + 2, rect.y + 10, 3, 20), SettlementFade(FormationHudChrome.TechCyan, alpha));
            }

            var lineup = record.Lineup ?? Array.Empty<FormationMatchUnitRecord>();
            int totalEquip = lineup.Sum(u => u?.EquipmentKeys?.Length ?? 0);
            float pad = compact ? 12f : 16f;
            SummaryText(new Rect(rect.x + pad, rect.y + 8, 220, 24), "本局阵容与配装", compact ? 15 : 17,
                FormationHudChrome.IvoryText, alpha, 700);
            SummaryText(new Rect(rect.xMax - 220 - pad, rect.y + 8, 220, 24),
                $"上阵 {lineup.Length} 人  ·  装备 {totalEquip} 件", 12, FormationHudChrome.MutedText, alpha, 600, TextAnchor.MiddleRight);
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(rect.x + pad, rect.y + 36, rect.width - pad * 2f, 1), SettlementFade(SettlementRule, alpha));

            if (lineup.Length == 0)
            {
                SummaryText(new Rect(rect.x + pad, rect.y + 90, rect.width - pad * 2f, 40),
                    "未记录上阵阵容", 14, FormationHudChrome.MutedText, alpha, 500, TextAnchor.MiddleCenter);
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

                // Bottom name scrim inside portrait
                var nameBand = new Rect(portraitBox.x + 1, portraitBox.yMax - 20, portraitBox.width - 2, 19);
                Fill(nameBand, SettlementFade(new Color(.04f, .06f, .12f, .86f), alpha));
                ApprovedUi.Border(portraitBox, SettlementFade(FormationHudChrome.FeeColor(unit.Cost), alpha * .92f), 1.3f);
            }

            // Star badge top-right
            string stars = new string('★', Mathf.Clamp(unit.Star, 1, 4));
            SummaryText(new Rect(portraitBox.x + 3, portraitBox.y + 2, portraitBox.width - 6, 15), stars,
                compact ? 10 : 11, FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.UpperRight);

            // Unit name
            int nameSize = unit.Name != null && unit.Name.Length >= 5 ? 10 : (compact ? 10 : 11);
            SummaryText(new Rect(portraitBox.x + 3, portraitBox.yMax - 20, portraitBox.width - 6, 19), unit.Name,
                nameSize, FormationHudChrome.IvoryText, alpha, 650, TextAnchor.MiddleCenter);

            // 3 Equipment slots strip right beneath portrait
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
                    Fill(slot, SettlementFade(hasItem ? new Color(.10f, .14f, .24f, .96f) : new Color(.06f, .08f, .14f, .62f), alpha));
                    ApprovedUi.Border(slot, SettlementFade(hasItem ? (Color)FormationHudChrome.WarmGold : new Color(.28f, .35f, .48f, .45f), alpha));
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
                FormationHudChrome.DrawTinted(rect,
                    FormationHudChrome.NavyConsoleBezel(compact ? "hist-syn-panel" : "finale-syn-panel",
                        Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height), 6f, 14f, 6f, 14f),
                    new Color(1f, 1f, 1f, alpha));
                Fill(new Rect(rect.x + 2, rect.y + 10, 3, 18), SettlementFade(FormationHudChrome.WarmGold, alpha));
            }

            float pad = compact ? 12f : 16f;
            var traits = record.Traits ?? Array.Empty<FormationMatchTraitRecord>();
            SummaryText(new Rect(rect.x + pad, rect.y + 7, 160, 22), "激活羁绊", compact ? 14 : 15,
                FormationHudChrome.IvoryText, alpha, 700);
            SummaryText(new Rect(rect.xMax - 180 - pad, rect.y + 7, 180, 22),
                traits.Length > 0 ? $"已激活 {traits.Length} 条羁绊" : "无激活羁绊", 11,
                FormationHudChrome.MutedText, alpha, 500, TextAnchor.MiddleRight);

            if (traits.Length == 0)
            {
                SummaryText(new Rect(rect.x + pad, rect.y + 42, rect.width - pad * 2f, 36),
                    "本局未激活羁绊档位", 13, FormationHudChrome.MutedText, alpha, 500, TextAnchor.MiddleCenter);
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
                    $"{t.Name} {t.ActiveLevel}", compact ? 10 : 11, FormationHudChrome.IvoryText, alpha, 650, TextAnchor.MiddleCenter);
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
                FormationHudChrome.DrawTinted(left,
                    FormationHudChrome.RecessedWell("sum-build-left", Mathf.RoundToInt(left.width), Mathf.RoundToInt(left.height), 4f, 12f, 4f, 12f),
                    new Color(1f, 1f, 1f, alpha));
                FormationHudChrome.DrawTinted(right,
                    FormationHudChrome.RecessedWell("sum-build-right", Mathf.RoundToInt(right.width), Mathf.RoundToInt(right.height), 4f, 12f, 4f, 12f),
                    new Color(1f, 1f, 1f, alpha));
            }

            // Left: Preplan & Augments
            SummaryText(new Rect(left.x + 12, left.y + 8, left.width - 24, 20),
                $"战略预案 · {record.PreplanName}", 13, FormationHudChrome.WarmGoldLight, alpha, 700);
            string augText = record.AugmentNames is { Length: > 0 }
                ? "战略战备：" + string.Join("、", record.AugmentNames)
                : "战略战备：无";
            SummaryText(new Rect(left.x + 12, left.y + 32, left.width - 24, left.height - 40),
                augText, compact ? 11 : 12, FormationHudChrome.IvoryText, alpha * .92f, 400, TextAnchor.UpperLeft, wrap: true);

            // Right: Difficulty Tags & Run Metadata
            SummaryText(new Rect(right.x + 12, right.y + 8, right.width - 24, 20),
                "环境标签与战绩摘要", 13, FormationHudChrome.TechCyan, alpha, 700);
            string tagLine = record.DifficultyTags is { Length: > 0 }
                ? "负面标签：" + string.Join("、", record.DifficultyTags)
                : "负面标签：无";
            string metaLine = $"节点 {record.FinalNodeId} · 希望 {record.Hope} · 连胜 {record.WinStreak}";
            SummaryText(new Rect(right.x + 12, right.y + 32, right.width - 24, right.height - 58),
                tagLine, compact ? 11 : 12,
                record.DifficultyTags is { Length: > 0 } ? (Color)FormationHudChrome.CrimsonAccent : FormationHudChrome.MutedText,
                alpha * .94f, 500, TextAnchor.UpperLeft, wrap: true);
            SummaryText(new Rect(right.x + 12, right.yMax - 24, right.width - 24, 18),
                metaLine, 11, FormationHudChrome.MutedText, alpha * .90f, 500);
        }

        // ------------------------------------------------------------------
        // Out-of-Run Match History Browser (Title Page -> "对局记录")
        // ------------------------------------------------------------------
        void DrawFormationMatchHistory()
        {
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(BattleRect, RunSummaryBackdropTexture(true), Color.white);
                Fill(new Rect(0, 0, 1280, 3), FormationHudChrome.WarmGold);
            }

            var all = MatchHistoryArchive.Records;
            var filtered = all.Where(r => matchHistoryFilterIndex switch
            {
                1 => r.Won,
                2 => !r.Won,
                _ => true
            }).ToArray();

            // Top header bar
            var topBar = new Rect(28, 14, 1224, 54);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(topBar,
                    FormationHudChrome.NavyConsoleBezel("history-top-bar", 612, 54, 4f, 12f, 4f, 12f), Color.white);

            if (Button(new Rect(topBar.x + 12, topBar.y + 10, 116, 34), "‹ 返回标题"))
            {
                CloseFormationMatchHistory();
                return;
            }

            SummaryText(new Rect(topBar.x + 146, topBar.y + 6, 170, 42), "对局记录", 26, FormationHudChrome.WarmGoldLight, 1f, 700);
            int total = MatchHistoryArchive.Count;
            int wins = MatchHistoryArchive.VictoryCount;
            string stats = total > 0
                ? $"共 {total} 局  ·  通关 {wins} 局  ·  胜率 {(float)wins / total:P0}"
                : "尚无历史正式挑战记录";
            SummaryText(new Rect(topBar.x + 286, topBar.y + 12, 420, 30), stats, 13, FormationHudChrome.MutedText, 1f, 600);

            for (int f = 0; f < MatchHistoryFilterLabels.Length; f++)
            {
                var tabRect = new Rect(topBar.xMax - 274 + f * 88, topBar.y + 11, 80, 32);
                bool active = matchHistoryFilterIndex == f;
                if (Button(tabRect, MatchHistoryFilterLabels[f], true, active) && !active)
                {
                    matchHistoryFilterIndex = f;
                    matchHistoryListScroll = Vector2.zero;
                    matchHistoryDamageScroll = Vector2.zero;
                }
            }

            if (filtered.Length == 0)
            {
                var emptyBox = new Rect(300, 210, 680, 280);
                if (Event.current.type == EventType.Repaint)
                    FormationHudChrome.DrawTinted(emptyBox,
                        FormationHudChrome.NavyConsoleBezel("history-empty-box", 680, 280, 6f, 18f, 6f, 18f), Color.white);
                SummaryText(new Rect(emptyBox.x + 30, emptyBox.y + 52, emptyBox.width - 60, 42),
                    total == 0 ? "暂无对局记录" : "当前筛选下暂无对局记录", 28, FormationHudChrome.WarmGoldLight, 1f, 700, TextAnchor.MiddleCenter);
                SummaryText(new Rect(emptyBox.x + 44, emptyBox.y + 112, emptyBox.width - 88, 56),
                    "完成任意一局正式挑战（通关三个位面或队伍生命归零）后，系统将自动保存本局阵容、配装、激活羁绊与最终关输出排行榜，供随时回看。",
                    14, FormationHudChrome.MutedText, 1f, 400, TextAnchor.MiddleCenter, wrap: true);
                if (DrawSummaryPrimaryCta(new Rect(emptyBox.center.x - 110, emptyBox.yMax - 74, 220, 44), "前往开始挑战", true, 1f))
                    formationStartPage = FormationStartPage.Difficulty;
                return;
            }

            var selected = filtered.FirstOrDefault(r => r.Id == matchHistorySelectedId) ?? filtered[0];
            matchHistorySelectedId = selected.Id;

            // Left Master Run List
            var listPanel = new Rect(28, 80, 316, 616);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(listPanel,
                    FormationHudChrome.NavyConsoleBezel("history-list-panel", 316, 616, 6f, 14f, 6f, 14f), Color.white);

            var listView = new Rect(listPanel.x + 10, listPanel.y + 12, listPanel.width - 20, listPanel.height - 24);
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
            var detailHeader = new Rect(358, 80, 894, 96);
            DrawMatchReportHeader(detailHeader, selected, 2f, 1f, compact: true);

            var detailDmg = new Rect(358, 188, 376, 508);
            DrawMatchDamageRankingPanel(detailDmg, selected, 2f, 1f, ref matchHistoryDamageScroll, compact: true);

            var detailLineup = new Rect(746, 188, 506, 250);
            DrawMatchLineupPanel(detailLineup, selected, 1f, compact: true);

            var detailSynergy = new Rect(746, 448, 506, 108);
            DrawMatchSynergyPanel(detailSynergy, selected, 1f, compact: true);

            var detailBuild = new Rect(746, 566, 506, 130);
            DrawMatchBuildPanel(detailBuild, selected, 1f, compact: true);
        }

        bool DrawMatchHistoryListItem(Rect rect, FormationMatchRecord rec, bool selected)
        {
            TrackFormationUiHover("hist-row:" + rec.Id, rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            if (Event.current.type == EventType.Repaint)
            {
                Color bg = selected ? new Color(.14f, .22f, .36f, .96f)
                    : hover ? new Color(.11f, .16f, .27f, .94f)
                    : new Color(.07f, .10f, .17f, .90f);
                Fill(rect, bg);
                ApprovedUi.Border(rect, selected ? (Color)FormationHudChrome.WarmGold : new Color(.34f, .44f, .62f, .45f),
                    selected ? 1.6f : 1f);
                Fill(new Rect(rect.x + 1, rect.y + 4, 3, rect.height - 8),
                    rec.Won ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonAccent);
            }

            // Top row: Result tag + Difficulty + Date
            string badgeText = rec.Won ? $"通关 {rec.Grade}" : $"止步 {rec.FinalNodeId}";
            var badgeRect = new Rect(rect.x + 10, rect.y + 8, 68, 20);
            if (Event.current.type == EventType.Repaint)
                Fill(badgeRect, rec.Won ? new Color(.24f, .18f, .06f, .94f) : new Color(.24f, .07f, .09f, .92f));
            SummaryText(badgeRect, badgeText, 11,
                rec.Won ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.CrimsonAccent, 1f, 700, TextAnchor.MiddleCenter);

            SummaryText(new Rect(badgeRect.xMax + 8, rect.y + 8, 62, 20), $"难度 {rec.Difficulty:00}", 11,
                FormationHudChrome.IvoryText, 1f, 700);
            string shortTime = rec.FinishedAt.Length >= 16 ? rec.FinishedAt.Substring(5) : rec.FinishedAt;
            SummaryText(new Rect(rect.xMax - 118, rect.y + 8, 110, 20), shortTime, 10,
                FormationHudChrome.MutedText, 1f, 500, TextAnchor.MiddleRight);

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
            SummaryText(new Rect(rect.x + 10, rect.yMax - 24, 155, 18), topTraits, 11, FormationHudChrome.TechCyan, 1f, 600);
            SummaryText(new Rect(rect.xMax - 118, rect.yMax - 24, 110, 18),
                $"总伤 {FormatSummaryDamage(rec.TotalFinalDamage)}", 11, FormationHudChrome.WarmGold, 1f, 650, TextAnchor.MiddleRight);

            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (clicked) PlayFormationUiSound(FormationUiSound.Click);
            return clicked;
        }
    }
}
