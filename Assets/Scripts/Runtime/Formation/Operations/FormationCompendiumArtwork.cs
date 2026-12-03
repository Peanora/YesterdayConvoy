using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const int CompendiumArtworkMaxSize = 256;
        readonly Dictionary<Texture, RenderTexture> compendiumGrayTextures = new();
        Material compendiumGrayMaterial;

        void DrawCompendiumPortrait(Rect bounds, string cardId, FormationCompendiumDiscoveryState state)
        {
            if (Event.current.type != EventType.Repaint || state == FormationCompendiumDiscoveryState.Unknown) return;
            if (state == FormationCompendiumDiscoveryState.Acquired)
            {
                DrawFormationPortrait(bounds, cardId);
                return;
            }

            var sprite = FormationUnitArt.For(cardId)?.Portrait;
            if (sprite == null) return;
            var texture = sprite.texture;
            var pixels = sprite.textureRect;
            float scale = Mathf.Min(bounds.width / pixels.width, bounds.height / pixels.height);
            var size = pixels.size * scale;
            var target = new Rect(bounds.center - size / 2f, size);
            var uv = new Rect(pixels.x / texture.width, pixels.y / texture.height,
                pixels.width / texture.width, pixels.height / texture.height);
            DrawCompendiumTexture(target, texture, state, uv);
        }

        void DrawCompendiumTexture(Rect rect, Texture texture, FormationCompendiumDiscoveryState state, Rect? uv = null)
        {
            if (Event.current.type != EventType.Repaint || state == FormationCompendiumDiscoveryState.Unknown || texture == null)
                return;

            Texture art = state == FormationCompendiumDiscoveryState.Seen ? CompendiumGrayTexture(texture) : texture;
            if (art == null) return;
            if (uv is { } crop) GUI.DrawTextureWithTexCoords(rect, art, crop);
            else GUI.DrawTexture(rect, art, ScaleMode.ScaleToFit, true);
        }

        Texture CompendiumGrayTexture(Texture source)
        {
            if (compendiumGrayTextures.TryGetValue(source, out var grayscale) && grayscale.IsCreated())
                return grayscale;

            if (compendiumGrayMaterial == null)
            {
                var shader = Resources.Load<Shader>("FormationCompendiumGrayscale");
                if (shader == null || !shader.isSupported) return null;
                compendiumGrayMaterial = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
            }

            if (grayscale == null)
            {
                float scale = Mathf.Min(1f, CompendiumArtworkMaxSize / (float)Mathf.Max(source.width, source.height));
                grayscale = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(source.width * scale)),
                    Mathf.Max(1, Mathf.RoundToInt(source.height * scale)), 0,
                    RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear)
                {
                    name = "Formation compendium grayscale",
                    filterMode = source.filterMode,
                    wrapMode = TextureWrapMode.Clamp,
                    hideFlags = HideFlags.HideAndDontSave
                };
                compendiumGrayTextures.Add(source, grayscale);
            }

            var previousTarget = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;
            try
            {
                GL.sRGBWrite = false;
                Graphics.Blit(source, grayscale, compendiumGrayMaterial);
            }
            finally
            {
                RenderTexture.active = previousTarget;
                GL.sRGBWrite = previousSrgbWrite;
            }
            return grayscale;
        }

        void ReleaseCompendiumArtwork()
        {
            foreach (var texture in compendiumGrayTextures.Values)
            {
                texture.Release();
                Destroy(texture);
            }
            compendiumGrayTextures.Clear();
            if (compendiumGrayMaterial == null) return;
            Destroy(compendiumGrayMaterial);
            compendiumGrayMaterial = null;
        }
    }
}
