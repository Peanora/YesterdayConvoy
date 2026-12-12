Shader "YesterdayConvoy/FormationCombatPostProcess"
{
    Properties
    {
        _MainTex ("Source", 2D) = "black" {}
        _BloomTex ("Bloom", 2D) = "black" {}
    }

    CGINCLUDE
    #include "UnityCG.cginc"

    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _BloomTex;

    float4 _BloomParams;     // x: threshold, y: softKnee, z: intensity, w: chromaWeight
    float4 _Atmosphere;      // x: dimAmount (0..0.35), y: vignette (0..0.4), z: scatter, w: activeWeight (0..1)
    float4 _AccentColor;     // rgb: subtle tint, a: tint strength (0..0.18)

    struct v2f
    {
        float4 pos : SV_POSITION;
        float2 uv  : TEXCOORD0;
    };

    v2f vert(appdata_img v)
    {
        v2f o;
        o.pos = UnityObjectToClipPos(v.vertex);
        o.uv = v.texcoord;
        return o;
    }

    // Pass 0: Chroma-weighted selective bright prefilter.
    // Vivid luminous VFX (flames, cyan/gold holy light, crimson energy, lasers) bloom richly
    // while neutral warm-grey/sandstone terrain tiles stay crisp and untouched.
    float4 fragPrefilter(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy * 0.5;
        float3 c0 = saturate(tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb);
        float3 c1 = saturate(tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb);
        float3 c2 = saturate(tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb);
        float3 c3 = saturate(tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb);
        float3 c = (c0 + c1 + c2 + c3) * 0.25;

        float peak = max(c.r, max(c.g, c.b));
        float valley = min(c.r, min(c.g, c.b));
        float chroma = peak - valley;
        float br = peak + chroma * _BloomParams.w;

        float threshold = _BloomParams.x;
        float knee = max(0.02, threshold * _BloomParams.y);
        float soft = clamp(br - threshold + knee, 0.0, 2.0 * knee);
        soft = (soft * soft) / (4.0 * knee + 1e-5);
        float contrib = max(soft, br - threshold) / max(br, 1e-5);
        // Slightly boost bloom color saturation so glow halos stay vivid rather than chalky white
        float luma = dot(c, float3(0.2126, 0.7152, 0.0722));
        float3 vivid = lerp(float3(luma, luma, luma), c, 1.24);
        return float4(max(vivid, 0.0) * saturate(contrib), 1.0);
    }

    // Pass 1: Dual-Kawase Downsample (5-tap weighted)
    float4 fragDownsample(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy;
        float3 sum = tex2D(_MainTex, i.uv).rgb * 4.0;
        sum += tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb;
        return float4(sum * 0.125, 1.0);
    }

    // Pass 2: Dual-Kawase Upsample (8-tap tent filter)
    float4 fragUpsample(v2f i) : SV_Target
    {
        float2 d = _MainTex_TexelSize.xy * _Atmosphere.z;
        float3 sum = 0;
        sum += tex2D(_MainTex, i.uv + float2(-d.x * 2.0, 0.0)).rgb;
        sum += tex2D(_MainTex, i.uv + float2( d.x * 2.0, 0.0)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(0.0, -d.y * 2.0)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(0.0,  d.y * 2.0)).rgb;
        sum += tex2D(_MainTex, i.uv + float2(-d.x, -d.y)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2( d.x, -d.y)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2(-d.x,  d.y)).rgb * 2.0;
        sum += tex2D(_MainTex, i.uv + float2( d.x,  d.y)).rgb * 2.0;
        return float4(sum * (1.0 / 12.0), 1.0);
    }

    // Soft highlight shoulder: keeps midtones [0..0.80] completely faithful while preventing
    // additive bloom from clipping harshly to flat white.
    float3 SoftHighlightShoulder(float3 c)
    {
        const float start = 0.80;
        float peak = max(c.r, max(c.g, c.b));
        if (peak <= start) return c;
        float over = peak - start;
        float compressed = start + (1.0 - start) * (over / (over + (1.0 - start) * 1.45));
        float3 mapped = c * (compressed / max(peak, 1e-5));
        float hotCore = saturate((peak - 1.35) * 0.14);
        return lerp(mapped, float3(compressed, compressed, compressed), hotCore);
    }

    // Pass 3: Final composite (battlefield dim + vignette + vivid selective bloom + soft shoulder)
    float4 fragComposite(v2f i) : SV_Target
    {
        float4 src = tex2D(_MainTex, i.uv);
        float weight = saturate(_Atmosphere.w);
        if (weight <= 0.001) return src;

        float3 baseCol = saturate(src.rgb);
        float3 bloom = max(tex2D(_BloomTex, i.uv).rgb, 0.0);

        // Protect luminous VFX highlights when dimming the terrain behind flagship ultimates
        float peak = max(baseCol.r, max(baseCol.g, baseCol.b));
        float valley = min(baseCol.r, min(baseCol.g, baseCol.b));
        float vfxProtect = saturate((peak + (peak - valley) * 0.25 - 0.72) * 2.6);
        float dimFactor = 1.0 - _Atmosphere.x * weight * (1.0 - vfxProtect * 0.88);
        float3 col = baseCol * dimFactor;

        // Subtle atmospheric color wash during high-tier ultimates
        float accentStrength = _AccentColor.a * weight * (1.0 - vfxProtect * 0.75);
        col = lerp(col, col * _AccentColor.rgb * 1.28, accentStrength);

        // Soft edge vignette focuses attention on the active fighting zone
        float2 centered = i.uv * 2.0 - 1.0;
        float distSq = dot(centered * float2(0.84, 1.0), centered * float2(0.84, 1.0));
        float vig = 1.0 - saturate(distSq * _Atmosphere.y * weight);
        col *= vig;

        // Layer vivid bloom halo above dimmed scene (screen-additive hybrid prevents harsh blowouts)
        float3 glow = bloom * (_BloomParams.z * weight);
        col = col + glow * (1.0 - col * 0.28);

        col = lerp(saturate(col), SoftHighlightShoulder(col), weight);
        return float4(col, src.a);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragPrefilter
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragDownsample
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragUpsample
            ENDCG
        }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment fragComposite
            ENDCG
        }
    }
}
