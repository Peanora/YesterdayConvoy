Shader "YesterdayConvoyProbe/OriginalRamVertexDisturb"
{
    Properties
    {
        [HideInInspector] _OriginalFxTime ("Simulation Time", Vector) = (0,0,0,0)
        [HideInInspector] _OriginalFxTimeEnabled ("Use Simulation Time", Float) = 0
        [Toggle] _HGCustomVertexStream ("Use Custom Data", Float) = 0.0
        _MainColor ("MainCol", Color) = (0.5,0.5,0.5,0.5)
        _Opacity ("Opacity", Float) = 1.0
        [Enum(Default RGBA,0,R,1,G,2,B,3,A,4)] _MainTexChannel ("MainTex Channel", Float) = 0.0
        _MainTex ("Maintex", 2D) = "white" {}
        _MainUSpeed ("Main U Speed", Float) = 0.0
        _MainVSpeed ("Main V Speed", Float) = 0.0
        [Enum(Off, 0, On, 4)] _ZTest ("ZTest", Float) = 4.0
        [Enum(Add, 1, AlphaBlend, 10)] _DstBlend ("Alpha Blend Mode", Float) = 1.0
        [Enum(Off,5,On,1)] _PremultiplyAlpha ("Premultiply Alpha", Float) = 5.0
        [Enum(Off, 0, Front, 1, Back, 2)] _CullMode ("Cull Mode", Float) = 0.0
        _BorderWidth ("Border Width", Range(0.0001, 1)) = 0.1
        [Enum(Default R,0,G,1,B,2,A,3)] _DissolvTexChannel ("DissolveTex Channel", Float) = 0.0
        _DissolveTex ("DissolveTex", 2D) = "white" {}
        _Amount ("Amount", Range(0, 1)) = 0.5
        _DissolveUSpeed ("Dissolve U Speed", Float) = 0.0
        _DissolveVSpeed ("Dissolve V Speed", Float) = 0.0
        [Enum(Default RGBA,0,R,1,G,2,B,3,A,4)] _RamTexChannel ("RamTex Channel", Float) = 0.0
        _RamTex ("Ram Texture", 2D) = "white" {}
        [Toggle] _DisturbInfluenceDissolveUV ("Disturb influence Dissolve(UV)", Float) = 0.0
        _DisturbInfluenceMainUV ("Disturb influence Main(UV)", Range(0, 1)) = 1.0
        [Enum(Default R,0,G,1,B,2,A,3)] _DisturbTexChannel ("DisturbTex Channel", Float) = 0.0
        _DisturbTex ("Disturb Texture", 2D) = "black" {}
        _IntensityU ("Disturb Intensity U", Range(0, 2)) = 0.0
        _IntensityV ("Disturb intensity V", Range(0, 2)) = 0.0
        _DisturbUSpeed ("Disturb U Speed", Float) = 0.0
        _DisturbVSpeed ("Disturb V Speed", Float) = 0.0
        _VertexDisturbTex ("Vertex Disturb Tex", 2D) = "black" {}
        _VertexDisturbWeightTex ("Vertex Disturb Weight Tex", 2D) = "white" {}
        _VertexDisturbIntensity ("Vertex Disturb Intensity", Vector) = (0,0,0,0)
        _VertexDisturbUSpeed ("Vertex Disturb U Speed", Float) = 0.0
        _VertexDisturbVSpeed ("Vertex Disturb V Speed", Float) = 0.0
        _NormalDisturb ("Normal Disturb", Float) = 0.0
        _NormalDisturbIntensity ("Normal Disturb Intensity", Float) = 0.0
    }
    SubShader
    {
        Tags { "IgnoreProjector"="true" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Lighting Off
            ZWrite Off
            ZTest [_ZTest]
            Cull [_CullMode]
            Blend [_PremultiplyAlpha] [_DstBlend], Zero OneMinusSrcAlpha
            BlendOp Add
            ColorMask RGBA
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local __ _HGCUSTOMVERTEXSTREAM_ON
            #include "OriginalTrailGlesCommon.cginc"

            float4 _RamTex_ST, _VertexDisturbTex_ST, _VertexDisturbWeightTex_ST;
            sampler2D _RamTex, _VertexDisturbTex, _VertexDisturbWeightTex;
            float _RamTexChannel, _DisturbInfluenceMainUV;
            float4 _VertexDisturbIntensity;
            float _VertexDisturbUSpeed, _VertexDisturbVSpeed, _NormalDisturb, _NormalDisturbIntensity;

            struct vd_appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 uv : TEXCOORD0;
                float4 color : COLOR;
                #if defined(_HGCUSTOMVERTEXSTREAM_ON)
                    float4 customUVAndControls : TEXCOORD1;
                    float2 customDisturbUV : TEXCOORD2;
                #endif
            };

            source_v2f vert(vd_appdata v)
            {
                float4 sourceTime = _OriginalFxTimeEnabled > 0.5 ? _OriginalFxTime : _Time;
                float2 vdUv = v.uv.xy * _VertexDisturbTex_ST.xy + _VertexDisturbTex_ST.zw
                    + frac(float2(_VertexDisturbUSpeed, _VertexDisturbVSpeed) * sourceTime.y);
                float2 vwUv = v.uv.xy * _VertexDisturbWeightTex_ST.xy + _VertexDisturbWeightTex_ST.zw;
                float4 vd = tex2Dlod(_VertexDisturbTex, float4(vdUv, 0, 0));
                float vw = tex2Dlod(_VertexDisturbWeightTex, float4(vwUv, 0, 0)).r;
                float3 displaced = v.vertex.xyz + (vd.rgb * _VertexDisturbIntensity.xyz) * vw;
                if (_NormalDisturb > 0.5)
                    displaced += v.normal * (vd.r * _NormalDisturbIntensity * vw);

                source_appdata sa;
                sa.vertex = float4(displaced, v.vertex.w);
                sa.uv = v.uv;
                sa.color = v.color;
                #if defined(_HGCUSTOMVERTEXSTREAM_ON)
                    sa.customUVAndControls = v.customUVAndControls;
                    sa.customDisturbUV = v.customDisturbUV;
                #endif
                return SourceVertexBase(sa, _RamTex_ST);
            }

            float4 frag(source_v2f i) : SV_Target
            {
                float amount = i.customData.x + _Amount;
                float2 intensity = i.customData.yy + float2(_IntensityU, _IntensityV);
                float4 ram = SourceRGBAChannel(tex2D(_RamTex, i.ramOrWeightDisturbUV.xy), _RamTexChannel);
                float disturbance = SourceScalarChannel(tex2D(_DisturbTex, i.ramOrWeightDisturbUV.zw), _DisturbTexChannel);
                float2 offset = intensity * disturbance;
                float2 mainUV = i.mainDissolveUV.xy + offset * _DisturbInfluenceMainUV;
                float2 dissolveUV = i.mainDissolveUV.zw + offset * _DisturbInfluenceDissolveUV;
                float4 main = SourceRGBAChannel(tex2D(_MainTex, mainUV), _MainTexChannel);
                float4 composed = ram * (main * _MainColor * i.color);
                float dissolve = SourceScalarChannel(tex2D(_DissolveTex, dissolveUV), _DissolvTexChannel);
                return SourceFinalColor(composed, SourceDissolveAlpha(composed, dissolve, amount));
            }
            ENDCG
        }
    }
    Fallback Off
}
