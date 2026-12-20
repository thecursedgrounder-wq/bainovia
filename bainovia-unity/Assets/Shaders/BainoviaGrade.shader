Shader "Hidden/BainoviaGrade"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Vignette ("Vignette", Range(0, 1)) = 0.52
        _Contrast ("Contrast", Range(0.5, 1.5)) = 1.08
        _Saturation ("Saturation", Range(0, 1.5)) = 0.86
        _Tint ("Tint", Color) = (0.90, 0.96, 1.08, 1)
        _Lift ("Lift", Color) = (0.002, 0.005, 0.012, 1)
        _ShadowTint ("Shadow Tint", Color) = (0.10, 0.22, 0.48, 0.35)
        _Grain ("Grain", Range(0, 0.1)) = 0.014
    }

    SubShader
    {
        Cull Off
        ZWrite Off
        ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float _Vignette;
            float _Contrast;
            float _Saturation;
            fixed4 _Tint;
            fixed4 _Lift;
            fixed4 _ShadowTint;
            float _Grain;

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);

                // Cool-shadow / neutral-highlight grade, then lift and tint.
                float luma = dot(c.rgb, float3(0.299, 0.587, 0.114));
                c.rgb = lerp(float3(luma, luma, luma), c.rgb, _Saturation);
                c.rgb = (c.rgb - 0.5) * _Contrast + 0.5;

                // Split tone: darks drift to deep storm blue, brights stay cold
                // neutral, so shadow sides of snow and fur read blue, not grey.
                float shadowMask = saturate(1.0 - luma * 1.6);
                c.rgb += _ShadowTint.rgb * shadowMask * _ShadowTint.a;
                c.rgb += _Lift.rgb;
                c.rgb *= _Tint.rgb;

                // Soft radial vignette: bright camp/hero centre, darker corners.
                float2 d = i.uv - 0.5;
                float vig = 1.0 - smoothstep(0.34, 0.78, length(d) * 1.28);
                c.rgb *= lerp(1.0, vig, _Vignette);

                // Very light animated grain breaks up flat snow gradients.
                float2 px = i.uv * _ScreenParams.xy + _Time.y * float2(37.0, 17.0);
                float n = frac(sin(dot(px, float2(12.9898, 78.233))) * 43758.5453);
                c.rgb += (n - 0.5) * _Grain;

                return fixed4(saturate(c.rgb), c.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
