using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdayConvoy
{
    /// <summary>
    /// Manages the symmetric flat 22x8 PvP arena during player-vs-player duel rounds:
    /// preserves the authored left half (cols 0..10) intact, hides Red/Blue gates and
    /// asymmetric right-half tiles/obstacles, and mirrors a direct clone of the authored
    /// left-half tiles onto the right half (cols 11..21) so both sides share identical
    /// high-resolution continuous paving and lighting without procedural redrawing.
    /// Restores the original PvE map geometry automatically on Creep rounds or when leaving PvP.
    /// </summary>
    public sealed partial class FormationBattleController
    {
        readonly List<(Renderer Renderer, bool OriginalEnabled)> pvpHiddenObstacles = new List<(Renderer, bool)>();
        FormationMapScene pvpModifiedMap;
        bool pvpGatesHidden;
        GameObject pvpFlatDeckObject;

        internal bool PvpFlatArenaActive =>
            PvpModeActive && pvpSession != null && pvpSession.CurrentSchedule.Kind != PvpRoundKind.Creep;

        void SyncPvpArenaGeometry()
        {
            var activeMap = maps?.ActiveMap;
            bool wantFlat = Ready && !FormationBoardUnfoldActive && PvpFlatArenaActive && activeMap != null;

            if (!wantFlat)
            {
                RestorePvpArenaGeometry();
                return;
            }

            if (pvpModifiedMap != activeMap)
            {
                RestorePvpArenaGeometry();
                ApplyPvpArenaOverrides(activeMap);
                BuildPvpMirroredRightHalf(activeMap);
            }
            if (pvpFlatDeckObject != null) pvpFlatDeckObject.SetActive(true);
        }

        static Transform FindMapTilesRoot(FormationMapScene map)
        {
            if (map == null) return null;
            if (map.terrain != null)
            {
                var cells = map.terrain.transform.Find("Board cells");
                if (cells != null) return cells;
            }
            if (map.canyonScenery != null && map.canyonScenery.Length > 0 && map.canyonScenery[0] != null)
                return map.canyonScenery[0].transform;
            return null;
        }

        void ApplyPvpArenaOverrides(FormationMapScene map)
        {
            pvpModifiedMap = map;
            if (map.gates != null)
            {
                pvpGatesHidden = map.gates.gameObject.activeSelf;
                map.gates.gameObject.SetActive(false);
            }

            var tilesRoot = FindMapTilesRoot(map);
            var preservedLeftTiles = new HashSet<Transform>();
            var rightHalfTiles = new HashSet<Transform>();
            int halfCols = FormationBattleModel.Width / 2; // 11 (cols 0..10 left, 11..21 right)

            if (tilesRoot != null)
            {
                for (int row = 0; row < FormationBattleModel.Height; row++)
                {
                    for (int col = 0; col < FormationBattleModel.Width; col++)
                    {
                        var tile = tilesRoot.Find($"Tile {col:00},{row:00}");
                        if (tile == null) continue;
                        if (col < halfCols) preservedLeftTiles.Add(tile);
                        else rightHalfTiles.Add(tile);
                    }
                }
            }

            var regions = map.terrain != null ? map.terrain.regions : Array.Empty<FormationBattleTerrainRegion>();
            var renderers = map.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                if (r == null || !r.enabled) continue;
                if (map.gates != null && r.transform.IsChildOf(map.gates)) continue;
                if (IsChildOfAny(r.transform, preservedLeftTiles)) continue;

                bool inRightTile = IsChildOfAny(r.transform, rightHalfTiles);
                bool underTerrain = map.terrain != null && r.transform.IsChildOf(map.terrain.transform);

                var b = r.bounds;
                Vector3 c = b.center;
                // Only inspect obstacles overlapping the right half of the 22x8 deck (X in [0, 11], Z in [-4, 4])
                bool overlapsRightDeck = b.max.x > -0.15f && b.min.x < 10.95f && b.max.z > -3.95f && b.min.z < 3.95f;
                bool centerInRightDeck = c.x >= -0.15f && c.x <= 11.1f && Mathf.Abs(c.z) <= 4.05f;

                bool elevatedObstacle = centerInRightDeck && b.max.y > 0.138f;
                bool insideTerrainRegion = centerInRightDeck && IsWorldPointInsideRegions(c, regions);
                string n = r.gameObject.name;
                // Preserve full-scene background rivers/water lying beneath the board; only hide deck-level obstacles/bridges.
                bool deckSized = b.size.x < 16f && b.size.z < 10f && b.max.y > 0.08f;
                bool namedFeature = overlapsRightDeck && deckSized && (
                                    n.IndexOf("Water", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Pit", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Bridge", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Plank", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Walkway", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Cover", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Obstacle", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Boulder", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    n.IndexOf("Rock", StringComparison.OrdinalIgnoreCase) >= 0);

                if (inRightTile || underTerrain || elevatedObstacle || insideTerrainRegion || namedFeature)
                {
                    pvpHiddenObstacles.Add((r, r.enabled));
                    r.enabled = false;
                }
            }
        }

        void BuildPvpMirroredRightHalf(FormationMapScene map)
        {
            if (pvpFlatDeckObject != null)
            {
                Destroy(pvpFlatDeckObject);
                pvpFlatDeckObject = null;
            }

            var tilesRoot = FindMapTilesRoot(map);
            if (tilesRoot == null) return;

            pvpFlatDeckObject = new GameObject("PvpSymmetricFlatDeck");
            pvpFlatDeckObject.transform.SetParent(transform, false);
            pvpFlatDeckObject.transform.position = Vector3.zero;
            pvpFlatDeckObject.transform.rotation = Quaternion.identity;
            pvpFlatDeckObject.transform.localScale = Vector3.one;

            int halfCols = FormationBattleModel.Width / 2; // 11 (cols 0..10 mirrored to 21..11)
            for (int row = 0; row < FormationBattleModel.Height; row++)
            {
                for (int col = 0; col < halfCols; col++)
                {
                    var srcTile = tilesRoot.Find($"Tile {col:00},{row:00}");
                    if (srcTile == null) continue;
                    var clone = Instantiate(srcTile.gameObject, srcTile.position, srcTile.rotation, pvpFlatDeckObject.transform);
                    clone.name = $"MirroredTile {FormationBattleModel.Width - 1 - col:00},{row:00}";
                    clone.transform.localScale = srcTile.lossyScale;
                    // Strip colliders on visual-only clones so raycasts/physics are never affected.
                    foreach (var colComp in clone.GetComponentsInChildren<Collider>(true))
                        Destroy(colComp);
                }
            }

            // Mirror across world X = 0 so col 10 (-0.5) meets col 11 (+0.5) seamlessly with identical paving UVs.
            pvpFlatDeckObject.transform.localScale = new Vector3(-1f, 1f, 1f);
        }

        static bool IsChildOfAny(Transform target, HashSet<Transform> roots)
        {
            if (roots == null || roots.Count == 0) return false;
            for (var cur = target; cur != null; cur = cur.parent)
                if (roots.Contains(cur)) return true;
            return false;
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
            if (pvpFlatDeckObject != null)
            {
                Destroy(pvpFlatDeckObject);
                pvpFlatDeckObject = null;
            }
        }

        void DisposePvpArenaPresentation()
        {
            RestorePvpArenaGeometry();
        }
    }
}
