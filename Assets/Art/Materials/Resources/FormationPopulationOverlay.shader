Shader "YesterdayConvoy/Formation Population Overlay"
{
    Properties
    {
        _PopulationPaintAtlas ("Atlas", 2D) = "black" {}
        _PopulationPaintPigment ("Pigment", Color) = (0.95, 0.92, 0.85, 1)
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _PopulationPaintAtlas;
            fixed4 _PopulationPaintPigment;
            float4 _PopulationPaintRect, _PopulationPaintGridOrigin;
            float _PopulationPaintCount, _PopulationPaintGlyphs[6];
            float4 _PopulationPaintOldRect, _PopulationPaintSweep, _PopulationPaintArrow;
            float _PopulationPaintOldCount, _PopulationPaintOldGlyphs[6];

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 world : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float4 worldPos = mul(unity_ObjectToWorld, v.vertex);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = worldPos.xz;
                return o;
            }

            fixed SampleGlyph(float2 world, float4 rect, float count, bool previous)
            {
                if (rect.z <= 0 || count <= 0) return 0;
                float2 mark = (world - rect.xy) / rect.zw;
                if (any(mark < 0) || any(mark >= 1)) return 0;
                float slot = mark.x * count;
                int index = min((int)slot, (int)count - 1);
                int glyph = (int)(previous ? _PopulationPaintOldGlyphs[index] : _PopulationPaintGlyphs[index]);
                float2 atlasCell = float2(glyph % 4, 3 - glyph / 4);
                float2 atlasUv = (atlasCell + float2(frac(slot), mark.y)) * .25;
                return tex2D(_PopulationPaintAtlas, atlasUv).r;
            }

            fixed MorphCoverage(float2 world, float frontDistance)
            {
                fixed coverage = SampleGlyph(world, _PopulationPaintRect, _PopulationPaintCount, false);
                if (_PopulationPaintOldRect.z > 0)
                {
                    fixed oldCoverage = SampleGlyph(world, _PopulationPaintOldRect, _PopulationPaintOldCount, true);
                    coverage = lerp(oldCoverage, coverage, smoothstep(-.18, .13, frontDistance));
                }
                return coverage;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                if (_PopulationPaintRect.z <= 0) discard;
                float2 world = i.world;
                float frontDistance = _PopulationPaintSweep.x - (world.x + (_PopulationPaintSweep.w - world.y) * .21);
                fixed coverage = MorphCoverage(world, frontDistance);

                // Subtle outline keeps the top-layer counter legible over character bodies of any brightness.
                float2 eps = float2(.032, .032);
                fixed outline = max(
                    max(MorphCoverage(world + float2(eps.x, 0), frontDistance), MorphCoverage(world - float2(eps.x, 0), frontDistance)),
                    max(MorphCoverage(world + float2(0, eps.y), frontDistance), MorphCoverage(world - float2(0, eps.y), frontDistance))
                );

                fixed3 pigment = _PopulationPaintPigment.rgb;
                if (_PopulationPaintSweep.z > 0)
                {
                    float dist = frontDistance / .40;
                    fixed crest = exp(-dist * dist) * _PopulationPaintSweep.y * .95;
                    fixed wake = smoothstep(0, .54, frontDistance) * _PopulationPaintSweep.z * .70;
                    pigment = lerp(pigment, fixed3(.52, .88, .80), max(crest, wake));
                }

                fixed arrowAlpha = 0;
                fixed arrowOutline = 0;
                fixed3 arrowColor = fixed3(.59, .92, .83);
                if (_PopulationPaintArrow.w > 0)
                {
                    float2 arrow = (world - _PopulationPaintArrow.xy) / float2(.61, .77) + .5;
                    if (all(arrow >= 0) && all(arrow < 1))
                    {
                        fixed rise = 1 - smoothstep(_PopulationPaintArrow.z - .035, _PopulationPaintArrow.z + .015, arrow.y);
                        arrowAlpha = tex2D(_PopulationPaintAtlas, arrow * .25).r * rise * _PopulationPaintArrow.w;
                        float2 aEps = float2(.04, .04);
                        fixed aOut = max(
                            max(tex2D(_PopulationPaintAtlas, saturate(arrow + float2(aEps.x, 0)) * .25).r,
                                tex2D(_PopulationPaintAtlas, saturate(arrow - float2(aEps.x, 0)) * .25).r),
                            max(tex2D(_PopulationPaintAtlas, saturate(arrow + float2(0, aEps.y)) * .25).r,
                                tex2D(_PopulationPaintAtlas, saturate(arrow - float2(0, aEps.y)) * .25).r));
                        arrowOutline = aOut * rise * _PopulationPaintArrow.w;
                    }
                }

                fixed fillAlpha = saturate(max(coverage * .96, arrowAlpha));
                fixed haloAlpha = saturate(max(outline, arrowOutline) * .72);
                fixed outAlpha = max(fillAlpha, haloAlpha);
                if (outAlpha <= .005) discard;

                fixed3 fillColor = arrowAlpha > coverage ? arrowColor : pigment;
                fixed3 haloColor = fixed3(.07, .09, .12);
                fixed3 rgb = lerp(haloColor, fillColor, saturate(fillAlpha / max(outAlpha, .001)));
                return fixed4(rgb, outAlpha);
            }
            ENDCG
        }
    }
}
