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
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                name = key,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var colors = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                int row = (h - 1 - y) * w;
                for (int x = 0; x < w; x++)
                    colors[row + x] = pixel(x, y);
            }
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

        internal static Texture2D NavyConsoleBezel(string key, int w, int h, float tl, float tr, float br, float bl,
            bool goldCorners = true, bool topGoldFilament = true) =>
            BuildTexture(key, w, h, (x, y) =>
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
            Matrix4x4 prev = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, center);
            ApprovedUi.Fill(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), color);
            GUI.matrix = prev;
        }
    }
}
