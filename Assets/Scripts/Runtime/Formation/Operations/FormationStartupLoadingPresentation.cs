using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float FormationLoadingFadeSeconds = .42f;
        const float FormationLoadingTipInterval = 4.6f;

        static readonly string[] StartupLoadingTips =
        {
            "战前可按 V 切换右侧侦察视角，查看守军站位与高台射程，针对性调整我方部署。",
            "每持有 10 枚金币，每关结算可获 1 点利息（常规上限 5 点）；保持连胜还可获得额外金币。",
            "两件基础散件可合成进阶装备，同名进阶装备可重复穿戴并叠加属性与特效。",
            "点击左侧羁绊徽章可查阅完整成员与档位详情，佩戴转职徽章同样计入羁绊人数。",
            "开战 20 秒后顶栏将解锁「跳过战斗」，用于快速完成当前战局结算。",
            "全清右侧守军后，至少一名存活我方单位实际进入蓝门即可取得胜利。",
            "部署阶段可将棋子拖入备战席或右侧出售区调整编队，右键或点击棋子查看属性详情。"
        };

        static readonly Dictionary<(int, Color32, int, TextAnchor, bool), GUIStyle> StartupLoadingStyles = new();

        float startupLoadingProgress;
        float startupLoadingDisplayedProgress;
        float startupLoadingFadeRemaining;
        float startupLoadingStartedAt = -1f;
        string startupLoadingPhaseTag = "战场部署";
        string startupLoadingDetail = "正在初始化作战环境…";
        string startupLoadingSubMetric = "准备中";
        int startupLoadingTipSeed;

        internal float StartupLoadingProgress => startupLoadingProgress;
        internal float StartupLoadingDisplayedProgress => startupLoadingDisplayedProgress;
        internal float StartupLoadingFadeAlpha => startupLoadingFadeRemaining <= 0f
            ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(startupLoadingFadeRemaining / FormationLoadingFadeSeconds));
        internal string StartupLoadingPhaseTag => startupLoadingPhaseTag;
        internal string StartupLoadingDetail => startupLoadingDetail;

        internal static string ResolveFormationArtDisplayName(string id)
        {
            if (string.IsNullOrEmpty(id)) return "作战单位";
            if (id.StartsWith("D", StringComparison.Ordinal))
                return FormationCampaignRules.DefenderByArtId(id)?.Name ?? "防线守军";
            return FormationUnitCatalog.Find(id)?.Name ?? "作战单位";
        }

        internal static string BoardTerrainFlavor(FormationBattleMaps.Board board) => board switch
        {
            FormationBattleMaps.Board.Canyon => "层状砂岩峡谷与木栈通道，中路狭窄水域分隔高低地势。",
            FormationBattleMaps.Board.Street => "叙拉古石灰岩街巷与错落廊庭，多条窄道交错纵深。",
            FormationBattleMaps.Board.Hall => "金饰铅框蓝窗回廊，宽阔石阶便于中轴推进与包抄。",
            FormationBattleMaps.Board.Ice => "蓝冰棱柱环绕的高寒谷地，视野开阔而防线凛冽。",
            FormationBattleMaps.Board.ElevatedInterchange => "都市暮色下的高架换乘平台，双侧设施林立。",
            FormationBattleMaps.Board.Saltworks => "弧形阶梯盐蚀矿坑，岩台起伏且外缘风化粗砺。",
            FormationBattleMaps.Board.BasaltHeatExchange => "玄岩六棱岩壁与铆接铜管构筑的热能中枢。",
            FormationBattleMaps.Board.StormSubstation => "雨幕笼罩的湿滑变电平台，翅片设备纵横排布。",
            FormationBattleMaps.Board.SubterraneanArchive => "红砖券廊与铁卷帘门环伺的地下装货档案库。",
            FormationBattleMaps.Board.NightFreight => "酒红瓦楞棚与夜轨高杆灯映照下的夜间货运站台。",
            _ => "战术棋盘部署区域，准备展开地形与守军防线。"
        };

        void BeginFormationStartupLoading()
        {
            startupLoadingStartedAt = Time.unscaledTime;
            startupLoadingProgress = .04f;
            startupLoadingDisplayedProgress = .04f;
            startupLoadingFadeRemaining = 0f;
            startupLoadingTipSeed = Mathf.Abs(seed) % StartupLoadingTips.Length;
            SetFormationStartupLoading(.04f, "战场部署", "正在载入战术棋盘与场景…", "地形场景准备中");
        }

        void SetFormationStartupLoading(float progress, string phaseTag, string detail, string subMetric = null)
        {
            startupLoadingProgress = Mathf.Clamp01(Mathf.Max(startupLoadingProgress, progress));
            if (!string.IsNullOrEmpty(phaseTag)) startupLoadingPhaseTag = phaseTag;
            if (!string.IsNullOrEmpty(detail))
            {
                startupLoadingDetail = detail;
                loading = detail;
            }
            if (subMetric != null) startupLoadingSubMetric = subMetric;
        }

        void CompleteFormationStartupLoading()
        {
            startupLoadingProgress = 1f;
            startupLoadingDisplayedProgress = 1f;
            startupLoadingPhaseTag = "整备就绪";
            startupLoadingDetail = "战场部署完成，正在展开棋盘…";
            loading = startupLoadingDetail;
            startupLoadingSubMetric = "全十图场景与作战单位已就绪";
            startupLoadingFadeRemaining = Application.isBatchMode ? 0f : FormationLoadingFadeSeconds;
        }

        void TickFormationStartupLoading(float unscaledDeltaTime)
        {
            float dt = Mathf.Clamp(unscaledDeltaTime, 0f, .05f);
            if (!Ready)
            {
                float target = Mathf.Clamp01(startupLoadingProgress);
                float floor = Mathf.Max(startupLoadingDisplayedProgress, target * .88f);
                startupLoadingDisplayedProgress = Mathf.MoveTowards(
                    floor, target, Mathf.Max(.9f, (target - floor) * 8f) * dt);
                return;
            }

            if (startupLoadingFadeRemaining > 0f)
                startupLoadingFadeRemaining = Mathf.Max(0f, startupLoadingFadeRemaining - dt);
        }

        static GUIStyle StartupLoadingStyle(int size, Color color, int weight = 400,
            TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            var key = (size, (Color32)color, weight, align, wrap);
            if (!StartupLoadingStyles.TryGetValue(key, out var style))
            {
                style = ApprovedUi.Text(null, size, align, color, weight);
                style.wordWrap = wrap;
                style.clipping = TextClipping.Clip;
                StartupLoadingStyles[key] = style;
            }
            return style;
        }

        static void StartupLoadingText(Rect rect, string text, int size, Color color, float alpha,
            int weight = 400, TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text) || alpha <= 0.001f) return;
            var tinted = new Color(color.r, color.g, color.b, color.a * alpha);
            if (size >= 22 && !wrap)
            {
                var prev = GUI.color;
                GUI.color = new Color(prev.r, prev.g, prev.b, prev.a * alpha);
                FormationPrint.Text(rect, text, size, color, weight >= 600, align);
                GUI.color = prev;
                return;
            }
            GUI.Label(rect, text, StartupLoadingStyle(size, tinted, weight, align, wrap));
        }

        static Texture2D StartupLoadingBackdropWash() =>
            FormationHudChrome.BuildTexture("startup-loading-wash-v1", 320, 180, (x, y) =>
            {
                float u = (x + .5f) / 320f;
                float v = (y + .5f) / 180f;
                // Keep upper-right cover artwork softly visible while anchoring lower-left console in deep navy-obsidian.
                float dx = (u - .68f) * 1.15f;
                float dy = (v - .32f) * 1.35f;
                float radial = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy));
                float bottomWeight = Mathf.SmoothStep(.44f, .92f, v);
                float leftWeight = Mathf.SmoothStep(.62f, .06f, u) * .48f;
                float alpha = Mathf.Clamp01(.36f + radial * .42f + bottomWeight * .42f + leftWeight);

                Color deep = new Color(.045f, .062f, .105f, 1f);
                Color slate = new Color(.078f, .102f, .160f, 1f);
                Color c = Color.Lerp(slate, deep, Mathf.Clamp01(v * .65f + radial * .35f));

                // Subtle blueprint diagonal weave
                int diag = (x + y) % 18;
                if (diag == 0) c = Color.Lerp(c, new Color(.45f, .62f, .86f, 1f), .045f);
                c.a = Mathf.Clamp(alpha, .38f, .95f);
                return c;
            });

        static Texture2D StartupLoadingProgressFill() =>
            FormationHudChrome.BuildTexture("startup-loading-bar-fill", 256, 16, (x, y) =>
            {
                float u = (x + .5f) / 256f;
                float v = (y + .5f) / 16f;
                Color baseCol = u < .68f
                    ? Color.Lerp(new Color32(198, 145, 58, 255), FormationHudChrome.WarmGold, u / .68f)
                    : Color.Lerp(FormationHudChrome.WarmGold, FormationHudChrome.TechCyan, (u - .68f) / .32f);
                float highlight = Mathf.Clamp01(1f - Mathf.Abs(v - .28f) * 2.8f) * .28f;
                baseCol = Color.Lerp(baseCol, Color.white, highlight);
                if (v > .76f) baseCol = Color.Lerp(baseCol, new Color(.08f, .11f, .18f), (v - .76f) / .24f * .35f);
                baseCol.a = 1f;
                return baseCol;
            });

        static Texture2D StartupLoadingSweepGlow() =>
            FormationHudChrome.BuildTexture("startup-loading-sweep", 96, 16, (x, y) =>
            {
                float u = (x + .5f) / 96f;
                float bell = Mathf.Exp(-Mathf.Pow((u - .5f) * 3.8f, 2f));
                return new Color(1f, .96f, .84f, bell * .68f);
            });

        void DrawFormationStartupLoading(float alpha)
        {
            if (Event.current.type != EventType.Repaint || alpha <= .001f) return;

            float now = Time.unscaledTime;
            if (startupLoadingStartedAt < 0f) startupLoadingStartedAt = now;
            float elapsed = Mathf.Max(0f, now - startupLoadingStartedAt);
            float progress = Mathf.Clamp01(Mathf.Max(startupLoadingDisplayedProgress, Ready ? 1f : startupLoadingProgress * .92f));

            var prevColor = GUI.color;
            try
            {
                // 1. Full-bleed darkened cover artwork with gentle Ken Burns drift
                Fill(BattleRect, new Color(.04f, .055f, .095f, alpha));
                var cover = FormationPrint.Asset("cover");
                if (cover != null)
                {
                    float drift = Mathf.Sin(elapsed * .22f) * .5f + .5f;
                    float zoom = 1.03f + drift * .035f;
                    float w = 1280f * zoom;
                    float h = 720f * zoom;
                    float ox = (1280f - w) * (.5f + (drift - .5f) * .28f);
                    float oy = (720f - h) * .48f;
                    GUI.color = new Color(.94f, .90f, .84f, alpha * .92f);
                    GUI.DrawTexture(new Rect(ox, oy, w, h), cover, ScaleMode.ScaleAndCrop, true);
                    GUI.color = prevColor;
                }
                FormationHudChrome.DrawTinted(BattleRect, StartupLoadingBackdropWash(), new Color(1f, 1f, 1f, alpha));

                // 2. Perimeter tactical frame & corner brackets
                var frame = new Rect(28, 24, 1224, 672);
                var frameRule = new Color(.69f, .58f, .38f, .34f * alpha);
                ApprovedUi.Border(frame, frameRule, 1f);
                DrawLoadingCornerBrackets(frame, 18f, 2.2f, new Color(FormationHudChrome.WarmGold.r / 255f,
                    FormationHudChrome.WarmGold.g / 255f, FormationHudChrome.WarmGold.b / 255f, .92f * alpha));

                // 3. Top operational header & ruler rail
                var deployTag = new Rect(56, 42, 134, 24);
                FormationHudChrome.DrawTinted(deployTag, FormationHudChrome.Pill("loading-deploy-pill", 268, 48, 5f),
                    new Color(FormationHudChrome.CrimsonTop.r / 255f, FormationHudChrome.CrimsonTop.g / 255f,
                        FormationHudChrome.CrimsonTop.b / 255f, .96f * alpha));
                StartupLoadingText(deployTag, "部署准备 · DEPLOY", 11, FormationHudChrome.IvoryText, alpha, 700, TextAnchor.MiddleCenter);

                if (Campaign?.RankedDifficulty == true)
                {
                    var diffTag = new Rect(deployTag.xMax + 10, 42, 88, 24);
                    FormationHudChrome.DrawTinted(diffTag, FormationHudChrome.Pill("loading-diff-pill", 176, 48, 5f),
                        new Color(.12f, .19f, .31f, .94f * alpha));
                    ApprovedUi.Border(diffTag, new Color(FormationHudChrome.WarmGold.r / 255f,
                        FormationHudChrome.WarmGold.g / 255f, FormationHudChrome.WarmGold.b / 255f, .72f * alpha));
                    StartupLoadingText(diffTag, $"难度 {Campaign.Difficulty:00}", 12, FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.MiddleCenter);
                }

                StartupLoadingText(new Rect(56, 72, 420, 44), "昨日圆车", 34, FormationHudChrome.WarmGoldLight, alpha, 700);
                StartupLoadingText(new Rect(216, 86, 320, 22), "Y E S T E R D A Y   C O N V O Y", 12,
                    FormationHudChrome.MutedText, alpha * .90f, 600);

                // Top-right operational status
                StartupLoadingText(new Rect(860, 44, 364, 22), "三个位面 · 棋盘战术推演", 13,
                    FormationHudChrome.MutedText, alpha * .88f, 600, TextAnchor.MiddleRight);
                StartupLoadingText(new Rect(860, 66, 364, 20), "FORMATION BATTLE SYSTEM", 11,
                    FormationHudChrome.DimText, alpha * .85f, 600, TextAnchor.MiddleRight);

                // Tactical scale ruler under top header
                float rulerY = 128f;
                Fill(new Rect(56, rulerY, 1168, 1), new Color(.56f, .64f, .78f, .28f * alpha));
                Fill(new Rect(56, rulerY, 1168f * progress, 2), new Color(FormationHudChrome.WarmGold.r / 255f,
                    FormationHudChrome.WarmGold.g / 255f, FormationHudChrome.WarmGold.b / 255f, .88f * alpha));
                for (int tick = 0; tick <= 48; tick++)
                {
                    float tx = 56f + tick * (1168f / 48f);
                    float th = tick % 6 == 0 ? 7f : 3.5f;
                    Fill(new Rect(tx, rulerY - th, 1f, th), new Color(.65f, .72f, .84f, (tick % 6 == 0 ? .42f : .22f) * alpha));
                }

                // 4. Destination Map Preview Dossier Card (center-left)
                DrawStartupLoadingMapCard(alpha);

                // 5. Bottom Panoramic Loading Console (tip + granular progress rail)
                DrawStartupLoadingBottomConsole(alpha, elapsed, progress);
            }
            finally
            {
                GUI.color = prevColor;
            }
        }

        void DrawStartupLoadingMapCard(float alpha)
        {
            var board = Session?.Run?.CurrentBoard ?? FormationBattleMaps.Board.Canyon;
            string boardName = FormationBattleMaps.DisplayName(board);
            string flavor = BoardTerrainFlavor(board);
            string nodeLabel = Session?.Run != null
                ? $"{Session.Run.CurrentNode.Id} · {Session.Run.CurrentNode.Kind}"
                : "战术棋盘 · 常规演练";

            var card = new Rect(56, 174, 548, 226);
            Fill(new Rect(card.x + 4, card.y + 7, card.width, card.height), new Color(.01f, .02f, .05f, .52f * alpha));
            FormationHudChrome.DrawTinted(card,
                FormationHudChrome.NavyConsoleBezel("loading-map-card", 548, 226, 6f, 18f, 6f, 18f),
                new Color(1f, 1f, 1f, .96f * alpha));
            Fill(new Rect(card.x + 2, card.y + 12, 3, card.height - 24),
                new Color(FormationHudChrome.WarmGold.r / 255f, FormationHudChrome.WarmGold.g / 255f,
                    FormationHudChrome.WarmGold.b / 255f, .90f * alpha));

            // Board thumbnail viewport from existing board-index atlas
            var thumbFrame = new Rect(card.x + 20, card.y + 22, 224, 134);
            FormationHudChrome.DrawTinted(thumbFrame,
                FormationHudChrome.RecessedWell("loading-thumb-well", 224, 134, 4f, 10f, 4f, 10f),
                new Color(1f, 1f, 1f, alpha));
            var thumbnails = FormationPrint.Asset("board-index");
            if (thumbnails != null && (int)board < 10)
            {
                int index = (int)board;
                var uv = new Rect(index % 2 * .5f, (4 - index / 2) * .2f, .5f, .2f);
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha * .96f);
                GUI.DrawTextureWithTexCoords(new Rect(thumbFrame.x + 4, thumbFrame.y + 4, thumbFrame.width - 8, thumbFrame.height - 8),
                    thumbnails, uv);
                GUI.color = prev;
            }
            ApprovedUi.Border(new Rect(thumbFrame.x + 3, thumbFrame.y + 3, thumbFrame.width - 6, thumbFrame.height - 6),
                new Color(FormationHudChrome.MutedGold.r / 255f, FormationHudChrome.MutedGold.g / 255f,
                    FormationHudChrome.MutedGold.b / 255f, .65f * alpha));

            var thumbBadge = new Rect(thumbFrame.x + 10, thumbFrame.y + 10, 74, 20);
            Fill(thumbBadge, new Color(.05f, .08f, .14f, .86f * alpha));
            ApprovedUi.Border(thumbBadge, new Color(FormationHudChrome.WarmGold.r / 255f,
                FormationHudChrome.WarmGold.g / 255f, FormationHudChrome.WarmGold.b / 255f, .65f * alpha));
            StartupLoadingText(thumbBadge, "首战地形", 11, FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.MiddleCenter);

            // Watermark seal in lower-right of card
            var seal = FormationPrint.Asset("battle-order-seal");
            if (seal != null)
            {
                var prev = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, .20f * alpha);
                var matrix = GUI.matrix;
                var sealRect = new Rect(card.xMax - 86, card.yMax - 84, 70, 70);
                GUIUtility.RotateAroundPivot(-10f, sealRect.center);
                GUI.DrawTexture(sealRect, seal, ScaleMode.ScaleToFit, true);
                GUI.matrix = matrix;
                GUI.color = prev;
            }

            float infoX = thumbFrame.xMax + 20f;
            float infoW = card.xMax - infoX - 20f;
            StartupLoadingText(new Rect(infoX, card.y + 22, infoW, 20), "DESTINATION SECTOR", 10,
                FormationHudChrome.TechCyan, alpha * .86f, 700);
            StartupLoadingText(new Rect(infoX, card.y + 42, infoW, 38), boardName, 26,
                FormationHudChrome.IvoryText, alpha, 700);
            Fill(new Rect(infoX, card.y + 85, infoW - 24f, 1f), new Color(.55f, .66f, .82f, .28f * alpha));
            StartupLoadingText(new Rect(infoX, card.y + 94, infoW, 64), flavor, 13,
                FormationHudChrome.MutedText, alpha * .95f, 400, TextAnchor.UpperLeft, wrap: true);

            // Bottom telemetry strip inside card
            Fill(new Rect(card.x + 20, card.yMax - 48, card.width - 40, 1), new Color(.45f, .56f, .74f, .24f * alpha));
            FormationHudChrome.DrawDiamond(new Vector2(card.x + 28, card.yMax - 25), 4f,
                new Color(FormationHudChrome.WarmGold.r / 255f, FormationHudChrome.WarmGold.g / 255f,
                    FormationHudChrome.WarmGold.b / 255f, alpha));
            StartupLoadingText(new Rect(card.x + 40, card.yMax - 37, 250, 24), nodeLabel, 13,
                FormationHudChrome.WarmGoldLight, alpha, 650);
            StartupLoadingText(new Rect(card.x + 280, card.yMax - 37, card.width - 300, 24), "22×8 棋盘 · 自由布阵", 12,
                FormationHudChrome.MutedText, alpha * .88f, 500, TextAnchor.MiddleRight);
        }

        void DrawStartupLoadingBottomConsole(float alpha, float elapsed, float progress)
        {
            var console = new Rect(56, 468, 1168, 198);
            Fill(new Rect(console.x + 4, console.y + 7, console.width, console.height), new Color(.01f, .02f, .05f, .55f * alpha));
            FormationHudChrome.DrawTinted(console,
                FormationHudChrome.NavyConsoleBezel("loading-bottom-console", 584, 198, 6f, 18f, 6f, 18f),
                new Color(1f, 1f, 1f, .96f * alpha));

            // Tactical tip strip
            var tipWell = new Rect(console.x + 24, console.y + 20, console.width - 48, 52);
            FormationHudChrome.DrawTinted(tipWell,
                FormationHudChrome.RecessedWell("loading-tip-well", 560, 52, 4f, 10f, 4f, 10f),
                new Color(1f, 1f, 1f, alpha));
            FormationHudChrome.DrawDiamond(new Vector2(tipWell.x + 20, tipWell.center.y), 4.5f,
                new Color(FormationHudChrome.WarmGold.r / 255f, FormationHudChrome.WarmGold.g / 255f,
                    FormationHudChrome.WarmGold.b / 255f, alpha));
            StartupLoadingText(new Rect(tipWell.x + 34, tipWell.y, 76, tipWell.height), "战术备忘", 13,
                FormationHudChrome.WarmGold, alpha, 700);
            Fill(new Rect(tipWell.x + 114, tipWell.y + 13, 1, tipWell.height - 26),
                new Color(.45f, .56f, .74f, .32f * alpha));

            int tipIndex = (startupLoadingTipSeed + Mathf.FloorToInt(elapsed / FormationLoadingTipInterval)) % StartupLoadingTips.Length;
            float tipPhase = (elapsed % FormationLoadingTipInterval) / FormationLoadingTipInterval;
            float tipAlpha = alpha * Mathf.Clamp01(Mathf.Min(tipPhase / .08f, (1f - tipPhase) / .08f));
            if (tipAlpha < .15f * alpha) tipAlpha = alpha; // keep crisp on static frames
            StartupLoadingText(new Rect(tipWell.x + 130, tipWell.y + 4, tipWell.width - 146, tipWell.height - 8),
                StartupLoadingTips[tipIndex], 14, FormationHudChrome.IvoryText, tipAlpha, 500);

            // Live phase status + rotating geometric spinner
            float statusY = console.y + 88f;
            DrawLoadingSpinner(new Vector2(console.x + 36, statusY + 15), 9f, elapsed, alpha);

            var phasePill = new Rect(console.x + 58, statusY + 3, 86, 24);
            FormationHudChrome.DrawTinted(phasePill, FormationHudChrome.Pill("loading-phase-pill", 172, 48, 5f),
                new Color(.11f, .24f, .39f, .95f * alpha));
            ApprovedUi.Border(phasePill, new Color(FormationHudChrome.TechCyan.r / 255f,
                FormationHudChrome.TechCyan.g / 255f, FormationHudChrome.TechCyan.b / 255f, .62f * alpha));
            StartupLoadingText(phasePill, startupLoadingPhaseTag, 12, FormationHudChrome.TechCyan, alpha, 700, TextAnchor.MiddleCenter);

            StartupLoadingText(new Rect(phasePill.xMax + 14, statusY, 760, 30), startupLoadingDetail, 16,
                FormationHudChrome.IvoryText, alpha, 600);

            int percent = Mathf.Clamp(Mathf.RoundToInt(progress * 100f), 0, 100);
            StartupLoadingText(new Rect(console.xMax - 180, statusY - 6, 156, 38), $"{percent}%", 30,
                FormationHudChrome.WarmGoldLight, alpha, 700, TextAnchor.MiddleRight);

            // Granular recessed progress rail
            var track = new Rect(console.x + 24, console.y + 130, console.width - 48, 16);
            FormationHudChrome.DrawTinted(track,
                FormationHudChrome.RecessedWell("loading-progress-track", 560, 16, 3f, 6f, 3f, 6f),
                new Color(1f, 1f, 1f, alpha));
            float fillWidth = Mathf.Max(progress > 0f ? 6f : 0f, (track.width - 4f) * progress);
            if (fillWidth > 0f)
            {
                var fillRect = new Rect(track.x + 2f, track.y + 2f, fillWidth, track.height - 4f);
                FormationHudChrome.DrawTinted(fillRect, StartupLoadingProgressFill(), new Color(1f, 1f, 1f, alpha));

                // Animated luminous sweep clipped inside filled bar
                float sweepCycle = Mathf.Repeat(elapsed * .95f, 1.35f) - .2f;
                float sweepCenter = fillRect.x + fillWidth * sweepCycle;
                float sweepW = Mathf.Min(110f, fillWidth);
                float sx0 = Mathf.Max(fillRect.x, sweepCenter - sweepW * .5f);
                float sx1 = Mathf.Min(fillRect.xMax, sweepCenter + sweepW * .5f);
                if (sx1 > sx0 + 2f)
                    FormationHudChrome.DrawTinted(new Rect(sx0, fillRect.y, sx1 - sx0, fillRect.height),
                        StartupLoadingSweepGlow(), new Color(1f, 1f, 1f, alpha));

                // Bright leading edge spark
                Fill(new Rect(fillRect.xMax - 3f, fillRect.y - 1f, 3f, fillRect.height + 2f),
                    new Color(1f, .98f, .88f, .92f * alpha));
            }

            // Subtle segment dividers across track
            for (int seg = 1; seg < 10; seg++)
            {
                float sx = track.x + track.width * (seg / 10f);
                Fill(new Rect(sx, track.y + 2, 1, track.height - 4), new Color(.03f, .05f, .10f, .55f * alpha));
            }

            // Bottom micro-telemetry row
            StartupLoadingText(new Rect(console.x + 26, console.y + 156, 680, 22), startupLoadingSubMetric, 12,
                FormationHudChrome.MutedText, alpha * .90f);
            StartupLoadingText(new Rect(console.xMax - 340, console.y + 156, 316, 22),
                "TACTICAL CONVOY ENGINE  ·  DIRECT3D", 11, FormationHudChrome.DimText, alpha * .85f, 600, TextAnchor.MiddleRight);
        }

        static void DrawLoadingCornerBrackets(Rect r, float arm, float thick, Color color)
        {
            Fill(new Rect(r.x, r.y, arm, thick), color);
            Fill(new Rect(r.x, r.y, thick, arm), color);
            Fill(new Rect(r.xMax - arm, r.y, arm, thick), color);
            Fill(new Rect(r.xMax - thick, r.y, thick, arm), color);
            Fill(new Rect(r.x, r.yMax - thick, arm, thick), color);
            Fill(new Rect(r.x, r.yMax - arm, thick, arm), color);
            Fill(new Rect(r.xMax - arm, r.yMax - thick, arm, thick), color);
            Fill(new Rect(r.xMax - thick, r.yMax - arm, thick, arm), color);
        }

        static Texture2D StartupLoadingSpinnerRing() =>
            FormationHudChrome.BuildTexture("startup-loading-spinner-v1", 40, 40, (x, y) =>
            {
                float px = (x + .5f) / 20f - 1f;
                float py = (y + .5f) / 20f - 1f;
                float d = (Mathf.Abs(px) + Mathf.Abs(py) - .80f) * 14f;
                float outer = Mathf.Clamp01(.5f - d);
                float inner = Mathf.Clamp01(.5f - (d + 2.6f));
                float ring = Mathf.Clamp01(outer - inner);
                // Brighten two opposite corners for clear rotation cue
                float accent = Mathf.Clamp01(1f - Mathf.Abs(px - py) * 1.4f) * .45f;
                Color c = Color.Lerp(FormationHudChrome.WarmGold, FormationHudChrome.WarmGoldLight, accent);
                c.a = ring;
                return c;
            });

        static void DrawLoadingSpinner(Vector2 center, float radius, float elapsed, float alpha)
        {
            var prevMatrix = GUI.matrix;
            var pivot = new Vector3(center.x, center.y, 0f);
            GUI.matrix = prevMatrix * Matrix4x4.TRS(pivot, Quaternion.Euler(0f, 0f, elapsed * 110f), Vector3.one) *
                Matrix4x4.TRS(-pivot, Quaternion.identity, Vector3.one);
            float size = radius * 2.2f;
            FormationHudChrome.DrawTinted(new Rect(center.x - size * .5f, center.y - size * .5f, size, size),
                StartupLoadingSpinnerRing(), new Color(1f, 1f, 1f, .95f * alpha));
            GUI.matrix = prevMatrix;

            float pulse = .65f + .35f * Mathf.Sin(elapsed * 4.5f);
            FormationHudChrome.DrawDiamond(center, radius * .44f,
                new Color(FormationHudChrome.TechCyan.r / 255f, FormationHudChrome.TechCyan.g / 255f,
                    FormationHudChrome.TechCyan.b / 255f, pulse * alpha));
        }
    }
}
