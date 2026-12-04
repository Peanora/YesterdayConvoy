Shader "YesterdayConvoy/Painted Surroundings"
{
    Properties
    {
        _Color ("Scenery palette", Color) = (1,1,1,1)
        _MainTex ("Painted material study", 2D) = "white" {}
        _WorldScale ("Texture repeats per world unit", Range(.08,2)) = .5
        _Glossiness ("Smoothness", Range(0,1)) = .14
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface Paint Standard
        #pragma target 3.0

        sampler2D _MainTex;
        fixed4 _Color;
        half _WorldScale, _Glossiness;

        struct Input
        {
            float3 worldPos;
            float3 worldNormal;
        };

        void Paint(Input input, inout SurfaceOutputStandard output)
        {
            float3 coordinates = input.worldPos * _WorldScale;
            float3 weights = pow(abs(input.worldNormal), 4);
            weights /= max(weights.x + weights.y + weights.z, .0001);
            fixed3 tone = tex2D(_MainTex, coordinates.zy).rgb * weights.x
                        + tex2D(_MainTex, coordinates.xz).rgb * weights.y
                        + tex2D(_MainTex, coordinates.xy).rgb * weights.z;
            output.Albedo = tone * _Color.rgb;
            output.Smoothness = _Glossiness;
            output.Alpha = 1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
