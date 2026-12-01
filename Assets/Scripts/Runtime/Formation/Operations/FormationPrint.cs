using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    internal static class FormationPrint
    {
        internal static readonly Color Ink = new Color32(40, 40, 35, 255);
        internal static readonly Color Red = new Color32(158, 57, 41, 255);
        internal static readonly Color Blue = new Color32(51, 71, 95, 255);
        internal static readonly Color Muted = new Color32(101, 90, 71, 255);
        internal static readonly Color Rule = new Color32(146, 128, 102, 255);
        internal static readonly Color Paper = new Color32(242, 223, 187, 255);

        static readonly Dictionary<string, Texture2D> Textures = new();
        static readonly Dictionary<(int, Color32, bool, TextAnchor, bool), GUIStyle> Styles = new();
        static Font serif;
        static bool checkedSerif;

        internal static Texture2D Asset(string name)
        {
            if (!Textures.TryGetValue(name, out var texture))
            {
                texture = Resources.Load<Texture2D>("UI/Handbook/" + name);
                Textures.Add(name, texture);
            }
            return texture;
        }

        internal static void Image(Rect r, string name, ScaleMode mode = ScaleMode.ScaleToFit)
        {
            if (Event.current.type == EventType.Repaint && Asset(name) is Texture2D image)
                GUI.DrawTexture(r, image, mode, true);
        }

        internal static void Page()
        {
            if (Event.current.type != EventType.Repaint) return;
            var rect = FormationBattleController.BattleRect;
            var grain = Asset("paper");
            if (grain == null) ApprovedUi.Fill(rect, Paper);
            else GUI.DrawTextureWithTexCoords(rect, grain, new Rect(0, 0, rect.width / 350f, rect.height / 350f));
        }

        internal static void RuleLine(float x, float y, float width, float height = 1f)
        {
            if (Event.current.type == EventType.Repaint) ApprovedUi.Fill(new Rect(x, y, width, height), Rule);
        }

        internal static void Text(Rect r, string text, int size, Color color, bool bold = false,
            TextAnchor align = TextAnchor.MiddleLeft, bool wrap = false)
        {
            if (Event.current.type != EventType.Repaint || string.IsNullOrEmpty(text)) return;
            var key = (size, (Color32)color, bold, align, wrap);
            if (!Styles.TryGetValue(key, out var style))
            {
                style = ApprovedUi.Text(null, size, align, color, bold ? 700 : 400);
                if (!checkedSerif)
                {
                    var installed = new HashSet<string>(Font.GetOSInstalledFontNames(), System.StringComparer.OrdinalIgnoreCase);
                    foreach (var family in new[] { "STZhongsong", "华文中宋", "SimSun", "宋体", "Noto Serif SC" })
                    {
                        if (!installed.Contains(family)) continue;
                        serif = Font.CreateDynamicFontFromOSFont(family, 32);
                        break;
                    }
                    checkedSerif = true;
                }
                if (serif != null)
                {
                    style.font = serif;
                    style.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
                }
                style.wordWrap = wrap;
                style.clipping = TextClipping.Clip;
                Styles.Add(key, style);
            }
            GUI.Label(r, text, style);
        }

        internal static bool Action(Rect r, string text, int size, Color color, bool enabled = true,
            TextAnchor align = TextAnchor.MiddleLeft)
        {
            bool wasEnabled = GUI.enabled;
            GUI.enabled = wasEnabled && enabled;
            bool hover = GUI.enabled && r.Contains(Event.current.mousePosition);
            Text(r, text, size, !enabled ? Muted : hover ? Red : color, true, align);
            bool pressed = GUI.Button(r, GUIContent.none, GUIStyle.none);
            GUI.enabled = wasEnabled;
            return pressed;
        }
    }
}
