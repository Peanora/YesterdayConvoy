using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>
    /// Shared procedural chamfered chrome and Currency-Wars-inspired deep navy-obsidian + warm gold palette
    /// for in-game formation HUD surfaces. Uses supersampled SDF masks to stay crisp at any aspect scale.
    /// </summary>
    internal static class FormationHudChrome
    {
        internal static readonly Color32 ObsidianTop = new Color32(22, 29, 46, 244);
        internal static readonly Color32 ObsidianBottom = new Color32(12, 16, 27, 248);
        internal static readonly Color32 WellTop = new Color32(10, 14, 23, 245);
        internal static readonly Color32 WellBottom = new Color32(16, 22, 35, 246);
        internal static readonly Color32 SlotEmptyTop = new Color32(16, 22, 34, 232);
        internal static readonly Color32 SlotEmptyBottom = new Color32(11, 15, 24, 238);

        internal static readonly Color32 WarmGold = new Color32(245, 201, 105, 255);
        internal static readonly Color32 WarmGoldLight = new Color32(255, 236, 179, 255);
        internal static readonly Color32 MutedGold = new Color32(176, 148, 96, 255);
        internal static readonly Color32 SlateEdge = new Color32(74, 92, 122, 255);
        internal static readonly Color32 TechCyan = new Color32(104, 202, 255, 255);
        internal static readonly Color32 TechCyanDeep = new Color32(34, 92, 148, 255);

        internal static readonly Color32 CrimsonTop = new Color32(186, 62, 46, 255);
        internal static readonly Color32 CrimsonHoverTop = new Color32(210, 76, 57, 255);
        internal static readonly Color32 CrimsonLip = new Color32(94, 26, 18, 255);
        internal static readonly Color32 CrimsonAccent = new Color32(222, 84, 72, 255);

        internal static readonly Color32 IvoryText = new Color32(240, 244, 252, 255);
        internal static readonly Color32 MutedText = new Color32(154, 170, 196, 255);
        internal static readonly Color32 DimText = new Color32(106, 120, 146, 255);

        internal static Color32 FeeColor(int cost) => cost switch
        {
            2 => new Color32(82, 214, 165, 255),
            3 => new Color32(104, 176, 255, 255),
            4 => new Color32(196, 146, 255, 255),
            5 => new Color32(248, 206, 108, 255),
            _ => new Color32(184, 198, 216, 255)
        };

        internal static Color FeePillBg(int cost, bool active = true)
        {
            var c = (Color)FeeColor(cost);
            return active ? new Color(c.r, c.g, c.b, 0.16f) : new Color(0.14f, 0.17f, 0.24f, 0.30f);
        }

        internal static bool DarkAction(Rect rect, string text, bool active = true, bool accent = false,
            Color? accentColor = null, int fontSize = 13)
        {
            bool previous = GUI.enabled;
            GUI.enabled = previous && active;
            FormationPrint.OnActionHover?.Invoke(rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            bool strong = active && accent;
            if (Event.current.type == EventType.Repaint)
            {
                var pill = Pill("dark-btn-pill", 192, 56, 7f);
                Color selected = accentColor ?? (Color)TechCyanDeep;
                Color fill;
                Color border;
                Color ink;
                if (!active)
                {
                    fill = new Color(0.10f, 0.13f, 0.20f, 0.72f);
                    border = new Color(0.28f, 0.34f, 0.45f, 0.45f);
                    ink = DimText;
                }
                else if (strong)
                {
                    fill = hover ? Color.Lerp(selected, Color.white, 0.16f) : selected;
                    border = hover ? (Color)WarmGoldLight : WarmGold;
                    ink = IvoryText;
                }
                else
                {
                    fill = hover ? new Color(0.18f, 0.26f, 0.40f, 0.94f) : new Color(0.11f, 0.16f, 0.26f, 0.90f);
                    border = hover ? (Color)TechCyan : new Color(0.36f, 0.45f, 0.62f, 0.68f);
                    ink = IvoryText;
                }
                DrawTinted(rect, pill, fill);
                ApprovedUi.Border(rect, border);
                GUI.Label(rect, text, ApprovedUi.Text(null, fontSize, TextAnchor.MiddleCenter, ink, strong ? 700 : 600));
            }
            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (clicked) FormationPrint.OnActionClicked?.Invoke(text);
            GUI.enabled = previous;
            return clicked;
        }

        internal static void DrawDivider(float x, float y, float width, float height = 1f)
        {
            if (Event.current.type == EventType.Repaint)
                ApprovedUi.Fill(new Rect(x, y, width, height), new Color(0.45f, 0.56f, 0.74f, 0.28f));
        }

        internal static void DrawTopBarSurface(Rect rect)
        {
            if (Event.current.type != EventType.Repaint) return;
            var bar = BuildTexture("cw-top-bar", 64, 77, (x, y) =>
            {
                float v = (y + 0.5f) / 77f;
                Color c = Color.Lerp(new Color32(18, 25, 42, 246), new Color32(11, 15, 27, 250), v);
                if (y >= 75) c = Color.Lerp(c, WarmGold, 0.78f);
                else if (y == 74) c = Color.Lerp(c, MutedGold, 0.35f);
                else if (y == 0) c = Color.Lerp(c, new Color(0.38f, 0.52f, 0.76f), 0.22f);
                return c;
            });
            DrawTinted(rect, bar, Color.white);
        }

        static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        internal static float ChamferDistance(float px, float py, float w, float h, float tl, float tr, float br, float bl)
        {
            float dRect = Mathf.Max(Mathf.Max(-px, px - w), Mathf.Max(-py, py - h));
            float dTL = (tl - (px + py)) * 0.70710678f;
            float dTR = (tr - ((w - px) + py)) * 0.70710678f;
            float dBR = (br - ((w - px) + (h - py))) * 0.70710678f;
            float dBL = (bl - (px + (h - py))) * 0.70710678f;
            return Mathf.Max(dRect, Mathf.Max(Mathf.Max(dTL, dTR), Mathf.Max(dBR, dBL)));
        }

        internal static Texture2D BuildTexture(string key, int w, int h, Func<int, int, Color> pixel)
        {
            if (Cache.TryGetValue(key, out var existing) && existing != null) return existing;
            return Upload(key, w, h, Paint(w, h, pixel));
        }

        static Color32[] Paint(int w, int h, Func<int, int, Color> pixel)
        {
            var colors = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w;
                for (int x = 0; x < w; x++)
                    colors[row + x] = pixel(x, y);
            }
            return colors;
        }

        static Texture2D Upload(string key, int w, int h, Color32[] colors)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = key,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            tex.SetPixels32(colors);
            tex.Apply(false, true);
            Cache[key] = tex;
            return tex;
        }

        internal static Texture2D ChamferFill(string key, int w, int h, float tl, float tr, float br, float bl) =>
            BuildTexture(key, w, h, (x, y) =>
            {
                float d = ChamferDistance(x + 0.5f, y + 0.5f, w, h, tl, tr, br, bl);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            });

        internal static Texture2D ChamferBorder(string key, int w, int h, float tl, float tr, float br, float bl, float thickness) =>
            BuildTexture(key, w, h, (x, y) =>
            {
                float d = ChamferDistance(x + 0.5f, y + 0.5f, w, h, tl, tr, br, bl);
                float outer = Mathf.Clamp01(0.5f - d);
                float inner = Mathf.Clamp01(0.5f - (d + thickness));
                return new Color(1f, 1f, 1f, Mathf.Clamp01(outer - inner));
            });

        // These panels first appear on the opening frames or immediately after a win.
        // Per-pixel work can overlap board loading. Cache access and texture creation stay on the main thread.
        internal readonly struct Panel
        {
            readonly string key;
            readonly int width, height;
            readonly Func<int, int, Color> pixel;

            internal Panel(string key, int width, int height, Func<int, int, Color> pixel)
            {
                this.key = key;
                this.width = width;
                this.height = height;
                this.pixel = pixel;
            }

            internal Texture2D Texture => BuildTexture(key, width, height, pixel);
            internal bool Cached => Cache.TryGetValue(key, out var value) && value != null;
            internal Color32[] Rasterize() => Paint(width, height, pixel);
            internal void Store(Color32[] colors)
            {
                if (!Cached) Upload(key, width, height, colors);
            }
        }

        internal static readonly Panel ConvoyHeader = new("convoy-header", 1, 128, (_, y) =>
            new Color(.072f, .074f, .148f, .97f * (1 - Mathf.SmoothStep(0, 1, (y - 54f) / 73f))));
        internal static readonly Panel ConvoyX = new("convoy-x", 128, 1, (x, _) => new Color(1, 1, 1, 1 - x / 127f));
        internal static readonly Panel ConvoyY = new("convoy-y", 1, 128, (_, y) => new Color(1, 1, 1, 1 - y / 127f));
        internal static readonly Panel RankCorners = new("convoy-corners", 96, 96, (x, y) =>
            new Color(.076f, .076f, .145f, Mathf.Clamp01(Mathf.Sqrt((x - 47.5f) * (x - 47.5f) + (y - 47.5f) * (y - 47.5f)) - 47)));
        internal static readonly Panel DamageRanking =
            Bezel("ranking-cw-bezel", 252, 224, 4f, 12f, 4f, 12f, goldCorners: false);
        internal static readonly Panel CampaignResult =
            Bezel("settlement-cw-bezel-v2", 736, 560, 6f, 18f, 6f, 18f);
        internal static readonly Panel PracticeResult =
            Bezel("practice-result-bezel-v2", 620, 390, 6f, 16f, 6f, 16f);

        internal static System.Collections.IEnumerator WarmCombatPanels()
        {
            var panels = new[] { ConvoyHeader, ConvoyX, ConvoyY, RankCorners, DamageRanking, CampaignResult, PracticeResult };
            var missing = Array.FindAll(panels, p => !p.Cached);
            if (missing.Length == 0) yield break;
            var job = System.Threading.Tasks.Task.Run(() => Array.ConvertAll(missing, p => p.Rasterize()));
            while (!job.IsCompleted) yield return null;
            var buffers = job.GetAwaiter().GetResult();
            for (int i = 0; i < missing.Length; ++i) missing[i].Store(buffers[i]);
        }

        internal static Texture2D NavyConsoleBezel(string key, int w, int h, float tl, float tr, float br, float bl,
            bool goldCorners = true, bool topGoldFilament = true) =>
            Bezel(key, w, h, tl, tr, br, bl, goldCorners, topGoldFilament).Texture;

        static Panel Bezel(string key, int w, int h, float tl, float tr, float br, float bl,
            bool goldCorners = true, bool topGoldFilament = true) =>
            new Panel(key, w, h, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferDistance(px, py, w, h, tl, tr, br, bl);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;

                float v = py / h;
                Color c = Color.Lerp(ObsidianTop, ObsidianBottom, v);

                // Subtle diagonal tech-grid sheen
                float diag = (px + py * 0.65f) / Mathf.Max(1f, w + h * 0.65f);
                float sheen = Mathf.Clamp01(1f - Mathf.Abs(diag - 0.28f) * 3.8f) * 0.045f;
                c = Color.Lerp(c, new Color(0.55f, 0.74f, 1f), sheen);

                // Subtle top gold/cyan filament
                if (topGoldFilament && py < 2.4f)
                {
                    float u = px / w;
                    Color fil = u < 0.45f
                        ? Color.Lerp(WarmGold, MutedGold, u / 0.45f)
                        : Color.Lerp(MutedGold, SlateEdge, (u - 0.45f) / 0.55f);
                    c = Color.Lerp(c, fil, 0.85f);
                }

                // Crisp outer chamfered bezel border
                if (d > -1.8f)
                {
                    float bMix = Mathf.Clamp01((d + 1.8f) / 1.1f);
                    c = Color.Lerp(c, MutedGold, bMix * 0.82f);
                }
                else if (d > -3.2f)
                {
                    c = Color.Lerp(c, new Color(0.03f, 0.05f, 0.09f), 0.45f);
                }

                if (goldCorners)
                {
                    float arm = Mathf.Min(12f, w * 0.14f);
                    const float thick = 2.4f;
                    if ((px < arm && py < thick) || (px < thick && py < arm) ||
                        (px > w - arm && py > h - thick) || (px > w - thick && py > h - arm))
                        c = WarmGold;
                }

                c.a = mask;
                return c;
            });

        internal static Texture2D RecessedWell(string key, int w, int h, float tl, float tr, float br, float bl,
            Color? rimColor = null) =>
            BuildTexture(key, w, h, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferDistance(px, py, w, h, tl, tr, br, bl);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;

                Color c = Color.Lerp(WellTop, WellBottom, py / h);
                if (py < 4f) c = Color.Lerp(c, Color.black, 0.22f * (1f - py / 4f));
                if (d > -1.4f)
                    c = Color.Lerp(c, rimColor ?? (Color)SlateEdge, 0.65f);
                c.a = mask * 0.96f;
                return c;
            });

        internal static Texture2D CtaFace(string key, int w, int h, float tl, float tr, float br, float bl) =>
            BuildTexture(key, w, h, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferDistance(px, py, w, h, tl, tr, br, bl);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;

                float v = py / h;
                float shade = Mathf.Lerp(1.06f, 0.76f, v);
                float diag = px + py * 0.42f;
                if (diag > w * 0.10f && diag < w * 0.48f) shade += 0.08f;
                if (d > -2.2f) shade = Mathf.Min(1.22f, shade + 0.15f);
                shade = Mathf.Clamp01(shade);
                return new Color(shade, shade, shade, mask);
            });

        internal static Texture2D Pill(string key, int w = 96, int h = 36, float chamfer = 6f) =>
            ChamferFill(key, w, h, chamfer * 0.6f, chamfer, chamfer * 0.6f, chamfer);

        internal static Texture2D TraitCapsule(string key, int w, int h) =>
            BuildTexture(key, w, h, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferDistance(px, py, w, h, 4f, 14f, 14f, 4f);
                float mask = Mathf.Clamp01(0.5f - d);
                if (mask <= 0.001f) return Color.clear;

                float u = px / w;
                float v = py / h;
                Color c = Color.Lerp(new Color(0.86f, 0.90f, 0.96f), new Color(0.68f, 0.74f, 0.84f), v);
                // Soft left-to-right fade so the capsule breathes on the board
                float hFade = Mathf.Lerp(1f, 0.84f, u * u);
                if (d > -2.0f) c = Color.Lerp(c, Color.white, 0.14f);
                c.a = mask * hFade;
                return c;
            });

        internal static Texture2D BenchOccupiedBackdrop(int cost, int w, int h)
        {
            string key = $"bench-card-t{Mathf.Clamp(cost, 1, 5)}-{w}x{h}";
            Color top, mid, bot, glow, border;
            switch (Mathf.Clamp(cost, 1, 5))
            {
                case 2:
                    top = new Color32(31, 73, 61, 255); mid = new Color32(22, 50, 43, 255); bot = new Color32(15, 31, 28, 255);
                    glow = new Color(0.28f, 0.77f, 0.60f, 0.42f); border = new Color32(64, 166, 128, 255);
                    break;
                case 3:
                    top = new Color32(31, 63, 107, 255); mid = new Color32(22, 44, 78, 255); bot = new Color32(15, 28, 52, 255);
                    glow = new Color(0.33f, 0.61f, 0.96f, 0.46f); border = new Color32(76, 144, 224, 255);
                    break;
                case 4:
                    top = new Color32(69, 40, 107, 255); mid = new Color32(47, 27, 75, 255); bot = new Color32(28, 17, 45, 255);
                    glow = new Color(0.70f, 0.46f, 0.98f, 0.50f); border = new Color32(156, 102, 226, 255);
                    break;
                case 5:
                    top = new Color32(102, 75, 28, 255); mid = new Color32(68, 48, 18, 255); bot = new Color32(34, 23, 9, 255);
                    glow = new Color(0.97f, 0.78f, 0.37f, 0.58f); border = new Color32(232, 185, 84, 255);
                    break;
                default:
                    top = new Color32(48, 56, 68, 255); mid = new Color32(33, 40, 50, 255); bot = new Color32(21, 26, 35, 255);
                    glow = new Color(0.60f, 0.68f, 0.78f, 0.32f); border = new Color32(108, 124, 145, 255);
                    break;
            }

            return BuildTexture(key, w, h, (x, y) =>
            {
                float px = x + 0.5f, py = y + 0.5f;
                float d = ChamferDistance(px, py, w, h, 4f, 12f, 4f, 12f);
                float alpha = Mathf.Clamp01(0.5f - d);
                if (alpha <= 0.001f) return Color.clear;

                float v = py / h;
                Color c = v < 0.55f ? Color.Lerp(top, mid, v / 0.55f) : Color.Lerp(mid, bot, (v - 0.55f) / 0.45f);
                float dx = (px - w * 0.50f) / (w * 0.55f);
                float dy = (py - h * 0.42f) / (h * 0.58f);
                float spot = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                c = Color.Lerp(c, new Color(glow.r, glow.g, glow.b, 1f), spot * spot * glow.a);

                if (py < 3.2f) c = Color.Lerp(c, border, 0.85f);
                if (d > -2.0f) c = Color.Lerp(c, border, Mathf.Clamp01((d + 2.0f) / 1.1f));
                c.a = alpha;
                return c;
            });
        }

        internal static void DrawTinted(Rect rect, Texture2D texture, Color color)
        {
            if (texture == null || Event.current.type != EventType.Repaint) return;
            Color previous = GUI.color;
            GUI.color = color * previous;
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill, true);
            GUI.color = previous;
        }

        internal static void DrawDiamond(Vector2 center, float radius, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            var tex = BuildTexture("cw-diamond", 24, 24, (x, y) =>
            {
                float px = (x + 0.5f) / 12f - 1f;
                float py = (y + 0.5f) / 12f - 1f;
                float d = (Mathf.Abs(px) + Mathf.Abs(py) - 0.88f) * 8.5f;
                return new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - d));
            });
            DrawTinted(new Rect(center.x - radius * 1.35f, center.y - radius * 1.35f, radius * 2.7f, radius * 2.7f), tex, color);
        }
    }
}
