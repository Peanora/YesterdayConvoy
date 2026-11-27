Shader "YesterdayConvoy/Formation Canyon Surface"
{
    Properties
    {
        _MainTex ("Original color atlas", 2D) = "white" {}
        _Cutoff ("Alpha cutout", Range(0,1)) = 0
        _Fill ("Atlas fill", Range(0,1)) = .22
        _Tint ("Surface tint", Color) = (1,1,1,1)
        _TintMix ("Tint strength", Range(0,1)) = 0
        [HideInInspector] _PopulationPaintAtlas ("Population paint coverage", 2D) = "black" {}
        [HideInInspector] _PopulationPaintRect ("Paint area (world XZ)", Vector) = (0,0,0,0)
        [HideInInspector] _PopulationPaintPigment ("Paint pigment", Color) = (.69,.63,.54,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        CGPROGRAM
        #pragma surface Surface Lambert addshadow
        #pragma target 3.0
        sampler2D _MainTex, _PopulationPaintAtlas;
        float _Cutoff,_Fill,_TintMix;
        fixed4 _Tint, _PopulationPaintPigment;
        float4 _PopulationPaintRect, _PopulationPaintGridOrigin;
        float _PopulationPaintCount, _PopulationPaintGlyphs[6];
        float4 _PopulationPaintOldRect, _PopulationPaintSweep, _PopulationPaintArrow;
        float _PopulationPaintOldCount, _PopulationPaintOldGlyphs[6];
        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; };

        fixed PopulationGlyphCoverage(float2 world, float4 rect, float count, bool previous)
        {
            float2 mark = (world - rect.xy) / rect.zw;
            if (any(mark < 0) || any(mark >= 1)) return 0;
            float slot = mark.x * count;
            int index = min((int)slot, (int)count - 1);
            int glyph = (int)(previous ? _PopulationPaintOldGlyphs[index] : _PopulationPaintGlyphs[index]);
            float2 atlasCell = float2(glyph % 4, 3 - glyph / 4);
            float2 atlasUv = (atlasCell + float2(frac(slot), mark.y)) * .25;
            return tex2D(_PopulationPaintAtlas, atlasUv).r;
        }

        fixed3 ApplyPopulationPaint(Input input, fixed3 stone)
        {
            if (_PopulationPaintRect.z <= 0) return stone;
            float2 world = input.worldPos.xz;
            fixed coverage = PopulationGlyphCoverage(world, _PopulationPaintRect, _PopulationPaintCount, false);
            float frontDistance = _PopulationPaintSweep.x - (world.x + (_PopulationPaintSweep.w - world.y) * .21);
            if (_PopulationPaintOldRect.z > 0)
            {
                fixed oldCoverage = PopulationGlyphCoverage(world, _PopulationPaintOldRect, _PopulationPaintOldCount, true);
                coverage = lerp(oldCoverage, coverage, smoothstep(-.18, .13, frontDistance));
            }

            // Keep the grooves dark and the paint on the top faces of the original tiles.
            float2 edge = .5 - abs(frac(world - _PopulationPaintGridOrigin.xy) - .5);
            fixed surfaceMask = smoothstep(.016, .042, min(edge.x, edge.y)) * smoothstep(.65, .93, input.worldNormal.y);

            fixed grain = dot(stone, fixed3(.30, .59, .11));
            fixed3 pigment = _PopulationPaintPigment.rgb * (.80 + .23 * grain);
            if (_PopulationPaintSweep.z > 0)
            {
                float distance = frontDistance / .40;
                fixed crest = exp(-distance * distance) * _PopulationPaintSweep.y * .93;
                fixed wake = smoothstep(0, .54, frontDistance) * _PopulationPaintSweep.z * .66;
                pigment = lerp(pigment, fixed3(.52, .84, .76) * (.87 + .17 * grain), max(crest, wake));
            }
            fixed3 painted = lerp(stone, pigment, coverage * surfaceMask * (.86 + .10 * grain));
            if (_PopulationPaintArrow.w > 0)
            {
                float2 arrow = (world - _PopulationPaintArrow.xy) / float2(.61, .77) + .5;
                if (all(arrow >= 0) && all(arrow < 1))
                {
                    fixed rise = 1 - smoothstep(_PopulationPaintArrow.z - .035, _PopulationPaintArrow.z + .015, arrow.y);
                    fixed arrowInk = tex2D(_PopulationPaintAtlas, arrow * .25).r * rise;
                    fixed3 arrowPigment = fixed3(.59, .88, .79) * (.87 + .17 * grain);
                    painted = lerp(painted, arrowPigment, arrowInk * surfaceMask * _PopulationPaintArrow.w);
                }
            }
            return painted;
        }

        void Surface(Input input,inout SurfaceOutput output)
        {
            fixed4 color=tex2D(_MainTex,input.uv_MainTex);
            clip(color.a-_Cutoff);
            fixed3 surface=lerp(color.rgb,_Tint.rgb,_TintMix);
            surface=ApplyPopulationPaint(input,surface);
            output.Albedo=surface;
            output.Emission=surface*_Fill;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
