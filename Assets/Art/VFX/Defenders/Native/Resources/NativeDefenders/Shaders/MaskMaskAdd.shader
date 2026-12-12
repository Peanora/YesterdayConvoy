Shader "YesterdayConvoyProbe/OriginalMaskAdd"
{
    Properties
    {
        [HideInInspector] _OriginalFxTime ("Simulation Time", Vector) = (0,0,0,0)
        [HideInInspector] _OriginalFxTimeEnabled ("Use Simulation Time", Float) = 0
        _TintColor ("Tint Color", Color) = (0.5,0.5,0.5,0.5)
        _MainTex ("MainTex", 2D) = "white" {}
        _MaskTex ("MaskTex", 2D) = "white" {}
        _AddTex ("AddTex", 2D) = "black" {}
        _AddFactor ("AddFactor", Range(0, 2)) = 0.0
        [Enum(Off, 0, On, 4)] _ZTest ("ZTest", Float) = 4.0
    }
    SubShader
    {
        Tags { "IgnoreProjector"="true" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Lighting Off
            ZClip On
            ZTest [_ZTest]
            ZWrite Off
            Cull Off
            Blend SrcAlpha One, Zero OneMinusSrcAlpha
            BlendOp Add, Add
            ColorMask RGBA
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex, _MaskTex, _AddTex;
            float4 _MainTex_ST, _MaskTex_ST, _AddTex_ST;
            float4 _TintColor;
            float _AddFactor;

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
                float2 maskUv : TEXCOORD1;
                float2 addUv : TEXCOORD2;
                float4 color : COLOR;
            };
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.mainUv = TRANSFORM_TEX(v.uv, _MainTex);
                o.maskUv = TRANSFORM_TEX(v.uv, _MaskTex);
                o.addUv = TRANSFORM_TEX(v.uv, _AddTex);
                o.color = v.color * _TintColor * 2.0;
                return o;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 main = tex2D(_MainTex, i.mainUv);
                float4 mask = tex2D(_MaskTex, i.maskUv);
                float4 addT = tex2D(_AddTex, i.addUv);
                float m = max(mask.r, mask.a);
                float4 col = main * i.color;
                col.rgb += addT.rgb * _AddFactor * i.color.rgb;
                col.a = saturate(col.a * m);
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
