using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>Shared IMGUI ink, edge fades and the artwork from convoy-hud.svg.</summary>
    internal static class ConvoyHud
    {
        internal static readonly Color Gold = new Color32(255, 214, 140, 255);
        internal static readonly Color Ink = new Color32(20, 21, 39, 255);
        internal static readonly Color Soft = new Color32(196, 199, 218, 255);
        internal static readonly Color Lilac = new Color32(208, 186, 255, 255);
        internal static readonly Color Text = new Color32(249, 248, 255, 255);

        // 8 × 4 cells (64px), then a 512 × 128 transparent header accent.
        static readonly string[] Icons =
        {
            "train", "star", "five", "time", "shield", "pause", "menu", "next",
            "play", "down", "up", "blade", "encounter", "box", "plus", "care",
            "skull", "exit", "heart", "book", "people", "eye", "swap", "close",
            "shop", "refresh", "lock", "unlock", "coin", "chart", "grid", "diamond"
        };

        static Texture2D atlas;
        static void AtlasRegion(Rect rect, Rect uv, Color tint)
        {
            if (atlas == null) atlas = Resources.Load<Texture2D>("UI/ConvoyHud");
            if (atlas == null) return;
            Color old = GUI.color;
            GUI.color = old * tint;
            GUI.DrawTextureWithTexCoords(rect, atlas, uv, true);
            GUI.color = old;
        }

        internal static void Icon(Rect rect, string name, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            int slot = System.Array.IndexOf(Icons, name);
            if (slot < 0) return;
            AtlasRegion(rect, new Rect((slot % 8) / 8f, (5 - slot / 8) / 6f, 1f / 8, 1f / 6), tint);
        }

        // Portrait textures retain the source animation canvas. Frame the face using that
        // canvas, so the real actor and its shop/bench animation stay at their own scale.
        internal static Rect PortraitBounds(Rect card, string task)
        {
            Vector3 crop = task switch
            {
                "B01" => new Vector3(145, -27, -3),
                "B02" => new Vector3(151, -18, -4),
                "B03" => new Vector3(144, -15, -6),
                "B04" => new Vector3(135, -18, -4),
                "B06" => new Vector3(145, -20, -6),
                "B07" => new Vector3(122, -12, 0),
                "B08" => new Vector3(202, -101, -69),
                "B09" => new Vector3(143, -24, -3),
                "B11" => new Vector3(146, -30, -4),
                "B13" => new Vector3(151, -35, -29),
                "B16" => new Vector3(173, -81, -27),
                "B17" => new Vector3(169, -44, -25),
                "B18" => new Vector3(143, -26, 0),
                "B19" => new Vector3(146, -13, -6),
                "WIS_APRIL_G9" => new Vector3(106, -1, 1),
                _ => new Vector3(109, -4.5f, -2)
            };
            float scale = Mathf.Min(card.width, card.height / 1.07f) * .01f;
            float size = crop.x * scale;
            return new Rect(card.width * .5f + (crop.y - 50) * scale, crop.z * 1.15f * scale, size, size);
        }

        internal static void RankPortrait(Rect face, Sprite sprite, string task)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.BeginGroup(face);
            try
            {
                // Use the same face alignment as the shop, filling the smaller circular window.
                float width = face.width * 1.26f;
                var bounds = PortraitBounds(new Rect(0, 0, width, width * 1.07f), task);
                bounds.x -= (width - face.width) * .5f;
                bounds.y -= face.height * .09f;
                ApprovedShopPresentation.DrawTestPortrait(bounds, sprite);
                GUI.DrawTexture(new Rect(0, 0, face.width, face.height), FormationHudChrome.RankCorners.Texture);
            }
            finally { GUI.EndGroup(); }
        }

        internal static void Header(float height)
        {
            if (Event.current.type != EventType.Repaint) return;
            var tex = FormationHudChrome.ConvoyHeader.Texture;
            FormationHudChrome.DrawTinted(new Rect(0, 0, 1280, height), tex, Color.white);
            AtlasRegion(new Rect(0, 0, 394, height), new Rect(0, 0, 1, 1f / 3), Color.white);
        }

        // Two reusable alpha ramps keep hover and animated colors out of the texture cache.
        internal static void Fade(Rect rect, Color from, Color to, bool horizontal = false)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0) return;
            bool reverse = from.a < to.a;
            Color top = reverse ? to : from, bottom = reverse ? from : to;
            if (bottom.a > 0) FormationHudChrome.DrawTinted(rect, Texture2D.whiteTexture, bottom);
            Texture2D ramp = (horizontal ? FormationHudChrome.ConvoyX : FormationHudChrome.ConvoyY).Texture;
            Color old = GUI.color;
            GUI.color = top * old;
            Rect uv = !reverse ? new Rect(0, 0, 1, 1) :
                horizontal ? new Rect(1, 0, -1, 1) : new Rect(0, 1, 1, -1);
            GUI.DrawTextureWithTexCoords(rect, ramp, uv);
            GUI.color = old;
        }

        internal static void Disc(Rect rect, Color fill, Color edge, float width = 1f)
        {
            if (Event.current.type != EventType.Repaint) return;
            float radius = Mathf.Min(rect.width, rect.height) * .5f;
            if (fill.a > 0)
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, fill, 0, radius);
            if (width > 0 && edge.a > 0)
                GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, edge, width, radius);
        }

        internal static void Portrait(Rect rect, Texture texture, Color tint)
        {
            if (texture == null || Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(rect, texture, ScaleMode.ScaleAndCrop, true, 0, tint, 0, rect.width * .5f);
        }

        internal static void Portrait(Rect rect, Sprite sprite)
        {
            if (sprite == null || Event.current.type != EventType.Repaint) return;
            var texture = sprite.texture;
            if (sprite.rect.size == new Vector2(texture.width, texture.height))
                Portrait(rect, texture, Color.white);
            else
                ApprovedShopPresentation.DrawTestPortrait(rect, sprite);
        }

        internal static bool RoundButton(Rect rect, string icon, string tooltip, bool active = true)
        {
            bool enabled = GUI.enabled;
            GUI.enabled = enabled && active;
            FormationPrint.OnActionHover?.Invoke(rect, GUI.enabled);
            bool hover = GUI.enabled && rect.Contains(Event.current.mousePosition);
            float size = Mathf.Min(rect.width, rect.height);
            var circle = new Rect(rect.center.x - size / 2, rect.center.y - size / 2, size, size);
            Disc(circle, hover ? Text : new Color(.12f, .13f, .23f, .86f),
                hover ? Gold : new Color(.8f, .79f, .9f, .64f));
            float side = size * .53f;
            Icon(new Rect(rect.center.x - side / 2, rect.center.y - side / 2, side, side),
                icon, hover ? Ink : Text);
            bool pressed = GUI.Button(rect, GUIContent.none, GUIStyle.none);
            if (hover && Event.current.type == EventType.Repaint)
            {
                var style = ApprovedUi.Text(null, 13, TextAnchor.MiddleCenter, Text, 600);
                float width = style.CalcSize(new GUIContent(tooltip)).x + 22;
                var label = new Rect(Mathf.Clamp(rect.center.x - width * .5f, 10, 1270 - width), rect.yMax + 3, width, 25);
                Disc(label, Ink, Soft);
                GUI.Label(label, tooltip, style);
            }
            GUI.enabled = enabled;
            if (pressed) FormationPrint.OnActionClicked?.Invoke(tooltip);
            return pressed;
        }
    }
}
