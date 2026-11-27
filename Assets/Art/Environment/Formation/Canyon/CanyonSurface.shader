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
        struct Input { float2 uv_MainTex; float3 worldPos; float3 worldNormal; };

        fixed3 ApplyPopulationPaint(Input input, fixed3 stone)
        {
            if (_PopulationPaintRect.z <= 0) return stone;
            float2 world = input.worldPos.xz;
            float2 mark = (world - _PopulationPaintRect.xy) / _PopulationPaintRect.zw;
            if (any(mark < 0) || any(mark >= 1)) return stone;

            float slot = mark.x * _PopulationPaintCount;
            int glyph = (int)_PopulationPaintGlyphs[(int)slot];
            float2 atlasCell = float2(glyph % 4, 3 - glyph / 4);
            float2 atlasUv = (atlasCell + float2(frac(slot), mark.y)) * .25;
            fixed coverage = tex2D(_PopulationPaintAtlas, atlasUv).r;

            // Keep the grooves dark and the paint on the top faces of the original tiles.
            float2 edge = .5 - abs(frac(world - _PopulationPaintGridOrigin.xy) - .5);
            coverage *= smoothstep(.016, .042, min(edge.x, edge.y));
            coverage *= smoothstep(.65, .93, input.worldNormal.y);

            fixed grain = dot(stone, fixed3(.30, .59, .11));
            fixed3 pigment = _PopulationPaintPigment.rgb * (.80 + .23 * grain);
            return lerp(stone, pigment, coverage * (.86 + .10 * grain));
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
