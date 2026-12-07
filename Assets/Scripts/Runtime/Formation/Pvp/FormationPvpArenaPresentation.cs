using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>
    /// Manages the symmetric flat 22x8 PvP arena during player-vs-player rounds:
    /// hides Red/Blue gates and asymmetric terrain obstacles/high-ground on the active map,
    /// displays a clean left-right symmetric flat tactical deck, and restores the original
    /// PvE map geometry automatically on Creep rounds or when leaving PvP.
    /// </summary>
    public sealed partial class FormationBattleController
    {
        readonly List<(Renderer Renderer, bool OriginalEnabled)> pvpHiddenObstacles = new List<(Renderer, bool)>();
        FormationMapScene pvpModifiedMap;
        bool pvpGatesHidden;
        GameObject pvpFlatDeckObject;
        SpriteRenderer pvpFlatDeckRenderer;
        Texture2D pvpFlatDeckTexture;
        Sprite pvpFlatDeckSprite;

        internal bool PvpFlatArenaActive =>
            PvpModeActive && pvpSession != null && pvpSession.CurrentSchedule.Kind != PvpRoundKind.Creep;

        void SyncPvpArenaGeometry()
        {
            var activeMap = maps?.ActiveMap;
            bool wantFlat = Ready && PvpFlatArenaActive && activeMap != null;

            if (!wantFlat)
            {
                RestorePvpArenaGeometry();
                return;
            }

            if (pvpModifiedMap != activeMap)
            {
                RestorePvpArenaGeometry();
                ApplyPvpArenaOverrides(activeMap);
            }
            EnsurePvpFlatDeck();
            if (pvpFlatDeckObject != null) pvpFlatDeckObject.SetActive(true);
        }

        void ApplyPvpArenaOverrides(FormationMapScene map)
        {
            pvpModifiedMap = map;
            if (map.gates != null)
            {
                pvpGatesHidden = map.gates.gameObject.activeSelf;
                map.gates.gameObject.SetActive(false);
            }

            var regions = map.terrain != null ? map.terrain.regions : Array.Empty<FormationBattleTerrainRegion>();
            var renderers = map.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || !r.enabled) continue;
                if (map.gates != null && r.transform.IsChildOf(map.gates)) continue;

                // Hide every terrain obstacle/high-platform/bridge/basin authored under map.terrain
                bool underTerrain = map.terrain != null && r.transform.IsChildOf(map.terrain.transform);

                var b = r.bounds;
                Vector3 c = b.center;
                // Check whether the renderer intrudes into the playable 22x8 deck footprint (world X in [-11, 11], Z in [-4, 4])
                bool overlapsDeck = b.max.x > -10.85f && b.min.x < 10.85f && b.max.z > -3.85f && b.min.z < 3.85f;
                bool centerInsideDeck = Mathf.Abs(c.x) <= 11.1f && Mathf.Abs(c.z) <= 4.05f;
                if (!underTerrain && !overlapsDeck) continue;

                bool elevatedObstacle = b.max.y > 0.138f && (centerInsideDeck || (overlapsDeck && b.size.x < 5f && b.size.z < 5f));
                bool insideTerrainRegion = centerInsideDeck && IsWorldPointInsideRegions(c, regions);
                string n = r.gameObject.name;
                bool namedFeature = centerInsideDeck && (
                                    n.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Pit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Plank", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Walkway", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Cover", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Obstacle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Boulder", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0);

                if (underTerrain || elevatedObstacle || insideTerrainRegion || namedFeature)
                {
                    pvpHiddenObstacles.Add((r, r.enabled));
                    r.enabled = false;
                }
            }
        }

        static bool IsWorldPointInsideRegions(Vector3 worldPos, FormationBattleTerrainRegion[] regions)
        {
            if (regions == null || regions.Length == 0) return false;
            int col = Mathf.FloorToInt(worldPos.x + FormationBattleModel.Width * 0.5f);
            int row = Mathf.FloorToInt(worldPos.z + FormationBattleModel.Height * 0.5f);
            for (int i = 0; i < regions.Length; i++)
            {
                var rect = regions[i].cells;
                if (col >= rect.xMin && col < rect.xMax && row >= rect.yMin && row < rect.yMax)
                    return true;
            }
            return false;
        }

        void RestorePvpArenaGeometry()
        {
            if (pvpModifiedMap != null)
            {
                if (pvpModifiedMap.gates != null && pvpGatesHidden)
                    pvpModifiedMap.gates.gameObject.SetActive(true);
                for (int i = 0; i < pvpHiddenObstacles.Count; i++)
                {
                    var (r, orig) = pvpHiddenObstacles[i];
                    if (r != null) r.enabled = orig;
                }
            }
            pvpHiddenObstacles.Clear();
            pvpModifiedMap = null;
            pvpGatesHidden = false;
            if (pvpFlatDeckObject != null) pvpFlatDeckObject.SetActive(false);
        }

        void EnsurePvpFlatDeck()
        {
            if (pvpFlatDeckObject != null) return;
            pvpFlatDeckObject = new GameObject("PvpSymmetricFlatDeck");
            pvpFlatDeckObject.transform.SetParent(transform, false);
            pvpFlatDeckObject.transform.position = new Vector3(0f, 0.152f, 0f);
            pvpFlatDeckObject.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            pvpFlatDeckObject.transform.localScale = Vector3.one;

            pvpFlatDeckTexture = BuildSymmetricArenaTexture();
            pvpFlatDeckSprite = Sprite.Create(
                pvpFlatDeckTexture,
                new Rect(0f, 0f, pvpFlatDeckTexture.width, pvpFlatDeckTexture.height),
                new Vector2(0.5f, 0.5f),
                32f,
                0u,
                SpriteMeshType.FullRect);
            pvpFlatDeckSprite.name = "PvpSymmetricFlatDeckSprite";

            pvpFlatDeckRenderer = pvpFlatDeckObject.AddComponent<SpriteRenderer>();
            pvpFlatDeckRenderer.sprite = pvpFlatDeckSprite;
            pvpFlatDeckRenderer.color = Color.white;
            pvpFlatDeckRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pvpFlatDeckRenderer.receiveShadows = false;
            pvpFlatDeckRenderer.sortingOrder = -1000;
        }

        static Texture2D BuildSymmetricArenaTexture()
        {
            const int cols = FormationBattleModel.Width;   // 22
            const int rows = FormationBattleModel.Height;  // 8
            const int tilePx = 32;
            int w = cols * tilePx;
            int h = rows * tilePx;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var pixels = new Color32[w * h];

            Color stoneLight = new Color(0.56f, 0.53f, 0.47f, 1f);
            Color stoneDark = new Color(0.49f, 0.46f, 0.41f, 1f);
            Color centerStone = new Color(0.44f, 0.43f, 0.40f, 1f);
            Color blueTint = new Color(0.36f, 0.54f, 0.64f, 1f);
            Color redTint = new Color(0.64f, 0.39f, 0.38f, 1f);
            Color gridLine = new Color(0.28f, 0.27f, 0.24f, 1f);
            Color midLine = new Color(0.84f, 0.72f, 0.46f, 1f);

            for (int y = 0; y < h; y++)
            {
                int row = y / tilePx;
                int ly = y % tilePx;
                for (int x = 0; x < w; x++)
                {
                    int col = x / tilePx;
                    int lx = x % tilePx;
                    // Mirror x noise symmetrically across the center so left and right are 100% symmetric!
                    int symX = x < w / 2 ? x : (w - 1 - x);
                    float grain = (((symX * 73856093 ^ y * 19349663) & 255) / 255f - 0.5f) * 0.035f;

                    bool checker = ((col < cols / 2 ? col : (cols - 1 - col)) + row) % 2 == 0;
                    Color c = col is 10 or 11 ? centerStone : (checker ? stoneLight : stoneDark);

                    // Subtle left-blue / right-red side identity
                    if (col <= 9) c = Color.Lerp(c, blueTint, 0.14f);
                    else if (col >= 12) c = Color.Lerp(c, redTint, 0.14f);

                    // Subtle tile border lines
                    if (lx == 0 || ly == 0 || lx == tilePx - 1 || ly == tilePx - 1)
                        c = Color.Lerp(c, gridLine, 0.38f);

                    // Crisp symmetric center divider between col 10 and col 11
                    if (Mathf.Abs(x - w / 2) <= 2)
                        c = Color.Lerp(c, midLine, 0.72f);

                    // Outer symmetric frame
                    if (x < 4 || x >= w - 4 || y < 4 || y >= h - 4)
                        c = Color.Lerp(c, col < cols / 2 ? blueTint : redTint, 0.45f);

                    c.r = Mathf.Clamp01(c.r + grain);
                    c.g = Mathf.Clamp01(c.g + grain);
                    c.b = Mathf.Clamp01(c.b + grain);
                    pixels[y * w + x] = c;
                }
            }
            tex.SetPixels32(pixels);
            tex.Apply(false, false);
            return tex;
        }

        void DisposePvpArenaPresentation()
        {
            RestorePvpArenaGeometry();
            if (pvpFlatDeckObject != null) Destroy(pvpFlatDeckObject);
            pvpFlatDeckObject = null;
            pvpFlatDeckRenderer = null;
            if (pvpFlatDeckSprite != null) Destroy(pvpFlatDeckSprite);
            pvpFlatDeckSprite = null;
            if (pvpFlatDeckTexture != null) Destroy(pvpFlatDeckTexture);
            pvpFlatDeckTexture = null;
        }
    }
}
