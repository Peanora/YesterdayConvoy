Shader "YesterdayConvoy/Painted Architecture"
{
    Properties
    {
        _Color ("Surface tint", Color) = (1,1,1,1)
        _MainTex ("Hand-painted albedo", 2D) = "white" {}
        _BumpMap ("Normal map", 2D) = "bump" {}
        _BumpScale ("Normal strength", Range(0,2)) = 0.85
        _Glossiness ("Smoothness", Range(0,1)) = 0.22
        _Metallic ("Metallic", Range(0,1)) = 0.05
        _EmissionColor ("Warm window / lamp emission", Color) = (0,0,0,1)
        _EmissionThreshold ("Auto warm-pixel glow threshold", Range(0,1.2)) = 1.15
        _AoBottomY ("Vertical AO bottom Y", Float) = -2.2
        _AoTopY ("Vertical AO top Y", Float) = 0.6
        _AoStrength ("Vertical AO strength", Range(0,0.85)) = 0.26
        _FogColor ("Height fog color", Color) = (0.55,0.58,0.66,1)
        _FogBottomY ("Fog full Y", Float) = -6.0
        _FogTopY ("Fog clear Y", Float) = -0.6
        _FogStrength ("Height fog strength", Range(0,1)) = 0.0
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface Paint Standard fullforwardshadows
        #pragma target 3.0

        sampler2D _MainTex;
        sampler2D _BumpMap;
        fixed4 _Color;
        fixed4 _EmissionColor;
        fixed4 _FogColor;
        half _BumpScale, _Glossiness, _Metallic, _EmissionThreshold;
        float _AoBottomY, _AoTopY;
        half _AoStrength;
        float _FogBottomY, _FogTopY;
        half _FogStrength;

        struct Input
        {
            float2 uv_MainTex;
            float2 uv_BumpMap;
            float3 worldPos;
        };

        void Paint(Input input, inout SurfaceOutputStandard output)
        {
            fixed4 tex = tex2D(_MainTex, input.uv_MainTex);
            fixed3 albedo = tex.rgb * _Color.rgb;
            output.Normal = UnpackScaleNormal(tex2D(_BumpMap, input.uv_BumpMap), _BumpScale);

            // Grounded vertical ambient occlusion
            float aoSpan = max(_AoTopY - _AoBottomY, 0.01);
            float aoT = saturate((input.worldPos.y - _AoBottomY) / aoSpan);
            float ao = lerp(1.0 - _AoStrength, 1.0, smoothstep(0.0, 1.0, aoT));
            albedo *= ao;

            // Optional warm-window auto-emission (lights up warm amber windows painted into facades/trains!)
            fixed3 emissive = fixed3(0, 0, 0);
            if (_EmissionThreshold < 1.05)
            {
                float warmth = tex.r - tex.b * 0.85;
                float bright = (tex.r + tex.g) * 0.5;
                float glowMask = smoothstep(_EmissionThreshold, _EmissionThreshold + 0.16, warmth * 0.65 + bright * 0.55);
                emissive = tex.rgb * _EmissionColor.rgb * glowMask;
            }

            // Height-based atmospheric depth fog
            float fogSpan = max(_FogTopY - _FogBottomY, 0.01);
            float fogT = 1.0 - saturate((input.worldPos.y - _FogBottomY) / fogSpan);
            float fogFactor = smoothstep(0.0, 1.0, fogT) * _FogStrength;

            output.Albedo = lerp(albedo, _FogColor.rgb, fogFactor * 0.72);
            output.Emission = emissive + _FogColor.rgb * (fogFactor * 0.34);
            output.Metallic = lerp(_Metallic, 0.0, fogFactor);
            output.Smoothness = lerp(_Glossiness, 0.06, fogFactor);
            output.Alpha = 1.0;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
