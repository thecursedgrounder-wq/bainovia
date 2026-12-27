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
        _AuroraStrength ("Aurora Strength", Range(0, 1)) = 0.55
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
            float _AuroraStrength;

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

                // Storm-night aurora curtains. The fixed 46-degree ARPG camera
                // looks down at the snowfield, so a world-space sky/aurora dome
                // is never inside the frustum. Painting two slow, striated
                // ribbons into the top band of the frame gives the Dreamloop
                // aurora presence from the gameplay camera without touching
                // the camera defaults, UI or the play area.
                float t = _Time.y;
                // Target v2: aurora curtains hug the top band (top ~20% rows).
                // The mint-cyan ribbon sweeps across the top strip up to the right
                // (over the river's top end like the v2 target picture) while the
                // violet ribbon stays over the snow / blue side; below the top
                // strip the sand half at top-right stays warm (red half R > G > B).
                float topMask = smoothstep(0.78, 0.93, i.uv.y);
                float side1 = 1.0 - smoothstep(0.56, 0.86, i.uv.x);
                float side2 = 1.0 - smoothstep(0.38, 0.62, i.uv.x);
                float y1 = 0.888 + 0.032 * sin(i.uv.x * 4.8 + t * 0.045) + 0.015 * sin(i.uv.x * 12.0 - t * 0.08);
                float d1 = abs(i.uv.y - y1);
                float ribbon1 = exp(-(d1 * d1) / (0.070 * 0.070));
                float rays1 = saturate(0.30 + 0.70 * sin(i.uv.x * 78.0 + 3.4 * sin(i.uv.x * 8.0 + t * 0.10)));
                rays1 *= rays1;
                // Slow brightness clusters keep the rays from reading as an
                // even barcode across the frame: some columns flare, others fade.
                float clump1 = 0.68 + 0.32 * saturate(sin(i.uv.x * 9.5 + 0.6 + t * 0.03) * 0.5 + 0.5);
                float y2 = 0.850 + 0.024 * sin(i.uv.x * 3.9 + 1.7 - t * 0.04) + 0.012 * sin(i.uv.x * 10.0 + t * 0.07);
                float d2 = abs(i.uv.y - y2);
                float ribbon2 = exp(-(d2 * d2) / (0.040 * 0.040));
                float rays2 = saturate(0.30 + 0.70 * sin(i.uv.x * 64.0 - 2.8 * sin(i.uv.x * 6.5 - t * 0.08) + 1.3));
                rays2 *= rays2;
                float clump2 = 0.45 + 0.55 * saturate(sin(i.uv.x * 8.0 + 2.1 - t * 0.025) * 0.5 + 0.5);
                float3 auroraCol = float3(0.10, 0.92, 0.82) * ribbon1 * rays1 * clump1 * 3.00 * side1
                                 + float3(0.55, 0.36, 1.00) * ribbon2 * rays2 * clump2 * 1.40 * side2;
                float glowMask = smoothstep(0.89, 1.0, i.uv.y) * (1.0 - 0.4 * smoothstep(0.55, 0.95, i.uv.x));
                float3 glowCol = float3(0.20, 0.46, 0.95) * glowMask * 0.42;
                c.rgb += (auroraCol * topMask + glowCol) * _AuroraStrength;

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
