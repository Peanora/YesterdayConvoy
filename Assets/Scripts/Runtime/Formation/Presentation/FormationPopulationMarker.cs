using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float PopulationPaintGlyphWidth = .88f, PopulationPaintHeight = .96f;
        const int PopulationHeadGlyph = 11, PopulationSlashGlyph = 10;
        const string PavingRendererName = "Continuous paving";
        static readonly Vector3 PopulationPaintCenter = WorldPoint(new Vector2((FormationBattleModel.DeploymentColumns - 1) * .5f, 5.05f));
        static readonly Vector3 PopulationPaintGrid = WorldPoint(new Vector2(-.5f, -.5f));
        static readonly int PopulationPaintAtlas = Shader.PropertyToID("_PopulationPaintAtlas");
        static readonly int PopulationPaintRect = Shader.PropertyToID("_PopulationPaintRect");
        static readonly int PopulationPaintPigment = Shader.PropertyToID("_PopulationPaintPigment");
        static readonly int PopulationPaintGridOrigin = Shader.PropertyToID("_PopulationPaintGridOrigin");
        static readonly int PopulationPaintGlyphs = Shader.PropertyToID("_PopulationPaintGlyphs");
        static readonly int PopulationPaintCount = Shader.PropertyToID("_PopulationPaintCount");
        static readonly int PopulationPaintOldRect = Shader.PropertyToID("_PopulationPaintOldRect");
        static readonly int PopulationPaintOldGlyphs = Shader.PropertyToID("_PopulationPaintOldGlyphs");
        static readonly int PopulationPaintOldCount = Shader.PropertyToID("_PopulationPaintOldCount");
        static readonly int PopulationPaintSweep = Shader.PropertyToID("_PopulationPaintSweep");
        static readonly int PopulationPaintArrow = Shader.PropertyToID("_PopulationPaintArrow");

        // One profile, up to two digits on each side, and the slash.
        readonly float[] populationPaintGlyphs = new float[6];
        readonly float[] oldPopulationPaintGlyphs = new float[6];
        MeshRenderer[] populationPaintTiles = Array.Empty<MeshRenderer>();
        FormationMapScene populationPaintMap;
        Texture2D populationPaintAtlas;
        MaterialPropertyBlock populationPaintProperties;
        int displayedPopulation = -1, displayedPopulationCap = -1;
        bool populationPaintWasAnimated;

        void LateUpdate()
        {
            TickFormationExperienceFeedback();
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
            float age = ExperienceLevelAge;
            bool animated = animatePopulationIncrease && age < ExperienceFeedbackEnd;
            if (!animated && !populationPaintWasAnimated && displayedPopulation == population && displayedPopulationCap == cap) return;
            displayedPopulation = population;
            displayedPopulationCap = cap;
            populationPaintWasAnimated = animated;

            var rect = PopulationPaintLayout(population, cap, populationPaintGlyphs, out int glyphCount);
            int oldCount = 0;
            var oldRect = animated && age < PopulationSweepEnd
                ? PopulationPaintLayout(population, experienceBeforeLevel.Capacity, oldPopulationPaintGlyphs, out oldCount)
                : Vector4.zero;
            var sweep = animated ? PopulationPaintSweepAt(rect, age) : Vector4.zero;
            var arrow = animated && age >= PopulationArrowStart ? PopulationPaintArrowAt(rect, age) : Vector4.zero;
            var grid = new Vector4(PopulationPaintGrid.x, PopulationPaintGrid.z, 0, 0);
            var pigment = maps.ActiveBoard == FormationBattleMaps.Board.Ice
                ? new Color(.49f, .495f, .48f) : new Color(.69f, .63f, .54f);
            var pavingPigment = maps.ActiveBoard switch
            {
                FormationBattleMaps.Board.Ice or FormationBattleMaps.Board.Street or FormationBattleMaps.Board.Saltworks
                    => new Color(.29f, .32f, .33f),
                _ => new Color(1f, .96f, .88f)
            };
            foreach (var tile in populationPaintTiles)
            {
                tile.GetPropertyBlock(populationPaintProperties);
                populationPaintProperties.SetTexture(PopulationPaintAtlas, populationPaintAtlas);
                populationPaintProperties.SetVector(PopulationPaintRect, rect);
                populationPaintProperties.SetColor(PopulationPaintPigment, tile.name == PavingRendererName ? pavingPigment : pigment);
                populationPaintProperties.SetVector(PopulationPaintGridOrigin, grid);
                populationPaintProperties.SetFloatArray(PopulationPaintGlyphs, populationPaintGlyphs);
                populationPaintProperties.SetFloat(PopulationPaintCount, glyphCount);
                populationPaintProperties.SetVector(PopulationPaintOldRect, oldRect);
                if (oldCount > 0)
                {
                    populationPaintProperties.SetFloatArray(PopulationPaintOldGlyphs, oldPopulationPaintGlyphs);
                    populationPaintProperties.SetFloat(PopulationPaintOldCount, oldCount);
                }
                populationPaintProperties.SetVector(PopulationPaintSweep, sweep);
                populationPaintProperties.SetVector(PopulationPaintArrow, arrow);
                tile.SetPropertyBlock(populationPaintProperties);
            }
        }

        static Vector4 PopulationPaintLayout(int population, int cap, float[] glyphs, out int count)
        {
            count = 0;
            glyphs[count++] = PopulationHeadGlyph;
            if (population >= 10) glyphs[count++] = population / 10;
            glyphs[count++] = population % 10;
            glyphs[count++] = PopulationSlashGlyph;
            if (cap >= 10) glyphs[count++] = cap / 10;
            glyphs[count++] = cap % 10;
            float width = count * PopulationPaintGlyphWidth;
            return new Vector4(PopulationPaintCenter.x - width * .5f,
                PopulationPaintCenter.z - PopulationPaintHeight * .5f, width, PopulationPaintHeight);
        }

        static Vector4 PopulationPaintSweepAt(Vector4 rect, float age)
        {
            float progress = Mathf.Clamp01((age - PopulationSweepStart) / (PopulationSweepEnd - PopulationSweepStart));
            float front = Mathf.Lerp(rect.x - .42f, rect.x + rect.z + .40f, FeedbackEase(progress));
            float crest = Mathf.Sin(Mathf.PI * progress);
            float tail = 1 - FeedbackEase((age - PopulationSweepEnd) / (PopulationShimmerEnd - PopulationSweepEnd));
            return new Vector4(front, crest, age >= PopulationSweepStart ? tail : 0, PopulationPaintCenter.z);
        }

        static Vector4 PopulationPaintArrowAt(Vector4 rect, float age)
        {
            float rise = FeedbackEaseOut((age - PopulationArrowStart) / .34f);
            float reveal = FeedbackEaseOut((age - PopulationArrowStart) / .16f);
            float opacity = 1 - FeedbackEase((age - (ExperienceFeedbackEnd - .30f)) / .30f);
            return new Vector4(rect.x + rect.z + .29f, PopulationPaintCenter.z + Mathf.Lerp(-.16f, .02f, rise), reveal, opacity);
        }

        void BindPopulationPaint(FormationMapScene map)
        {
            HidePopulationPaint();
            populationPaintMap = map;
            populationPaintProperties ??= new MaterialPropertyBlock();
            populationPaintAtlas = Resources.Load<Texture2D>("FormationPopulationPaintAtlas");
            float maxWidth = populationPaintGlyphs.Length * PopulationPaintGlyphWidth;
            var footprint = new Rect(PopulationPaintCenter.x - maxWidth * .5f,
                PopulationPaintCenter.z - .64f, maxWidth + .76f, 1.26f);
            // The map authoring tools name their saved floor meshes "Tile CC,RR".
            populationPaintTiles = map.GetComponentsInChildren<MeshRenderer>(true)
                .Where(tile => (tile.name.StartsWith("Tile ", StringComparison.Ordinal) || tile.name == PavingRendererName) &&
                    OverlapsPopulationPaint(tile.bounds, footprint))
                .ToArray();
        }

        static bool OverlapsPopulationPaint(Bounds bounds, Rect footprint) =>
            bounds.min.x < footprint.xMax && bounds.max.x > footprint.xMin &&
            bounds.min.z < footprint.yMax && bounds.max.z > footprint.yMin;

        void OnDisable()
        {
            ClearFormationExperienceFeedback();
            HidePopulationPaint();
        }

        void HidePopulationPaint()
        {
            if (displayedPopulation < 0) return;
            displayedPopulation = -1;
            populationPaintWasAnimated = false;
            foreach (var tile in populationPaintTiles)
            {
                if (tile == null) continue;
                tile.GetPropertyBlock(populationPaintProperties);
                populationPaintProperties.SetVector(PopulationPaintRect, Vector4.zero);
                populationPaintProperties.SetVector(PopulationPaintOldRect, Vector4.zero);
                populationPaintProperties.SetVector(PopulationPaintSweep, Vector4.zero);
                populationPaintProperties.SetVector(PopulationPaintArrow, Vector4.zero);
                tile.SetPropertyBlock(populationPaintProperties);
            }
        }
    }
}
