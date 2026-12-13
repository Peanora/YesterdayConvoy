using System;
using System.Linq;
using UnityEngine;

namespace YesterdayConvoy
{
    public sealed partial class FormationBattleController
    {
        const float PopulationPaintGlyphWidth = .37f, PopulationPaintHeight = .57f;
        const int PopulationHeadGlyph = 11, PopulationSlashGlyph = 10;
        internal const string PopulationOverlayName = "FormationPopulationMarkerOverlay";
        // Place the projected digits beyond the top-left deployment cell. Even a two-digit
        // roster and capacity leave the first playable column clear.
        static readonly Vector3 PopulationPaintCenter = WorldPoint(new Vector2(-1.45f, 8.05f));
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
        MeshRenderer populationOverlayRenderer;
        Mesh populationOverlayMesh;
        Material populationOverlayMaterial;
        FormationMapScene populationPaintMap;
        Texture2D populationPaintAtlas;
        MaterialPropertyBlock populationPaintProperties;
        int displayedPopulation = -1, displayedPopulationCap = -1;
        bool populationPaintWasAnimated;

        internal MeshRenderer PopulationOverlayRenderer => populationOverlayRenderer;

        void LateUpdate()
        {
            TickFormationExperienceFeedback();
            if (!CanEditFormationView || FormationBattleOpeningActive || MarketVisible || ShopPanelTransitioning || maps?.ActiveMap == null)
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
            var pigment = ConvoyHud.Gold;
            if (populationOverlayRenderer == null) return;
            populationOverlayRenderer.enabled = true;
            populationOverlayRenderer.GetPropertyBlock(populationPaintProperties);
            populationPaintProperties.SetTexture(PopulationPaintAtlas, populationPaintAtlas);
            populationPaintProperties.SetVector(PopulationPaintRect, rect);
            populationPaintProperties.SetColor(PopulationPaintPigment, pigment);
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
            populationOverlayRenderer.SetPropertyBlock(populationPaintProperties);
        }

        void DrawPopulationCaption()
        {
            if (Event.current.type != EventType.Repaint || populationOverlayRenderer == null ||
                !populationOverlayRenderer.enabled || !CanEditFormationView || MarketVisible || ShopPanelTransitioning) return;
            var center = TacticalViewport.Current.FromScreen(battleCamera.WorldToScreenPoint(PopulationPaintCenter));
            var caption = new Rect(center.x - 117, center.y - 17, 57, 34);
            Fill(caption, new Color(.055f, .061f, .13f, .86f));
            Fill(new Rect(caption.x, caption.y, 2, caption.height), ConvoyHud.Gold);
            ConvoyHud.Fade(new Rect(caption.xMax, caption.y, 38, caption.height),
                new Color(.055f, .061f, .13f, .86f), new Color(.055f, .061f, .13f, 0), true);
            OperationsLabel(new Rect(caption.x + 8, caption.y, 49, caption.height), "已上阵", 14, ConvoyHud.Text, true);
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
            float width = Mathf.Min(count * PopulationPaintGlyphWidth, 1.56f);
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
            EnsurePopulationOverlay();
        }

        void EnsurePopulationOverlay()
        {
            if (populationOverlayRenderer != null) return;
            var shader = Resources.Load<Shader>("FormationPopulationOverlay") ?? Shader.Find("YesterdayConvoy/Formation Population Overlay");
            if (shader == null) return;
            populationOverlayMaterial = new Material(shader)
            {
                name = "FormationPopulationOverlayRuntime",
                renderQueue = 4000
            };
            float halfW = (populationPaintGlyphs.Length * PopulationPaintGlyphWidth) * .5f + 1.25f;
            float halfH = .95f;
            populationOverlayMesh = new Mesh { name = "FormationPopulationOverlayQuad" };
            populationOverlayMesh.vertices = new[]
            {
                new Vector3(-halfW, 0, -halfH),
                new Vector3(halfW, 0, -halfH),
                new Vector3(halfW, 0, halfH),
                new Vector3(-halfW, 0, halfH)
            };
            populationOverlayMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            populationOverlayMesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            populationOverlayMesh.RecalculateBounds();

            var go = new GameObject(PopulationOverlayName);
            go.transform.SetParent(transform, false);
            go.transform.position = PopulationPaintCenter;
            go.AddComponent<MeshFilter>().sharedMesh = populationOverlayMesh;
            populationOverlayRenderer = go.AddComponent<MeshRenderer>();
            populationOverlayRenderer.sharedMaterial = populationOverlayMaterial;
            populationOverlayRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            populationOverlayRenderer.receiveShadows = false;
            populationOverlayRenderer.sortingOrder = 30000;
            populationOverlayRenderer.enabled = false;
        }

        void DisposePopulationOverlay()
        {
            if (populationOverlayRenderer != null) Destroy(populationOverlayRenderer.gameObject);
            if (populationOverlayMesh != null) Destroy(populationOverlayMesh);
            if (populationOverlayMaterial != null) Destroy(populationOverlayMaterial);
            populationOverlayRenderer = null;
            populationOverlayMesh = null;
            populationOverlayMaterial = null;
        }

        void OnDisable()
        {
            ClearFormationExperienceFeedback();
            HidePopulationPaint();
        }

        void HidePopulationPaint()
        {
            if (displayedPopulation < 0 && (populationOverlayRenderer == null || !populationOverlayRenderer.enabled)) return;
            displayedPopulation = -1;
            populationPaintWasAnimated = false;
            if (populationOverlayRenderer != null)
            {
                populationPaintProperties ??= new MaterialPropertyBlock();
                populationOverlayRenderer.GetPropertyBlock(populationPaintProperties);
                populationPaintProperties.SetVector(PopulationPaintRect, Vector4.zero);
                populationPaintProperties.SetVector(PopulationPaintOldRect, Vector4.zero);
                populationPaintProperties.SetVector(PopulationPaintSweep, Vector4.zero);
                populationPaintProperties.SetVector(PopulationPaintArrow, Vector4.zero);
                populationOverlayRenderer.SetPropertyBlock(populationPaintProperties);
                populationOverlayRenderer.enabled = false;
            }
        }
    }
}
