Shader "YesterdayConvoyProbe/OriginalDisturbOrigin"
{
    Properties
    {
        [HideInInspector] _OriginalFxTime ("Simulation Time", Vector) = (0,0,0,0)
        [HideInInspector] _OriginalFxTimeEnabled ("Use Simulation Time", Float) = 0
        _MainTex ("MainTex", 2D) = "white" {}
        _DisturTex ("DisturTex", 2D) = "black" {}
        _MainColor ("MainColor", Color) = (0.5,0.5,0.5,0.5)
        _IntensityU ("IntensityU", Range(0, 2)) = 0.0
        _IntensityV ("IntensityV", Range(0, 2)) = 0.0
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("SrcBlend", Float) = 5.0
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("DstBlend", Float) = 1.0
        [Enum(Off, 0, On, 4)] _ZTest ("ZTest", Float) = 4.0
        [Enum(Off, 0, Front, 1, Back, 2)] _CullMode ("CullMode", Float) = 0.0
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
            Blend [_SrcBlend] [_DstBlend], Zero OneMinusSrcAlpha
            BlendOp Add
            ColorMask RGBA
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_ST;
            sampler2D _DisturTex;
            float4 _DisturTex_ST;
            float4 _MainColor;
            float _IntensityU;
            float _IntensityV;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 mainUv : TEXCOORD0;
                float2 distUv : TEXCOORD1;
                float4 color : COLOR;
            };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.mainUv = TRANSFORM_TEX(v.uv, _MainTex);
                o.distUv = TRANSFORM_TEX(v.uv, _DisturTex);
                o.color = v.color * _MainColor * 2.0;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float2 d = tex2D(_DisturTex, i.distUv).rg;
                float2 uv = i.mainUv + float2(d.x * _IntensityU, d.y * _IntensityV);
                float4 col = tex2D(_MainTex, uv) * i.color;
                col.a = saturate(col.a);
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
