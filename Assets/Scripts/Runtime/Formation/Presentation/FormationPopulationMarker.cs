using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float PopulationPaintGlyphWidth = .88f, PopulationPaintHeight = .96f;
        const int PopulationHeadGlyph = 11, PopulationSlashGlyph = 10;
        static readonly Vector3 PopulationPaintCenter = WorldPoint(new Vector2((FormationBattleModel.DeploymentColumns - 1) * .5f, 5.05f));
        static readonly Vector3 PopulationPaintGrid = WorldPoint(new Vector2(-.5f, -.5f));
        static readonly int PopulationPaintAtlas = Shader.PropertyToID("_PopulationPaintAtlas");
        static readonly int PopulationPaintRect = Shader.PropertyToID("_PopulationPaintRect");
        static readonly int PopulationPaintPigment = Shader.PropertyToID("_PopulationPaintPigment");
        static readonly int PopulationPaintGridOrigin = Shader.PropertyToID("_PopulationPaintGridOrigin");
        static readonly int PopulationPaintGlyphs = Shader.PropertyToID("_PopulationPaintGlyphs");
        static readonly int PopulationPaintCount = Shader.PropertyToID("_PopulationPaintCount");

        // One profile, up to two digits on each side, and the slash.
        readonly float[] populationPaintGlyphs = new float[6];
        MeshRenderer[] populationPaintTiles = Array.Empty<MeshRenderer>();
        FormationMapScene populationPaintMap;
        Texture2D populationPaintAtlas;
        MaterialPropertyBlock populationPaintProperties;
        int displayedPopulation = -1, displayedPopulationCap = -1;

        void LateUpdate()
        {
            if (!CanEditFormationView || FormationBattleOpeningActive || maps?.ActiveMap == null)
            {
                HidePopulationPaint();
                return;
            }

            var map = maps.ActiveMap;
            if (populationPaintMap != map) BindPopulationPaint(map);
            if (populationPaintAtlas == null) return;

            int population = Model.EnabledCount;
            int cap = Shop.PopulationCap;
            if (displayedPopulation == population && displayedPopulationCap == cap) return;
            displayedPopulation = population;
            displayedPopulationCap = cap;

            int glyphCount = 1;
            populationPaintGlyphs[0] = PopulationHeadGlyph;
            foreach (char glyph in FormattableString.Invariant($"{population}/{cap}"))
                populationPaintGlyphs[glyphCount++] = glyph == '/' ? PopulationSlashGlyph : glyph - '0';

            float width = glyphCount * PopulationPaintGlyphWidth;
            var rect = new Vector4(PopulationPaintCenter.x - width * .5f,
                PopulationPaintCenter.z - PopulationPaintHeight * .5f, width, PopulationPaintHeight);
            var grid = new Vector4(PopulationPaintGrid.x, PopulationPaintGrid.z, 0, 0);
            var pigment = maps.ActiveBoard == FormationBattleMaps.Board.Ice
                ? new Color(.49f, .495f, .48f) : new Color(.69f, .63f, .54f);
            foreach (var tile in populationPaintTiles)
            {
                tile.GetPropertyBlock(populationPaintProperties);
                populationPaintProperties.SetTexture(PopulationPaintAtlas, populationPaintAtlas);
                populationPaintProperties.SetVector(PopulationPaintRect, rect);
                populationPaintProperties.SetColor(PopulationPaintPigment, pigment);
                populationPaintProperties.SetVector(PopulationPaintGridOrigin, grid);
                populationPaintProperties.SetFloatArray(PopulationPaintGlyphs, populationPaintGlyphs);
                populationPaintProperties.SetFloat(PopulationPaintCount, glyphCount);
                tile.SetPropertyBlock(populationPaintProperties);
            }
        }

        void BindPopulationPaint(FormationMapScene map)
        {
            HidePopulationPaint();
            populationPaintMap = map;
            populationPaintProperties ??= new MaterialPropertyBlock();
            populationPaintAtlas = Resources.Load<Texture2D>("FormationPopulationPaintAtlas");
            float maxWidth = populationPaintGlyphs.Length * PopulationPaintGlyphWidth;
            var footprint = new Rect(PopulationPaintCenter.x - maxWidth * .5f,
                PopulationPaintCenter.z - PopulationPaintHeight * .5f, maxWidth, PopulationPaintHeight);
            // The map authoring tools name their saved floor meshes "Tile CC,RR".
            populationPaintTiles = map.GetComponentsInChildren<MeshRenderer>(true)
                .Where(tile => tile.name.StartsWith("Tile ", StringComparison.Ordinal) && OverlapsPopulationPaint(tile.bounds, footprint))
                .ToArray();
        }

        static bool OverlapsPopulationPaint(Bounds bounds, Rect footprint) =>
            bounds.min.x < footprint.xMax && bounds.max.x > footprint.xMin &&
            bounds.min.z < footprint.yMax && bounds.max.z > footprint.yMin;

        void OnDisable() => HidePopulationPaint();

        void HidePopulationPaint()
        {
            if (displayedPopulation < 0) return;
            displayedPopulation = -1;
            foreach (var tile in populationPaintTiles)
            {
                if (tile == null) continue;
                tile.GetPropertyBlock(populationPaintProperties);
                populationPaintProperties.SetVector(PopulationPaintRect, Vector4.zero);
                tile.SetPropertyBlock(populationPaintProperties);
            }
        }
    }
}
