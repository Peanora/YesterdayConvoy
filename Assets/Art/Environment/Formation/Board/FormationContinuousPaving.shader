Shader "YesterdayConvoy/Formation Continuous Paving"
{
    Properties
    {
        _MainTex ("Board paving", 2D) = "white" {}
        [HideInInspector] _PavingWorldRect ("Stationary apron projection", Vector) = (0,0,0,0)
        [HideInInspector] _PopulationPaintAtlas ("Population paint coverage", 2D) = "black" {}
        [HideInInspector] _PopulationPaintRect ("Paint area (world XZ)", Vector) = (0,0,0,0)
        [HideInInspector] _PopulationPaintPigment ("Paint pigment", Color) = (.69,.63,.54,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "FormationPopulationPaint.cginc"

            sampler2D _MainTex;
            float4 _PavingWorldRect;
            struct Attributes
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Interpolators
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 world : TEXCOORD1;
                half up : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            Interpolators Vert(Attributes v)
            {
                Interpolators o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.up = UnityObjectToWorldNormal(v.normal).y;
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 Frag(Interpolators i) : SV_Target
            {
                float2 uv = i.uv;
                if (_PavingWorldRect.z > 0)
                    uv = (i.world.xz - _PavingWorldRect.xy) * _PavingWorldRect.zw;
                fixed3 albedo = tex2D(_MainTex, uv).rgb;
                fixed direct = lerp(.79, 1.0, SHADOW_ATTENUATION(i));
                fixed3 ground = albedo * direct * lerp(.82, 1.0, saturate(i.up));
                return fixed4(ApplyPopulationPaint(i.world.xz, i.up, ground), 1.0);
            }
            ENDCG
        }
    }
}
