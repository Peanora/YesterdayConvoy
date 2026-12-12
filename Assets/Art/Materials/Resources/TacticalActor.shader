Shader "YesterdayConvoy/Tactical Actor"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        [PerRendererData] _PoseTex ("Adjacent pose", 2D) = "black" {}
        [PerRendererData] _PoseWeight ("Adjacent pose weight", Float) = 0
        [PerRendererData] _PoseUv ("Adjacent pose UV transform", Vector) = (0,0,0,0)
        [PerRendererData] _PoseRect ("Adjacent pose UV bounds", Vector) = (0,0,0,0)
        [PerRendererData] _ContactPulse ("Contact tint and weight", Vector) = (0,0,0,0)
        _Color ("Tint", Color) = (1,1,1,1)
        _EnvironmentTint ("Local ambient tint", Color) = (1,1,1,1)
        _BodyHeight ("Body height", Float) = 1.25
        [HideInInspector] _RendererColor ("RendererColor", Color) = (1,1,1,1)
        [HideInInspector] _Flip ("Flip", Vector) = (1,1,1,1)
        [PerRendererData] _AlphaTex ("External Alpha", 2D) = "white" {}
        [PerRendererData] _EnableExternalAlpha ("Enable External Alpha", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" "DisableBatching"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ ETC1_EXTERNAL_ALPHA
            #include "UnitySprites.cginc"
            fixed4 _EnvironmentTint;
            float _BodyHeight;
            float4 _MainTex_TexelSize;
            sampler2D _PoseTex;
            float _PoseWeight;
            float4 _PoseUv, _PoseRect, _ContactPulse;
            struct actor_v2f
            {
                float4 vertex : SV_POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
                float3 world : TEXCOORD1;
                float plane : TEXCOORD2;
                float bodyHeight : TEXCOORD3;
                float2 poseUv : TEXCOORD4;
            };
            float3 GroundNormal()
            {
                return normalize(float3(UNITY_MATRIX_V[2].x,0,UNITY_MATRIX_V[2].z));
            }
            actor_v2f vert(appdata_t v)
            {
                v2f sprite=SpriteVert(v);
                actor_v2f o;o.vertex=sprite.vertex;o.uv=sprite.texcoord;o.color=sprite.color;
                o.bodyHeight=saturate(v.vertex.y/max(.1,_BodyHeight));
                float4 local=UnityFlipSprite(v.vertex.xyz,_Flip);
                o.world=mul(unity_ObjectToWorld,local).xyz;
                o.poseUv=local.xy*_PoseUv.xy+_PoseUv.zw;
                float3 foot=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
                o.plane=dot(foot-_WorldSpaceCameraPos,GroundNormal());
                return o;
            }

            float4 SamplePremult(float2 uv)
            {
                float4 s = SampleSpriteTexture(uv);
                s.rgb *= s.a;
                return s;
            }

            // Adaptive 2D anime sprite clarity filter:
            // - High-res minified sprites (>1.25 texels/px): 4x rotated-grid supersampling eliminates
            //   shimmering and broken dark outlines on mip-less atlas pages.
            // - Lower-PPU / close-up sprites: contrast-adaptive RCAS line-art sharpening restores
            //   crisp eyes, armor edges and ink linework without overshoot halos.
            float4 SampleCrispActorSprite(float2 uv)
            {
                float2 dx = ddx(uv);
                float2 dy = ddy(uv);
                float2 texel = _MainTex_TexelSize.xy;
                float2 pxTexels = float2(
                    length(float2(dx.x, dy.x)) * _MainTex_TexelSize.z,
                    length(float2(dx.y, dy.y)) * _MainTex_TexelSize.w);
                float footprint = max(pxTexels.x, pxTexels.y);

                float4 center = SamplePremult(uv);
                float4 baseSample = center;

                if (footprint > 1.20)
                {
                    // 4x Rotated-Grid Supersampling (RGSS) keeps thin line art continuous
                    float4 s0 = SamplePremult(uv + dx * 0.375 + dy * 0.125);
                    float4 s1 = SamplePremult(uv - dx * 0.375 - dy * 0.125);
                    float4 s2 = SamplePremult(uv - dx * 0.125 + dy * 0.375);
                    float4 s3 = SamplePremult(uv + dx * 0.125 - dy * 0.375);
                    float4 rgss = (s0 + s1 + s2 + s3) * 0.25;
                    float ssWeight = saturate((footprint - 1.20) / 0.90);
                    baseSample = lerp(center, rgss, ssWeight);
                }

                // Contrast-Adaptive Sharpening (RCAS-inspired) for crisp line art & facial detail
                if (baseSample.a > 0.04)
                {
                    float2 stepUv = max(texel, float2(length(dx), length(dy)) * 0.75);
                    float4 n = SamplePremult(uv + float2(0.0,  stepUv.y));
                    float4 s = SamplePremult(uv + float2(0.0, -stepUv.y));
                    float4 e = SamplePremult(uv + float2( stepUv.x, 0.0));
                    float4 w = SamplePremult(uv + float2(-stepUv.x, 0.0));

                    // Un-premultiply safely inside interior so transparent borders stay halo-free
                    float3 cCol = baseSample.rgb / max(baseSample.a, 1e-4);
                    float3 nCol = n.a > 0.05 ? n.rgb / n.a : cCol;
                    float3 sCol = s.a > 0.05 ? s.rgb / s.a : cCol;
                    float3 eCol = e.a > 0.05 ? e.rgb / e.a : cCol;
                    float3 wCol = w.a > 0.05 ? w.rgb / w.a : cCol;

                    float3 avg = (nCol + sCol + eCol + wCol) * 0.25;
                    float3 mn = min(cCol, min(min(nCol, sCol), min(eCol, wCol)));
                    float3 mx = max(cCol, max(max(nCol, sCol), max(eCol, wCol)));

                    // Stronger sharpening on lower-PPU / near-1:1 sprites, gentler polish on minified sprites
                    float sharpAmt = lerp(0.54, 0.28, saturate((footprint - 0.85) / 1.40));
                    float interior = saturate(min(min(n.a, s.a), min(e.a, w.a)) * 1.4);
                    float3 sharpened = cCol + (cCol - avg) * (sharpAmt * (0.45 + 0.55 * interior));
                    // Soft local range clamp prevents ringing halos around dark ink strokes
                    sharpened = clamp(sharpened, mn * 0.92, min(float3(1.0, 1.0, 1.0), mx * 1.06));
                    baseSample.rgb = sharpened * baseSample.a;

                    // Subtle alpha edge crispness reduces fuzzy sprite silhouettes
                    float aAvg = (n.a + s.a + e.a + w.a) * 0.25;
                    float crispA = saturate(baseSample.a + (baseSample.a - aAvg) * 0.22);
                    baseSample.rgb *= crispA / max(baseSample.a, 1e-4);
                    baseSample.a = crispA;
                }
                return baseSample;
            }

            struct actor_output { fixed4 color : SV_Target; float depth : SV_Depth; };
            actor_output frag(actor_v2f i)
            {
                actor_output o;
                fixed4 shade=i.color;
                shade.rgb*=lerp(_EnvironmentTint.rgb,fixed3(1,1,1),i.bodyHeight);
                float4 pixel=SampleCrispActorSprite(i.uv);
                if(_PoseWeight>0)
                {
                    fixed4 pose=tex2D(_PoseTex,clamp(i.poseUv,_PoseRect.xy,_PoseRect.zw));
                    fixed2 inside=step(_PoseRect.xy,i.poseUv)*step(i.poseUv,_PoseRect.zw);
                    pose.a*=inside.x*inside.y;
                    pose.rgb*=pose.a;
                    pixel=lerp(pixel,pose,_PoseWeight);
                }
                fixed3 bodyColor=pixel.rgb*shade.rgb;
                bodyColor=lerp(bodyColor,max(bodyColor,_ContactPulse.rgb*pixel.a),_ContactPulse.a);
                o.color=fixed4(bodyColor*shade.a,pixel.a*shade.a);
                // Draw an undistorted billboard, but test depth on the vertical plane at its feet.
                // This prevents a high tile slicing through the middle of a camera-facing card.
                float3 ray=i.world-_WorldSpaceCameraPos;
                float3 upright=_WorldSpaceCameraPos+ray*(i.plane/dot(ray,GroundNormal()));
                float4 clip=UnityWorldToClipPos(upright);o.depth=clip.z/clip.w;
                #if defined(SHADER_API_GLCORE) || defined(SHADER_API_GLES) || defined(SHADER_API_GLES3)
                    o.depth=o.depth*.5+.5;
                #endif
                return o;
            }
            ENDCG
        }
    }
}
