Shader "Hidden/YesterdayConvoy/BossOpening"
{
    Properties
    {
        _MainTex ("Canvas", 2D) = "white" {}
        _Stage ("Snow mountain", 2D) = "black" {}
        _Portrait ("Portrait", 2D) = "white" {}
        _Panel ("Title panel", 2D) = "black" {}
        _SlitBacking ("Close-up background", 2D) = "black" {}
        _Header ("Boss heading", 2D) = "white" {}
        _Title ("Name", 2D) = "white" {}
        _Place ("Blue Ice Valley", 2D) = "white" {}
        _PortraitSize ("Portrait size", Vector) = (1276,1391,0,0)
        _TitleSize ("Title size", Vector) = (426,112,0,0)
        _CloseUpCenters ("Detail and eye points in the source image", Vector) = (330,340,740,167)
        _CloseUpScales ("Detail and eye zoom", Vector) = (3.12,.25,2.89,.33)
        _CloseUpScreen ("Detail and eye screen position", Vector) = (700,350,727,352)
        _PortraitPose ("Portrait screen position and scale", Vector) = (104,17,1.18,0)
        _Matte ("Board matte", Color) = (.03137,.07059,.12549,1)
        _Accent ("Air and edge light", Color) = (.74510,.87843,.96471,1)
        _OpeningTime ("Opening time", Float) = 0
        _IceLabel ("Use Blue Ice Valley label", Float) = 0
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _Stage, _Portrait, _Panel, _SlitBacking, _Header, _Title, _Place;
            float4 _PortraitSize, _TitleSize, _CloseUpCenters, _CloseUpScales, _CloseUpScreen, _PortraitPose, _Matte, _Accent;
            float _OpeningTime, _IceLabel;
            static const float2 Canvas = float2(1280, 720);

            struct Varyings
            {
                float4 position : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(appdata_img input)
            {
                Varyings output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.uv = input.texcoord;
                return output;
            }

            float EaseOut(float value)
            {
                float remain = 1 - saturate(value);
                return 1 - remain * remain * remain;
            }

            float4 Paint(float3 color, float alpha)
            {
                return float4(color * alpha, alpha);
            }

            float4 Over(float4 below, float4 above)
            {
                return above + below * (1 - above.a);
            }

            float4 SampleLayer(sampler2D source, float2 pos, float2 corner, float2 size)
            {
                float2 uv = (pos - corner) / size;
                float inside = step(0, uv.x) * step(0, uv.y) * step(uv.x, 1) * step(uv.y, 1);
                float4 art = tex2D(source, float2(uv.x, 1 - uv.y));
                return Paint(art.rgb, art.a * inside);
            }

            float RandomCell(float2 cell)
            {
                return frac(sin(dot(cell, float2(127.1, 311.7))) * 43758.5453);
            }

            float SnowDrift(float2 pos, float time, float spacing, float speed, float length)
            {
                float2 moving = pos - float2(1, -.31) * time * speed;
                float2 cell = floor(moving / spacing);
                float random = RandomCell(cell);
                float2 offset = frac(moving / spacing) * spacing - spacing * float2(.32 + .3 * random, .5);
                return (1 - smoothstep(.2, 1.2, abs(offset.y + .31 * offset.x))) *
                    (1 - smoothstep(length * .7, length, abs(offset.x))) * random * .43;
            }

            float DriftingSnow(float2 pos, float time)
            {
                return SnowDrift(pos, time, 91, 83, 4) + SnowDrift(pos + 17, time, 126, 182, 7);
            }

            float4 CloseUp(float4 overBoard, float2 pos, float time)
            {
                bool eye = time >= .635;
                float drift = smoothstep(.70, 1.56, time);
                float slit = eye ? EaseOut((time - .632) / .097) : EaseOut((time - .33) / .10);
                float slitHeight = eye ? 181 * slit + 16 * drift : 146 * slit;
                float center = eye ? 359 - 7 * drift : 359;
                float slope = eye ? -.134 : -.145;
                float edge = slitHeight * .5 - abs(pos.y - center - slope * (pos.x - 640));
                float sides = saturate((pos.x - 65) / 65) * saturate((1240 - pos.x) / 65);
                float shape = min(saturate((edge + 4) / 9), sides) * slit;

                float scale = eye ? _CloseUpScales.z + _CloseUpScales.w * drift :
                    _CloseUpScales.x - _CloseUpScales.y * smoothstep(.39, .63, time);
                float2 centerOnScreen = eye ? _CloseUpScreen.zw - float2(34, 14) * drift : _CloseUpScreen.xy;
                float2 centerOnArt = eye ? _CloseUpCenters.zw : _CloseUpCenters.xy;
                float2 topLeft = centerOnScreen - centerOnArt * scale;
                float4 detail = SampleLayer(_SlitBacking, pos, 0, Canvas);
                if (eye) detail = Over(detail, Paint(_Matte.rgb, .031));
                detail = Over(detail, SampleLayer(_Portrait, pos, topLeft, _PortraitSize.xy * scale));
                float4 result = Over(overBoard, detail * shape);
                return Over(result, Paint(_Accent.rgb, exp(-abs(edge) / 2.5) * sides * slit * .62));
            }

            float4 Label(sampler2D art, float2 pos, float2 corner, float2 size, float alpha)
            {
                corner.x -= 29 * (1 - alpha);
                return SampleLayer(art, pos, corner, size) * alpha;
            }

            float4 PortraitCard(float2 pos, float time)
            {
                float entrance = EaseOut((time - 1.48) / .34);
                float settle = smoothstep(1.69, 2.69, time);
                float scale = _PortraitPose.z * (1 - .028814 * EaseOut((time - 1.58) / .43) + .010169 * settle);
                float2 corner = _PortraitPose.xy + (1 - entrance) * float2(124, 9) - settle * float2(7, 4);
                float2 size = scale * _PortraitSize.xy;
                float4 stage = SampleLayer(_Stage, pos, 0, Canvas);
                float shadow = SampleLayer(_Portrait, pos, corner + float2(7, 9), size).a;
                stage = Over(stage, Paint(float3(8, 21, 36) / 255, shadow * .45));
                stage = Over(stage, SampleLayer(_Portrait, pos, corner, size));
                stage = Over(stage, SampleLayer(_Panel, pos, 0, Canvas));
                stage = Over(stage, Paint(_Accent.rgb, DriftingSnow(pos, time) * .65));
                stage = Over(stage, Label(_Header, pos, float2(116, 244), float2(182, 44), EaseOut((time - 1.63) / .19)));
                stage = Over(stage, Label(_Title, pos, float2(111, 292), _TitleSize.xy, EaseOut((time - 1.68) / .25)));
                if (_IceLabel > .5)
                    stage = Over(stage, Label(_Place, pos, float2(117, 419), float2(288, 44), smoothstep(1.86, 2.03, time)));
                return stage;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 pos = float2(input.uv.x, 1 - input.uv.y) * Canvas;
                float time = _OpeningTime;
                float snow = DriftingSnow(pos, time);
                if (time >= 3.35)
                    return Paint(_Accent.rgb, snow * .53 * (1 - smoothstep(3.18, 3.65, time)));

                if (time < 1.74)
                {
                    float4 overBoard = Paint(_Matte.rgb, .84 * smoothstep(.11, .48, time));
                    overBoard = Over(overBoard, Paint(_Accent.rgb, snow * .47 * smoothstep(.07, .39, time)));
                    if (time >= .33)
                        overBoard = CloseUp(overBoard, pos, time);
                    if (time < 1.48)
                        return overBoard;

                    float revealEdge = 1510 - 1695 * smoothstep(1.48, 1.74, time);
                    float revealDistance = pos.x + (pos.y - 360) * .38 - revealEdge;
                    overBoard = Over(overBoard, PortraitCard(pos, time) * saturate((revealDistance + 38) / 76));
                    return Over(overBoard, Paint(_Accent.rgb, exp(-abs(revealDistance) / 9) * .56));
                }

                float4 card = PortraitCard(pos, time);
                if (time < 2.80)
                    return card;
                float sweep = smoothstep(2.80, 3.35, time);
                float sweepEdge = -280 + 1820 * sweep;
                float sweepDistance = pos.x + .42 * (pos.y - 360) - sweepEdge;
                float bank = smoothstep(0, 1, min(sweep * 6, (1 - sweep) * 5));
                float hazeOffset = (sweepDistance + 17) / 118;
                float haze = exp(-hazeOffset * hazeOffset) * bank;
                card *= saturate((sweepDistance + 53) / 106);
                card = Over(card, Paint(_Accent.rgb, haze * .52));
                float streaks = SnowDrift(pos, time - 2.80, 55, 720, 27);
                return Over(card, Paint(_Accent.rgb, saturate(streaks * haze + snow * .7)));
            }
            ENDCG
        }
    }
    Fallback Off
}
