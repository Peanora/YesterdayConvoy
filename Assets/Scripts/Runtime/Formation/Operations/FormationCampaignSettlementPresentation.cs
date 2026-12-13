using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float SettlementLifeAt = .30f;
        const float SettlementLedgerAt = 2f;
        const float SettlementActionsAt = 2.90f;
        static readonly Color SettlementPaper = new Color32(18, 25, 42, 246);
        static readonly Color SettlementInk = FormationHudChrome.IvoryText;
        static readonly Color SettlementMuted = FormationHudChrome.MutedText;
        static readonly Color SettlementEdge = FormationHudChrome.MutedGold;
        static readonly Color SettlementRule = new Color(0.45f, 0.56f, 0.74f, 0.30f);
        static readonly Color SettlementHealth = FormationHudChrome.TechCyan;
        static readonly Color SettlementEmerald = new Color32(94, 224, 178, 255);
        static readonly Color SettlementTrack = new Color32(10, 14, 24, 240);
        static readonly Color SettlementDebit = FormationHudChrome.CrimsonAccent;
        static readonly Color SettlementIncome = FormationHudChrome.WarmGold;
        static readonly string[] SettlementBallColors = { "白", "蓝", "金", "彩" };
        static readonly Dictionary<(int, Color32, int, TextAnchor), GUIStyle> SettlementLabelStyles = new();

        float campaignSettlementElapsed;
        int campaignSettlementBattleGold;
        bool campaignSettlementHasLootRow;

        internal bool CampaignSettlementResultVisible => Campaign is { IsPractice: false, LastBattleSettlement: { } result } &&
            Model is { Phase: FormationPhase.Won or FormationPhase.Lost } &&
            result.NodeId == Campaign.CurrentNode.Id && !campaignResultSummaryOpen;
        internal float CampaignSettlementElapsed => CampaignSettlementResultVisible ? campaignSettlementElapsed : 0;
        internal bool CampaignSettlementLifeVisible => CampaignSettlementResultVisible && CampaignSettlementElapsed >= SettlementLifeAt;
        internal bool CampaignSettlementLedgerVisible => CampaignSettlementResultVisible && CampaignSettlementElapsed >= SettlementLedgerAt;
        internal bool CampaignSettlementActionsVisible => CampaignSettlementResultVisible && CampaignSettlementElapsed >= SettlementActionsAt;
        internal bool CampaignSettlementKeepsBattleView => CampaignSettlementResultVisible && !CampaignSettlementActionsVisible;
        internal Rect CampaignSettlementPanelRect
        {
            get
            {
                if (!CampaignSettlementResultVisible) return Rect.zero;
                float elapsed = CampaignSettlementElapsed;
                float expand = SettlementMotion(elapsed, 1.80f, 2.20f);
                float appear = SettlementMotion(elapsed, .05f, .30f);
                float expandedTop = campaignSettlementHasLootRow ? 78f : 96f;
                float expandedHeight = campaignSettlementHasLootRow ? 560f : 504f;
                return new Rect(272, Mathf.Lerp(196f, expandedTop, expand) + 10f * (1f - appear),
                    736, Mathf.Lerp(286f, expandedHeight, expand));
            }
        }
        internal Rect CampaignSettlementContinueRect
        {
            get
            {
                var panel = CampaignSettlementPanelRect;
                return CampaignSettlementResultVisible ? new Rect(panel.xMax - 224, panel.yMax - 64, 192, 44) : Rect.zero;
            }
        }

        bool CampaignSettlementBlocksPoint(Vector2 point) => CampaignSettlementKeepsBattleView ||
            CampaignSettlementResultVisible && CampaignSettlementPanelRect.Contains(point);

        void StartCampaignSettlementPresentation(int battleGold)
        {
            campaignSettlementElapsed = 0;
            battleReviewOpen = false;
            reviewFocusInstance = 0;
            campaignSettlementBattleGold = battleGold;
            campaignSettlementHasLootRow = Campaign.LastBattleSettlement.Drops.Count > 0;
            PlayFormationUiSound(Campaign.LastBattleSettlement.Won ? FormationUiSound.BattleVictory : FormationUiSound.BattleDefeat);
        }

        void TickCampaignSettlementPresentation()
        {
            if (!CampaignSettlementKeepsBattleView) return;
            // A hitch or a suspended window should not skip an entire visible beat.
            campaignSettlementElapsed = Mathf.Min(SettlementActionsAt,
                campaignSettlementElapsed + Mathf.Min(Time.unscaledDeltaTime, .10f));
        }

        static float SettlementMotion(float elapsed, float start, float end) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(start, end, elapsed));

        static float SettlementOvershoot(float elapsed, float start, float end)
        {
            float t = Mathf.Clamp01(Mathf.InverseLerp(start, end, elapsed));
            float inv = t - 1f;
            return 1f + 2.1f * inv * inv * inv + 1.1f * inv * inv;
        }

        static Color SettlementFade(Color color, float alpha) => new Color(color.r, color.g, color.b, color.a * alpha);

        static GUIStyle SettlementCachedStyle(int size, Color color, int weight, TextAnchor align)
        {
            var key = (size, (Color32)color, weight, align);
            if (!SettlementLabelStyles.TryGetValue(key, out var style))
            {
                style = ApprovedUi.Text(null, size, align, color, weight);
                style.clipping = TextClipping.Clip;
                SettlementLabelStyles[key] = style;
            }
            return style;
        }

        static void SettlementText(Rect rect, string text, int size, Color color, float alpha,
            int weight = 400, TextAnchor align = TextAnchor.MiddleLeft)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text) || alpha <= .001f) return;
            if (size >= 20)
            {
                var previous = GUI.color;
                GUI.color = SettlementFade(previous, alpha);
                FormationPrint.Text(rect, text, size, color, weight >= 500, align);
                GUI.color = previous;
            }
            else GUI.Label(rect, text, SettlementCachedStyle(size, SettlementFade(color, alpha), weight, align));
        }

        static Texture2D SettlementBackdropVignette() =>
            FormationHudChrome.BuildTexture("settlement-scrim-vignette-v1", 256, 144, (x, y) =>
            {
                float u = (x + .5f) / 256f - .5f;
                float v = (y + .5f) / 144f - .5f;
                float dist = Mathf.Clamp01(Mathf.Sqrt(u * u * 1.9f + v * v * 2.2f));
                Color c = new Color(.03f, .045f, .085f, Mathf.Lerp(.50f, .80f, dist * dist));
                return c;
            });

        static Texture2D SettlementVictoryAura() =>
            FormationHudChrome.BuildTexture("settlement-victory-aura-v1", 256, 128, (x, y) =>
            {
                float u = ((x + .5f) / 256f - .5f) * 2f;
                float v = ((y + .5f) / 128f - .5f) * 2f;
                float r = Mathf.Sqrt(u * u + v * v);
                float glow = Mathf.Pow(Mathf.Clamp01(1f - r), 2.15f);
                float angle = Mathf.Atan2(v, u);
                float rays = .78f + .22f * Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 7f)), 3f);
                Color col = Color.Lerp(FormationHudChrome.WarmGold, FormationHudChrome.WarmGoldLight, glow);
                col.a = glow * rays * .48f;
                return col;
            });

        static Texture2D SettlementHeaderBanner(bool won) =>
            FormationHudChrome.BuildTexture(won ? "settlement-header-win-v1" : "settlement-header-loss-v1", 368, 114, (x, y) =>
            {
                float u = (x + .5f) / 368f;
                float v = (y + .5f) / 114f;
                Color baseTop = won ? new Color(.14f, .16f, .24f, .96f) : new Color(.14f, .10f, .16f, .96f);
                Color baseBot = new Color(.07f, .10f, .17f, .96f);
                Color c = Color.Lerp(baseTop, baseBot, v);

                float dx = (u - (won ? .28f : .22f)) * 1.6f;
                float dy = (v - .22f) * 1.8f;
                float bloom = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy)), 2.0f);
                Color accent = won ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonAccent;
                c = Color.Lerp(c, accent, bloom * (won ? .26f : .18f));

                // Subtle diagonal metallic hatch on right
                if (u > .45f && ((x - y) % 14 == 0))
                    c = Color.Lerp(c, accent, .04f * ((u - .45f) / .55f));

                // Top gilded/crimson filament
                if (y < 3) c = Color.Lerp(c, won ? (Color)FormationHudChrome.WarmGoldLight : FormationHudChrome.CrimsonAccent, .92f);
                else if (y == 3) c = Color.Lerp(c, accent, .45f);
                c.a = .92f;
                return c;
            });

        static Texture2D SettlementSheenTexture() =>
            FormationHudChrome.BuildTexture("settlement-sheen-v1", 128, 32, (x, y) =>
            {
                float u = (x + .5f) / 128f;
                float v = (y + .5f) / 32f;
                float diag = u - (v - .5f) * .35f;
                float band = Mathf.Exp(-Mathf.Pow((diag - .5f) * 5.2f, 2f));
                return new Color(1f, .95f, .76f, band * .38f);
            });

        static Texture2D SettlementVitalityFill(bool won) =>
            FormationHudChrome.BuildTexture(won ? "settlement-hp-win" : "settlement-hp-loss", 128, 12, (x, y) =>
            {
                float u = (x + .5f) / 128f;
                float v = (y + .5f) / 12f;
                Color c = won
                    ? Color.Lerp(FormationHudChrome.TechCyan, SettlementEmerald, u)
                    : Color.Lerp(new Color32(72, 166, 224, 255), FormationHudChrome.TechCyan, u);
                float gloss = Mathf.Clamp01(1f - Mathf.Abs(v - .28f) * 2.8f) * .25f;
                c = Color.Lerp(c, Color.white, gloss);
                c.a = 1f;
                return c;
            });

        void DrawCampaignResult()
        {
            if (!CampaignSettlementResultVisible) return;
            var result = Campaign.LastBattleSettlement;
            float elapsed = CampaignSettlementElapsed;
            float scrimAlpha = SettlementMotion(elapsed, 0, .30f);
            float appear = SettlementMotion(elapsed, .05f, .30f);

            if (Event.current.type == EventType.Repaint)
                DrawSettlementBackdrop(result.Won, scrimAlpha, elapsed);
            if (appear <= 0) return;

            var r = CampaignSettlementPanelRect;
            if (Event.current.type == EventType.Repaint)
            {
                // Grounded soft shadow & golden halo behind victory card
                if (result.Won)
                {
                    float pulse = .86f + .14f * Mathf.Sin(elapsed * 2.4f);
                    var halo = new Rect(r.center.x - 470f, r.y - 96f, 940f, 320f);
                    FormationHudChrome.DrawTinted(halo, SettlementVictoryAura(), new Color(1f, 1f, 1f, appear * pulse));
                }
                Fill(new Rect(r.x + 4, r.y + 8, r.width, r.height), SettlementFade(new Color32(2, 4, 10, 145), appear));
                var bezel = FormationHudChrome.CampaignResult.Texture;
                FormationHudChrome.DrawTinted(r, bezel, new Color(1f, 1f, 1f, appear));

                // Header banner surface
                var headerRect = new Rect(r.x + 2, r.y + 2, r.width - 4, 110);
                FormationHudChrome.DrawTinted(headerRect, SettlementHeaderBanner(result.Won), new Color(1f, 1f, 1f, appear));

                // Diagonal metallic light sweep across victory header
                if (result.Won)
                {
                    float sheenT = Mathf.InverseLerp(.34f, 1.18f, elapsed);
                    if (sheenT > 0f && sheenT < 1f)
                    {
                        float sx = Mathf.Lerp(headerRect.x - 140f, headerRect.xMax + 40f, sheenT);
                        float x0 = Mathf.Max(headerRect.x, sx);
                        float x1 = Mathf.Min(headerRect.xMax, sx + 190f);
                        if (x1 > x0 + 2f)
                            FormationHudChrome.DrawTinted(new Rect(x0, headerRect.y, x1 - x0, headerRect.height),
                                SettlementSheenTexture(), new Color(1f, 1f, 1f, appear * Mathf.Sin(sheenT * Mathf.PI)));
                    }
                }
            }

            float x = r.x + 32, right = r.xMax - 32, y = r.y, width = right - x;
            DrawCampaignSettlementHeader(result, x, right, y, width, elapsed, appear);

            if (BattleReviewVisible)
            {
                DrawFormationBattleReview(r);
            }
            else
            {
                if (result.Won)
                    DrawCampaignVictoryHighlights(result, x, right, y, elapsed);
                else
                    DrawCampaignSettlementLife(result, x, right, y, elapsed);

                if (CampaignSettlementLedgerVisible)
                    DrawCampaignSettlementLedger(result, x, right, y, elapsed);
            }
            DrawCampaignSettlementAction(result.Won, elapsed);
        }

        void DrawSettlementBackdrop(bool won, float alpha, float elapsed)
        {
            FormationHudChrome.DrawTinted(BattleRect, SettlementBackdropVignette(), new Color(1f, 1f, 1f, alpha));
            if (!won || alpha <= .01f) return;

            // Opening golden horizon flash beam on victory reveal
            float flareT = Mathf.InverseLerp(.04f, .52f, elapsed);
            if (flareT > 0f && flareT < 1f)
            {
                float beamAlpha = Mathf.Sin(flareT * Mathf.PI) * .55f * alpha;
                float beamW = Mathf.Lerp(260f, 1180f, Mathf.SmoothStep(0, 1, flareT));
                float beamY = 236f;
                Fill(new Rect(640f - beamW * .5f, beamY - 2f, beamW, 4f),
                    new Color(1f, .92f, .64f, beamAlpha));
                Fill(new Rect(640f - beamW * .35f, beamY - 12f, beamW * .70f, 24f),
                    new Color(1f, .82f, .38f, beamAlpha * .24f));
            }

            // Subtle floating golden motes along the outer flanks (deterministic, zero alloc)
            for (int i = 0; i < 16; i++)
            {
                float side = (i % 2 == 0) ? -1f : 1f;
                float lane = (i / 2) / 8f;
                float speed = 26f + (i % 4) * 11f;
                float cycle = Mathf.Repeat(elapsed * (speed / 360f) + lane * .83f + (i * .17f), 1f);
                float px = 640f + side * (386f + (i % 5) * 44f + Mathf.Sin(elapsed * 1.4f + i * 1.9f) * 16f);
                float py = Mathf.Lerp(660f, 70f, cycle);
                float moteAlpha = Mathf.Sin(cycle * Mathf.PI) * (.32f + .26f * Mathf.Sin(elapsed * 3.2f + i)) * alpha;
                if (moteAlpha <= .02f) continue;
                float size = (i % 3 == 0) ? 4.5f : 3f;
                Color moteColor = (i % 4 == 0) ? (Color)FormationHudChrome.TechCyan : FormationHudChrome.WarmGoldLight;
                FormationHudChrome.DrawDiamond(new Vector2(px, py), size, SettlementFade(moteColor, moteAlpha));
            }
        }

        void DrawCampaignSettlementHeader(FormationCampaignRun.BattleSettlement result, float x, float right, float y,
            float width, float elapsed, float appear)
        {
            string kind = Campaign.CurrentNode.Kind == "战斗战备" ? "战斗" : Campaign.CurrentNode.Kind;
            if (kind == "奖励") kind = "奖励战";
            bool bossNode = kind.Contains("首领");
            string boardName = FormationBattleMaps.DisplayName(maps != null ? maps.ActiveBoard : Campaign.CurrentBoard);

            var nodeStamp = new Rect(x, y + 18, 44, 22);
            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawTinted(nodeStamp, FormationHudChrome.Pill("settle-node-pill", 88, 44, 5f),
                    SettlementFade(result.Won ? (bossNode ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.CrimsonTop) : FormationHudChrome.CrimsonTop, appear));
            SettlementText(nodeStamp, result.NodeId, 13, bossNode && result.Won ? new Color32(18, 22, 34, 255) : Color.white,
                appear, 700, TextAnchor.MiddleCenter);

            var kindPill = new Rect(nodeStamp.xMax + 8, y + 18, Math.Max(54f, kind.Length * 14f + 16f), 22);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(kindPill, SettlementFade(new Color(.10f, .18f, .30f, .92f), appear));
                ApprovedUi.Border(kindPill, SettlementFade(bossNode ? (Color)FormationHudChrome.WarmGold : FormationHudChrome.TechCyan, appear * .75f));
            }
            SettlementText(kindPill, kind, 12, bossNode ? (Color)FormationHudChrome.WarmGoldLight : SettlementHealth,
                appear, 700, TextAnchor.MiddleCenter);

            SettlementText(new Rect(kindPill.xMax + 10, y + 18, 260, 22), $"·  {boardName}", 13,
                SettlementMuted, appear * .95f, 500);
            SettlementText(new Rect(x, y + 92, 340, 16),
                result.Won ? "OPERATION CLEARED  ·  BLUE GATE BREACHED" : "OPERATION FAILED  ·  LINE HELD",
                10, result.Won ? (Color)FormationHudChrome.MutedGold : SettlementMuted, appear * .88f, 650);

            string headline = result.Won ? (bossNode ? "首领击破 · 蓝门突破" : "蓝门突破") : "挑战失利";
            int titleSize = headline.Length > 6 ? 32 : 38;
            SettlementText(new Rect(x + 2, y + 45, width - 160, 48), headline, titleSize,
                new Color(.02f, .03f, .07f, .72f), appear, 700);
            SettlementText(new Rect(x, y + 43, width - 160, 48), headline, titleSize,
                result.Won ? (Color)FormationHudChrome.WarmGoldLight : SettlementInk, appear, 700);

            if (result.Won)
                DrawVictoryStampSeal(right, y, elapsed, appear);
            else
            {
                string outcome = Model.RemainingDefenders > 0
                    ? $"超时 · 剩 {Model.RemainingDefenders}/{Model.InitialDefenderCount} 敌"
                    : "超时 · 未进蓝门";
                var pill = new Rect(right - 216, y + 52, 216, 34);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(pill, SettlementFade(new Color(.24f, .07f, .09f, .88f), appear));
                    ApprovedUi.Border(pill, SettlementFade(SettlementDebit, appear * .85f));
                }
                SettlementText(pill, outcome, 15, SettlementDebit, appear, 700, TextAnchor.MiddleCenter);
            }

            if (Event.current.type == EventType.Repaint)
            {
                float ruleY = y + 112f;
                Fill(new Rect(x, ruleY, width, 1), SettlementFade(result.Won ? (Color)FormationHudChrome.MutedGold : SettlementRule, appear * .55f));
                FormationHudChrome.DrawDiamond(new Vector2(x + width * .5f, ruleY + .5f), 4f,
                    SettlementFade(result.Won ? (Color)FormationHudChrome.WarmGold : SettlementDebit, appear));
            }
        }

        void DrawVictoryStampSeal(float right, float y, float elapsed, float appear)
        {
            float stampIn = SettlementMotion(elapsed, .16f, .34f);
            if (stampIn <= 0f || Event.current.type != EventType.Repaint) return;
            float settle = SettlementOvershoot(elapsed, .16f, .44f);
            float scale = Mathf.Lerp(1.62f, 1f, Mathf.Clamp(settle, 0f, 1.15f));
            var center = new Vector2(right - 66f, y + 60f);

            // Brief golden impact ring as seal slams down
            float ringT = Mathf.InverseLerp(.28f, .72f, elapsed);
            if (ringT > 0f && ringT < 1f)
            {
                float ringSize = Mathf.Lerp(54f, 128f, Mathf.SmoothStep(0, 1, ringT));
                float ringAlpha = (1f - ringT) * .55f * appear;
                ApprovedUi.Border(new Rect(center.x - ringSize * .5f, center.y - ringSize * .32f, ringSize, ringSize * .64f),
                    SettlementFade(FormationHudChrome.WarmGoldLight, ringAlpha), 1.6f);
            }

            int totalDeaths = Model.Units.Sum(u => u.Deaths);
            bool flawless = totalDeaths == 0 && Campaign.LastBattleSettlement.SquadHPBefore == Campaign.LastBattleSettlement.SquadHPAfter;
            string stampLabel = flawless ? "无损完胜" : "作战胜利";

            var matrix = GUI.matrix;
            var prev = GUI.color;
            GUIUtility.RotateAroundPivot(-6f, center);

            // Subtle archival seal backdrop texture behind the stamp
            var sealArt = FormationPrint.Asset("battle-order-seal");
            if (sealArt != null)
            {
                float artSize = 76f * scale;
                GUI.color = new Color(1f, .88f, .64f, .34f * stampIn * appear);
                GUI.DrawTexture(new Rect(center.x - artSize * .5f, center.y - artSize * .5f, artSize, artSize),
                    sealArt, ScaleMode.ScaleToFit, true);
                GUI.color = prev;
            }

            float w = 114f * scale, h = 42f * scale;
            var outer = new Rect(center.x - w * .5f, center.y - h * .5f, w, h);
            var inner = new Rect(outer.x + 3.5f, outer.y + 3.5f, outer.width - 7f, outer.height - 7f);
            Color sealAccent = flawless ? (Color)FormationHudChrome.WarmGold : SettlementDebit;
            Fill(outer, SettlementFade(new Color(.12f, .07f, .09f, .82f), stampIn * appear));
            ApprovedUi.Border(outer, SettlementFade(sealAccent, stampIn * appear), 2f);
            ApprovedUi.Border(inner, SettlementFade(sealAccent, stampIn * appear * .80f), 1f);
            SettlementText(outer, stampLabel, Mathf.RoundToInt(17 * Mathf.Min(scale, 1.18f)),
                flawless ? (Color)FormationHudChrome.WarmGoldLight : SettlementDebit, stampIn * appear, 700, TextAnchor.MiddleCenter);

            GUI.matrix = matrix;
            GUI.color = prev;
        }

        void DrawCampaignVictoryHighlights(FormationCampaignRun.BattleSettlement result, float x, float right, float y, float elapsed)
        {
            float reveal = SettlementMotion(elapsed, SettlementLifeAt, .54f);
            if (reveal <= 0f) return;

            float width = right - x;
            float rise = 8f * (1f - reveal);
            float cardY = y + 124f + rise;
            const float cardH = 128f;
            const float gap = 14f;
            float mvpW = 368f;
            float lifeW = width - mvpW - gap;

            // Left Card: MVP Spotlight & Combat Telemetry
            var mvpRect = new Rect(x, cardY, mvpW, cardH);
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(mvpRect,
                    FormationHudChrome.RecessedWell("settle-mvp-well", 368, 128, 4f, 12f, 4f, 12f, FormationHudChrome.MutedGold),
                    new Color(1f, 1f, 1f, reveal));
                Fill(new Rect(mvpRect.x + 1, mvpRect.y + 8, 3, mvpRect.height - 16), SettlementFade(SettlementIncome, reveal));
            }

            var rows = FormationDamageRankingRows();
            float totalDamage = rows.Sum(row => row.Damage);
            var mvp = rows.FirstOrDefault(row => row.Damage > 0) ?? rows.FirstOrDefault();
            int totalDeaths = Model.Units.Sum(u => u.Deaths);
            int defeated = Math.Max(0, Model.InitialDefenderCount - Model.RemainingDefenders);

            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawDiamond(new Vector2(mvpRect.x + 16, mvpRect.y + 16), 3.6f, SettlementFade(SettlementIncome, reveal));
            SettlementText(new Rect(mvpRect.x + 25, mvpRect.y + 6, 150, 20), "本场战功 · MVP", 12, SettlementIncome, reveal, 700);
            SettlementText(new Rect(mvpRect.xMax - 146, mvpRect.y + 6, 134, 20), $"用时 {Model.Clock:0.0} 秒", 12,
                SettlementHealth, reveal, 650, TextAnchor.MiddleRight);

            float countT = SettlementMotion(elapsed, .42f, 1.05f);
            if (mvp != null)
            {
                var portraitRect = new Rect(mvpRect.x + 14, mvpRect.y + 32, 62, 62);
                int mvpCost = DamageRowCost(mvp.CardId);
                if (Event.current.type == EventType.Repaint)
                {
                    FormationHudChrome.DrawTinted(portraitRect,
                        FormationHudChrome.BenchOccupiedBackdrop(mvpCost, 62, 62), new Color(1f, 1f, 1f, reveal));
                    var prev = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, reveal);
                    ApprovedShopPresentation.DrawTestPortrait(new Rect(portraitRect.x + 2, portraitRect.y + 2, portraitRect.width - 4, portraitRect.height - 4), mvp.Portrait);
                    GUI.color = prev;
                    ApprovedUi.Border(portraitRect, SettlementFade(FormationHudChrome.WarmGold, reveal), 1.5f);

                    var badge = new Rect(portraitRect.x - 1, portraitRect.y - 1, 34, 15);
                    Fill(badge, SettlementFade(FormationHudChrome.WarmGold, reveal));
                    SettlementText(badge, "MVP", 10, new Color32(18, 22, 34, 255), reveal, 700, TextAnchor.MiddleCenter);
                }

                var mvpUnit = Model.Units.FirstOrDefault(u => u.Enabled &&
                    (FormationUnitCatalog.Find(u.ArtId)?.CardId ?? "CARD_" + u.ArtId) == mvp.CardId);
                string stars = mvpUnit != null ? " " + new string('★', mvpUnit.Star) : "";
                float infoX = portraitRect.xMax + 12f;
                float infoW = mvpRect.xMax - infoX - 12f;
                SettlementText(new Rect(infoX, mvpRect.y + 30, infoW, 22), mvp.Name + stars, 16, SettlementInk, reveal, 700);

                float shownDamage = mvp.Damage * countT;
                float share = totalDamage > .01f ? Mathf.Clamp01(mvp.Damage / totalDamage) : 0f;
                SettlementText(new Rect(infoX, mvpRect.y + 52, 140, 26), $"{shownDamage:N0}", 21,
                    FormationHudChrome.WarmGoldLight, reveal, 700);
                SettlementText(new Rect(infoX + 114, mvpRect.y + 56, infoW - 114, 20), $"占比 {share:P0}", 12,
                    SettlementHealth, reveal, 650, TextAnchor.MiddleRight);

                // MVP damage share gauge
                var shareBar = new Rect(infoX, mvpRect.y + 82, infoW, 6);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(shareBar, SettlementFade(SettlementTrack, reveal));
                    Fill(new Rect(shareBar.x, shareBar.y, shareBar.width * share * countT, shareBar.height),
                        SettlementFade(FormationHudChrome.WarmGold, reveal));
                }
            }
            else
            {
                SettlementText(new Rect(mvpRect.x + 16, mvpRect.y + 42, mvpRect.width - 32, 36), "全线推进完成", 18,
                    FormationHudChrome.WarmGoldLight, reveal, 700);
            }

            // Bottom micro telemetry inside MVP card
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(mvpRect.x + 14, mvpRect.yMax - 27, mvpRect.width - 28, 1), SettlementFade(SettlementRule, reveal));
            SettlementText(new Rect(mvpRect.x + 14, mvpRect.yMax - 24, 175, 20),
                $"肃清守军 {defeated}/{Model.InitialDefenderCount}", 12, SettlementMuted, reveal, 500);
            SettlementText(new Rect(mvpRect.xMax - 150, mvpRect.yMax - 24, 136, 20),
                totalDeaths == 0 ? "◆ 零阵亡" : $"全队阵亡 {totalDeaths} 次", 12,
                totalDeaths == 0 ? SettlementEmerald : SettlementMuted, reveal, 650, TextAnchor.MiddleRight);

            // Right Card: Squad Vitality & Win Streak Status
            var lifeRect = new Rect(mvpRect.xMax + gap, cardY, lifeW, cardH);
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(lifeRect,
                    FormationHudChrome.RecessedWell("settle-life-well-win", 290, 128, 4f, 12f, 4f, 12f),
                    new Color(1f, 1f, 1f, reveal));
                Fill(new Rect(lifeRect.x + 1, lifeRect.y + 8, 3, lifeRect.height - 16), SettlementFade(SettlementEmerald, reveal));
            }

            float hpAfter = SettlementMotion(elapsed, .42f, .65f);
            float debit = SettlementMotion(elapsed, .59f, 1.01f);
            float health = Mathf.Lerp(result.SquadHPBefore, result.SquadHPAfter, debit);
            int damage = result.SquadHPBefore - result.SquadHPAfter;
            float statusFade = SettlementMotion(elapsed, .64f, 1.00f);

            SettlementText(new Rect(lifeRect.x + 14, lifeRect.y + 6, 110, 20), "队伍生命", 13, SettlementInk, reveal, 700);
            string hpTag = result.LastStandTriggered ? "名刀保命" : damage == 0 ? "无损通关" : $"生命 -{damage}";
            SettlementText(new Rect(lifeRect.xMax - 124, lifeRect.y + 6, 110, 20), hpTag, 12,
                damage > 0 || result.LastStandTriggered ? SettlementDebit : SettlementEmerald, statusFade, 700, TextAnchor.MiddleRight);

            SettlementText(new Rect(lifeRect.x + 14, lifeRect.y + 29, 112, 40), Mathf.RoundToInt(health).ToString(), 36,
                damage > 0 ? SettlementDebit : SettlementEmerald, Mathf.Max(reveal, hpAfter), 700);
            string hpSub = damage > 0 ? $"原 {result.SquadHPBefore} → {result.SquadHPAfter}" : "/ 100  防线完好";
            SettlementText(new Rect(lifeRect.x + 92, lifeRect.y + 42, lifeRect.width - 106, 22), hpSub, 12,
                SettlementMuted, reveal, 500);

            // Vitality gauge bar with tick marks
            var hpBar = new Rect(lifeRect.x + 14, lifeRect.y + 74, lifeRect.width - 28, 10);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(hpBar, SettlementFade(SettlementTrack, reveal));
                float fillW = hpBar.width * Mathf.Clamp01(health / 100f);
                if (fillW > 0f)
                    FormationHudChrome.DrawTinted(new Rect(hpBar.x, hpBar.y, fillW, hpBar.height),
                        SettlementVitalityFill(true), new Color(1f, 1f, 1f, reveal));
                if (damage > 0)
                {
                    float original = hpBar.width * Mathf.Clamp01(result.SquadHPBefore / 100f);
                    float mark = 1f - SettlementMotion(elapsed, 1.22f, 1.62f);
                    Fill(new Rect(hpBar.x + fillW, hpBar.y, original - fillW, hpBar.height), SettlementFade(SettlementDebit, mark));
                }
                for (int t = 1; t < 4; t++)
                    Fill(new Rect(hpBar.x + hpBar.width * (t * .25f), hpBar.y, 1, hpBar.height),
                        new Color(.04f, .06f, .10f, .55f * reveal));
            }

            // Bottom streak / boss badge inside vitality card
            var footerPill = new Rect(lifeRect.x + 14, lifeRect.yMax - 33, lifeRect.width - 28, 22);
            int winStreak = Shop?.WinStreak ?? 0;
            bool showStreak = winStreak >= 2 || result.Streak > 0;
            bool bossWin = Campaign.CurrentNode.Kind.Contains("首领");
            string footerText = bossWin ? "◆ 位面首领击破 · 突破奖励已结算"
                : showStreak ? $"◆ 当前 {Math.Max(winStreak, 2)} 连胜" + (result.Streak > 0 ? $"  ·  连胜加薪 +{result.Streak} 金" : "")
                : "◆ 防线稳固 · 准备下一节点";
            Color footerAccent = (bossWin || showStreak) ? (Color)FormationHudChrome.WarmGold : SettlementHealth;
            if (Event.current.type == EventType.Repaint)
            {
                Fill(footerPill, SettlementFade(new Color(footerAccent.r, footerAccent.g, footerAccent.b, .14f), statusFade));
                ApprovedUi.Border(footerPill, SettlementFade(footerAccent, statusFade * .55f));
            }
            SettlementText(footerPill, footerText, 12,
                (bossWin || showStreak) ? (Color)FormationHudChrome.WarmGoldLight : SettlementHealth,
                statusFade, 650, TextAnchor.MiddleCenter);
        }

        void DrawCampaignSettlementLife(FormationCampaignRun.BattleSettlement result, float x, float right, float y, float elapsed)
        {
            float before = SettlementMotion(elapsed, SettlementLifeAt, .46f);
            if (before <= 0) return;

            float width = right - x;
            var well = new Rect(x, y + 124f, width, 128f);
            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(well,
                    FormationHudChrome.RecessedWell("settle-life-well-loss", 672, 128, 4f, 12f, 4f, 12f),
                    new Color(1f, 1f, 1f, before));
                Fill(new Rect(well.x + 1, well.y + 8, 3, well.height - 16), SettlementFade(SettlementDebit, before));
            }

            float lx = well.x + 18f, lRight = well.xMax - 18f;
            int damage = result.SquadHPBefore - result.SquadHPAfter;
            SettlementText(new Rect(lx, well.y + 10, 220, 24), damage > 0 ? "队伍生命损失" : "队伍生命", 16, SettlementInk, before, 700);
            SettlementText(new Rect(lRight - 280, well.y + 10, 280, 24),
                $"用时 {Model.Clock:0.0}秒  ·  削减 {Model.EncounterProgress:P0}", 12, SettlementMuted, before, 500, TextAnchor.MiddleRight);

            SettlementText(new Rect(lx, well.y + 52, 76, 44), result.SquadHPBefore.ToString(), 36, SettlementMuted, before);
            float after = SettlementMotion(elapsed, .42f, .60f);
            float debit = SettlementMotion(elapsed, .59f, 1.01f);
            float status = SettlementMotion(elapsed, .67f, 1.03f);
            float health = Mathf.Lerp(result.SquadHPBefore, result.SquadHPAfter, debit);
            SettlementText(new Rect(lx + 76, well.y + 52, 52, 44), "→", 26, SettlementMuted, after, 600, TextAnchor.MiddleCenter);
            SettlementText(new Rect(lx + 130, well.y + 34 + 5 * (1 - after), 150, 68), Mathf.RoundToInt(health).ToString(),
                60, damage > 0 ? SettlementDebit : SettlementHealth, after, 700);

            float bar = lx + 292f, barW = lRight - bar;
            var trackRect = new Rect(bar, well.y + 54, barW, 12);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(trackRect, SettlementFade(SettlementTrack, before));
                float current = barW * Mathf.Clamp01(health / 100f);
                if (current > 0f)
                    FormationHudChrome.DrawTinted(new Rect(trackRect.x, trackRect.y, current, trackRect.height),
                        SettlementVitalityFill(false), new Color(1f, 1f, 1f, before));
                if (damage > 0)
                {
                    float original = barW * Mathf.Clamp01(result.SquadHPBefore / 100f);
                    float mark = 1 - SettlementMotion(elapsed, 1.22f, 1.62f);
                    Fill(new Rect(trackRect.x + current, trackRect.y, original - current, trackRect.height),
                        SettlementFade(SettlementDebit, mark));
                }
            }
            string caption = result.LastStandTriggered ? "名刀触发 · 保留 1 生命" :
                damage == 0 ? (result.Won ? "无损通关" : "本关免扣生命") : $"防线承伤 · 生命 -{damage}";
            var captionColor = result.LastStandTriggered || damage > 0 ? SettlementDebit : SettlementHealth;
            SettlementText(new Rect(bar, well.y + 74, barW, 26), caption, 16, captionColor, status, 650);
        }

        void DrawCampaignSettlementLedger(FormationCampaignRun.BattleSettlement result, float x, float right,
            float y, float elapsed)
        {
            float reveal = SettlementMotion(elapsed, SettlementLedgerAt, 2.26f);
            float width = right - x;
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(x, y + 262, width, 1), SettlementFade(SettlementRule, reveal));

            if (Event.current.type == EventType.Repaint)
                FormationHudChrome.DrawDiamond(new Vector2(x + 6, y + 281), 4f, SettlementFade(SettlementIncome, reveal));
            SettlementText(new Rect(x + 17, y + 269, 220, 26), "本关收益", 18, SettlementInk, reveal, 700);

            int totalGold = result.Gold + campaignSettlementBattleGold;
            if (totalGold != 0)
            {
                float totalAlpha = SettlementMotion(elapsed, 2.22f, 2.52f);
                var totalPill = new Rect(right - 164, y + 270, 164, 24);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(totalPill, SettlementFade(new Color(.24f, .19f, .07f, .92f), totalAlpha));
                    ApprovedUi.Border(totalPill, SettlementFade(FormationHudChrome.WarmGold, totalAlpha * .85f));
                }
                SettlementText(totalPill, totalGold > 0 ? $"实收金币 +{totalGold}" : $"实收金币 {totalGold}", 13,
                    FormationHudChrome.WarmGoldLight, totalAlpha, 700, TextAnchor.MiddleCenter);
            }

            const float cardGap = 15f;
            float cardW = (width - cardGap * 2f) / 3f;
            DrawCampaignIncomeCard(x, y + 300, cardW, "基础金币", "BASE GOLD", result.BaseGold,
                SettlementIncome, elapsed, 2.04f, "gold");
            DrawCampaignIncomeCard(x + cardW + cardGap, y + 300, cardW, "利息收益", "INTEREST", result.Interest,
                FormationHudChrome.WarmGoldLight, elapsed, 2.16f, "interest");
            DrawCampaignIncomeCard(x + (cardW + cardGap) * 2f, y + 300, cardW, "作战经验", "EXPERIENCE", result.Experience,
                SettlementHealth, elapsed, 2.28f, "xp");

            // Secondary reward & progression chips
            float details = SettlementMotion(elapsed, 2.34f, 2.62f);
            float chipX = x;
            float chipY = y + 392f;
            if (result.Streak > 0)
                chipX = DrawSettlementChip(chipX, chipY, right,
                    result.SpecialtyStreakBonus > 0 ? $"连胜 +{result.Streak}（专项 +{result.SpecialtyStreakBonus}）" : $"连胜 +{result.Streak}",
                    SettlementIncome, details);
            if (result.DebtPaid > 0)
                chipX = DrawSettlementChip(chipX, chipY, right, $"偿债 −{result.DebtPaid}", SettlementDebit, details);
            if (result.BonusGold > 0)
                chipX = DrawSettlementChip(chipX, chipY, right, $"额外金币 +{result.BonusGold}", SettlementIncome, details);
            if (campaignSettlementBattleGold > 0)
                chipX = DrawSettlementChip(chipX, chipY, right, $"战斗产金 +{campaignSettlementBattleGold}", SettlementIncome, details);
            if (result.Hope > 0)
            {
                string hopeLine = result.HopeMilestones.Length > 0
                    ? $"希望 +{result.Hope} · 里程碑 {string.Join("/", result.HopeMilestones)}"
                    : $"希望 +{result.Hope}";
                chipX = DrawSettlementChip(chipX, chipY, right, hopeLine,
                    result.HopeMilestones.Length > 0 ? SettlementIncome : SettlementHealth, details);
            }
            if (Campaign.LastRiftbeastGrowthAward > 0)
                chipX = DrawSettlementChip(chipX, chipY, right,
                    $"裂兽成长 +{Campaign.LastRiftbeastGrowthAward} 层（{Campaign.RiftbeastGrowthLayers}/12）",
                    new Color32(196, 146, 255, 255), details);
            if (Campaign.CurrentNode.Kind == "遭遇")
                chipX = DrawSettlementChip(chipX, chipY, right, $"守军削减 {Model.EncounterProgress:P1}", SettlementHealth, details);
            if (chipX <= x + 1f && result.Won)
            {
                int deaths = Model.Units.Sum(u => u.Deaths);
                string perf = deaths == 0 ? "◆ 完美突破 · 全员生还" : $"◆ 防线突破 · 用时 {Model.Clock:0.0}秒";
                DrawSettlementChip(chipX, chipY, right, perf, deaths == 0 ? SettlementEmerald : SettlementHealth, details);
            }

            if (!campaignSettlementHasLootRow)
                return;

            float loot = SettlementMotion(elapsed, 2.48f, 2.78f);
            if (Event.current.type == EventType.Repaint)
                Fill(new Rect(x, y + 428, width, 1), SettlementFade(SettlementRule, loot));
            SettlementText(new Rect(x, y + 436, 92, 34), "战利品", 16, SettlementInk, loot, 700);

            float lootX = x + 78f;
            float lootY = y + 436f;
            foreach (string color in SettlementBallColors)
            {
                int count = result.Drops.Count(drop => drop.Color == color);
                if (count == 0) continue;
                Color rarityColor = color switch
                {
                    "彩" => new Color32(236, 134, 255, 255),
                    "金" => FormationHudChrome.WarmGold,
                    "蓝" => FormationHudChrome.TechCyan,
                    _ => new Color32(204, 214, 228, 255)
                };
                var lootChip = new Rect(lootX, lootY, 108, 34);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(lootChip, SettlementFade(new Color(rarityColor.r * .22f, rarityColor.g * .22f, rarityColor.b * .26f, .92f), loot));
                    ApprovedUi.Border(lootChip, SettlementFade(rarityColor, loot * .78f));
                }
                var art = SupplyOrbArt(color);
                if (art != null && Event.current.type == EventType.Repaint)
                {
                    var old = GUI.color;
                    GUI.color = SettlementFade(old, loot);
                    GUI.DrawTexture(new Rect(lootChip.x + 7, lootChip.y + 4, 26, 26), art, ScaleMode.ScaleToFit, true);
                    GUI.color = old;
                }
                SettlementText(new Rect(lootChip.x + 37, lootChip.y, lootChip.width - 42, lootChip.height),
                    $"{color}球 ×{count}", 14, SettlementInk, loot, 650);
                lootX += lootChip.width + 10f;
            }

            int components = result.Drops.Count(drop => drop.Component != null);
            if (components > 0)
            {
                var compChip = new Rect(lootX, lootY, 96, 34);
                if (Event.current.type == EventType.Repaint)
                {
                    Fill(compChip, SettlementFade(new Color(.12f, .19f, .30f, .92f), loot));
                    ApprovedUi.Border(compChip, SettlementFade(FormationHudChrome.WarmGold, loot * .72f));
                }
                SettlementText(compChip, $"散件 ×{components}", 14, FormationHudChrome.WarmGoldLight, loot, 650, TextAnchor.MiddleCenter);
            }
        }

        static void DrawCampaignIncomeCard(float x, float y, float width, string title, string subtitle,
            int value, Color accent, float elapsed, float start, string key)
        {
            float alpha = SettlementMotion(elapsed, start, start + .25f);
            if (alpha <= .001f) return;
            float rise = 8f * (1f - alpha);
            var card = new Rect(x, y + rise, width, 82f);

            if (Event.current.type == EventType.Repaint)
            {
                FormationHudChrome.DrawTinted(card,
                    FormationHudChrome.RecessedWell("settle-income-" + key, 214, 82, 4f, 10f, 4f, 10f),
                    new Color(1f, 1f, 1f, alpha));
                Fill(new Rect(card.x + 1, card.y + 1, card.width - 2, 2.5f), SettlementFade(accent, alpha * .88f));
                FormationHudChrome.DrawDiamond(new Vector2(card.x + 16, card.y + 20), 4f, SettlementFade(accent, alpha));
            }

            SettlementText(new Rect(card.x + 26, card.y + 9, width - 38, 22), title, 14, SettlementInk, alpha, 650);
            SettlementText(new Rect(card.x + 14, card.y + 54, 90, 18), subtitle, 10, SettlementMuted, alpha * .75f, 600);

            float countT = SettlementMotion(elapsed, start + .04f, start + .46f);
            int shown = Mathf.RoundToInt(value * countT);
            string formatted = shown > 0 ? $"+{shown}" : shown.ToString();
            SettlementText(new Rect(card.x + 14, card.y + 30, width - 28, 44), formatted, 36,
                value > 0 ? accent : SettlementMuted, alpha, 700, TextAnchor.MiddleRight);
        }

        static float DrawSettlementChip(float x, float y, float right, string text, Color accent, float alpha)
        {
            if (alpha <= .001f || string.IsNullOrEmpty(text)) return x;
            var style = SettlementCachedStyle(12, SettlementFade(accent, alpha), 650, TextAnchor.MiddleCenter);
            float chipW = Mathf.Clamp(style.CalcSize(new GUIContent(text)).x + 18f, 64f, right - x);
            if (x + chipW > right + 1f) return x;
            var rect = new Rect(x, y, chipW, 24f);
            if (Event.current.type == EventType.Repaint)
            {
                Fill(rect, SettlementFade(new Color(accent.r * .16f, accent.g * .16f, accent.b * .20f, .88f), alpha));
                ApprovedUi.Border(rect, SettlementFade(accent, alpha * .55f));
            }
            SettlementText(rect, text, 12, accent, alpha, 650, TextAnchor.MiddleCenter);
            return x + chipW + 8f;
        }

        void DrawCampaignSettlementAction(bool won, float elapsed)
        {
            float alpha = SettlementMotion(elapsed, 2.75f, SettlementActionsAt);
            if (alpha <= 0) return;
            var panel = CampaignSettlementPanelRect;
            var rect = CampaignSettlementContinueRect;
            string next = Campaign.HasBlockingChoice ? "请先完成选择" : Campaign.Finished ? "全局结算" : "下一关";
            bool wasEnabled = GUI.enabled;
            bool available = wasEnabled && CampaignSettlementActionsVisible && !Campaign.HasBlockingChoice && openingGroundBall == null;
            TrackFormationUiHover("settlement-continue", rect, available);
            bool hover = available && rect.Contains(Event.current.mousePosition);

            string footerHint = Campaign.HasBlockingChoice
                ? "请先完成当前弹出的抉择面板"
                : Campaign.Finished ? "本局征程已完结，查看完整评级与解锁进度"
                : won ? "战利品与收益已入账，继续推进下一节点" : "可继续下一节点并重新整备阵容";
            bool reviewAvailable = BattleReviewAvailable;
            if (reviewAvailable) DrawBattleReviewToggle(available);
            if (reviewAvailable && !won && !Campaign.HasBlockingChoice && !Campaign.Finished &&
                Model.Phase == FormationPhase.Lost)
                footerHint = BattleLossDetail(Model);
            SettlementText(new Rect(panel.x + 32, rect.y, rect.x - panel.x - (reviewAvailable ? 192 : 48), rect.height),
                battleReviewOpen ? "移到角色行查看装备实效，仅统计上阵本体" : footerHint,
                12, SettlementMuted, alpha * .92f);

            if (Event.current.type == EventType.Repaint)
            {
                var face = FormationHudChrome.CtaFace("settlement-next-cta", 384, 88, 6f, 12f, 6f, 12f);
                Color bg;
                if (!available)
                    bg = new Color(.14f, .18f, .28f, .82f);
                else if (won)
                    bg = hover ? new Color32(236, 186, 86, 255) : new Color32(204, 152, 58, 255);
                else
                    bg = hover ? (Color)FormationHudChrome.CrimsonHoverTop : FormationHudChrome.CrimsonTop;

                var drawRect = hover ? new Rect(rect.x, rect.y - 1f, rect.width, rect.height) : rect;
                FormationHudChrome.DrawTinted(drawRect, face, SettlementFade(bg, alpha));
                ApprovedUi.Border(drawRect, SettlementFade(available ? (Color)FormationHudChrome.WarmGoldLight : SettlementEdge, alpha), hover ? 1.8f : 1.2f);
            }

            Color foreground = !available ? SettlementMuted : won ? new Color32(20, 24, 34, 255) : (Color)FormationHudChrome.IvoryText;
            var labelRect = hover ? new Rect(rect.x + 16, rect.y - 1f, rect.width - 36, rect.height) : new Rect(rect.x + 16, rect.y, rect.width - 36, rect.height);
            SettlementText(labelRect, next, 17, foreground, alpha, 700, TextAnchor.MiddleCenter);
            SettlementText(new Rect(rect.xMax - 28, labelRect.y, 18, rect.height), "›", 22,
                !available ? foreground : won ? new Color32(36, 28, 14, 255) : (Color)FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.MiddleCenter);

            GUI.enabled = available;
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            GUI.enabled = wasEnabled;
            if (!pressed) return;
            PlayFormationUiSound(FormationUiSound.Click);
            if (Campaign.Finished) campaignResultSummaryOpen = true;
            else ContinueCampaign();
        }
    }
}
