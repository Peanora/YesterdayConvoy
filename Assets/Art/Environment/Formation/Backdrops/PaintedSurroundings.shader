Shader "YesterdayConvoy/Painted Surroundings"
{
    Properties
    {
        _Color ("Side / Main tint", Color) = (1,1,1,1)
        _MainTex ("Side / Main painted albedo", 2D) = "white" {}
        _TopColor ("Top cap tint", Color) = (1,1,1,1)
        _TopTex ("Top cap painted albedo", 2D) = "white" {}
        _UseTopTex ("Blend top cap", Range(0,1)) = 0
        _TopSharpness ("Top blend sharpness", Range(1,16)) = 6
        _WorldScale ("Texture repeats per world unit", Range(0.04,2)) = 0.28
        _TopWorldScale ("Top repeats per world unit", Range(0.04,2)) = 0.24
        _Glossiness ("Smoothness", Range(0,1)) = 0.16
        _Metallic ("Metallic", Range(0,1)) = 0.0
        _MacroStrength ("Anti-tiling macro variation", Range(0,0.35)) = 0.12
        _ReliefStrength ("Triplanar micro relief", Range(0,0.5)) = 0.18
        _AoBottomY ("Vertical AO bottom Y", Float) = -2.2
        _AoTopY ("Vertical AO top Y", Float) = 0.6
        _AoStrength ("Vertical AO strength", Range(0,0.85)) = 0.28
        _FogColor ("Height fog color", Color) = (0.55,0.58,0.66,1)
        _FogBottomY ("Fog full Y", Float) = -6.0
        _FogTopY ("Fog clear Y", Float) = -0.6
        _FogStrength ("Height fog strength", Range(0,1)) = 0.0
        _Wetness ("Rain puddle wetness", Range(0,1)) = 0.0
        _PuddleScale ("Puddle noise scale", Range(0.04,0.8)) = 0.14
        _PuddleColor ("Puddle sky reflection", Color) = (0.48,0.58,0.68,1)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface Paint Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _TopTex;
        fixed4 _Color;
        fixed4 _TopColor;
        fixed4 _FogColor;
        fixed4 _PuddleColor;
        half _UseTopTex, _TopSharpness;
        half _WorldScale, _TopWorldScale, _Glossiness, _Metallic;
        half _MacroStrength, _ReliefStrength;
        float _AoBottomY, _AoTopY;
        half _AoStrength;
        float _FogBottomY, _FogTopY;
        half _FogStrength;
        half _Wetness, _PuddleScale;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        float Hash21(float2 p)
        {
            p = frac(p * float2(123.34, 456.21));
            p += dot(p, p + 45.32);
            return frac(p.x * p.y);
        }

        float ValueNoise(float2 p)
        {
            float2 i = floor(p);
            float2 f = frac(p);
            float2 u = f * f * (3.0 - 2.0 * f);
            float a = Hash21(i);
            float b = Hash21(i + float2(1.0, 0.0));
            float c = Hash21(i + float2(0.0, 1.0));
            float d = Hash21(i + float2(1.0, 1.0));
            return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
        }

        float Fbm2(float2 p)
        {
            float v = 0.0;
            v += 0.62 * ValueNoise(p);
            v += 0.28 * ValueNoise(p * 2.13 + float2(7.1, 3.4));
            v += 0.10 * ValueNoise(p * 4.47 + float2(2.3, 9.8));
            return v;
        }

        void Paint(Input input, inout SurfaceOutputStandard output)
        {
            float3 n = normalize(input.worldNormal);
            float3 absN = abs(n);
            float3 weights = pow(absN, 4.0);
            weights /= max(weights.x + weights.y + weights.z, 0.0001);

            float3 cSide = input.worldPos * _WorldScale;
            fixed3 sideX = tex2D(_MainTex, float2(cSide.z, cSide.y)).rgb;
            fixed3 sideZ = tex2D(_MainTex, float2(cSide.x, cSide.y)).rgb;
            fixed3 sideY = tex2D(_MainTex, cSide.xz).rgb;
            fixed3 mainTone = (sideX * weights.x + sideY * weights.y + sideZ * weights.z) * _Color.rgb;

            // Optional distinct top-cap texture for horizontal benches, snow caps, mesa tops, roofs
            float upMask = saturate((n.y - 0.32) * _TopSharpness) * _UseTopTex;
            fixed3 topTone = tex2D(_TopTex, input.worldPos.xz * _TopWorldScale).rgb * _TopColor.rgb;
            fixed3 albedo = lerp(mainTone, topTone, upMask);

            // Subtle world-space anti-tiling macro breakup so large surfaces never look like wallpaper
            float macro = Fbm2(input.worldPos.xz * 0.11 + input.worldPos.y * 0.07);
            albedo *= lerp(1.0 - _MacroStrength, 1.0 + _MacroStrength * 0.75, macro);

            // Subtle directional crevice / sun-face micro relief without comic outlines
            float luma = dot(albedo, float3(0.299, 0.587, 0.114));
            float sunBias = saturate(dot(n, normalize(float3(-0.45, 0.78, -0.42))) * 0.5 + 0.5);
            albedo *= lerp(1.0 - _ReliefStrength * 0.32, 1.0 + _ReliefStrength * 0.22, lerp(luma, sunBias, 0.55));

            // Grounded vertical ambient occlusion (darkens cliff feet, wall bases, pier footings)
            float aoSpan = max(_AoTopY - _AoBottomY, 0.01);
            float aoT = saturate((input.worldPos.y - _AoBottomY) / aoSpan);
            float ao = lerp(1.0 - _AoStrength, 1.0, smoothstep(0.0, 1.0, aoT));
            albedo *= ao;

            // Rainwater puddle reflections on flat horizontal yard surfaces
            half smoothness = _Glossiness;
            half metallic = _Metallic;
            if (_Wetness > 0.01 && n.y > 0.65)
            {
                float pNoise = Fbm2(input.worldPos.xz * _PuddleScale + float2(4.2, 1.9));
                float puddle = smoothstep(0.54 - _Wetness * 0.18, 0.68 - _Wetness * 0.12, pNoise);
                float dampRim = smoothstep(0.42 - _Wetness * 0.16, 0.56 - _Wetness * 0.12, pNoise);
                // Darken damp concrete rim around puddles
                albedo = lerp(albedo, albedo * 0.68, dampRim * _Wetness * 0.75);
                // Reflective sky-tinted rainwater mirror inside puddles
                albedo = lerp(albedo, lerp(albedo * 0.55, _PuddleColor.rgb, 0.62), puddle * _Wetness);
                smoothness = lerp(smoothness, 0.90, puddle * _Wetness);
                metallic = lerp(metallic, 0.18, puddle * _Wetness);
            }

            // Height-based atmospheric depth fog (Arknights viaduct/quarry/valley depth separation)
            float fogSpan = max(_FogTopY - _FogBottomY, 0.01);
            float fogT = 1.0 - saturate((input.worldPos.y - _FogBottomY) / fogSpan);
            float fogFactor = smoothstep(0.0, 1.0, fogT) * _FogStrength;

            output.Albedo = lerp(albedo, _FogColor.rgb, fogFactor * 0.72);
            output.Emission = _FogColor.rgb * (fogFactor * 0.34);
            output.Metallic = lerp(metallic, 0.0, fogFactor);
            output.Smoothness = lerp(smoothness, 0.06, fogFactor);
            output.Alpha = 1.0;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
