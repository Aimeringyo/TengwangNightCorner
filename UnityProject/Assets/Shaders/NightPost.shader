Shader "Hidden/Tengwang/NightPost"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Vignette ("Vignette", Range(0, 2)) = 0.55
        _Contrast ("Contrast", Range(0.5, 1.5)) = 1.08
        _Saturation ("Saturation", Range(0.5, 1.5)) = 1.05
        _Exposure ("Exposure", Range(0.5, 2.0)) = 1.05
        _GlowThreshold ("Glow Threshold", Range(0.2, 2.0)) = 0.75
        _GlowIntensity ("Glow Intensity", Range(0, 2)) = 0.55
        _WarmTint ("Warm Tint", Color) = (1.03, 0.98, 0.91, 1)
        _CoolTint ("Cool Tint", Color) = (0.92, 0.98, 1.06, 1)
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Vignette;
            float _Contrast;
            float _Saturation;
            float _Exposure;
            float _GlowThreshold;
            float _GlowIntensity;
            fixed4 _WarmTint;
            fixed4 _CoolTint;

            float Luma(float3 color)
            {
                return dot(color, float3(0.2126, 0.7152, 0.0722));
            }

            float3 SampleGlow(float2 uv)
            {
                float2 px = _MainTex_TexelSize.xy;
                float3 glow = 0;
                const float2 offsets[8] = {
                    float2( 1.0,  0.0), float2(-1.0,  0.0),
                    float2( 0.0,  1.0), float2( 0.0, -1.0),
                    float2( 2.0,  2.0), float2(-2.0,  2.0),
                    float2( 2.0, -2.0), float2(-2.0, -2.0)
                };
                for (int i = 0; i < 8; i++)
                {
                    float3 s = tex2D(_MainTex, uv + offsets[i] * px * 2.2).rgb;
                    float l = Luma(s);
                    glow += s * saturate((l - _GlowThreshold) * 2.0);
                }
                return glow / 8.0;
            }

            fixed4 frag(v2f_img i) : SV_Target
            {
                float3 color = tex2D(_MainTex, i.uv).rgb;
                color += SampleGlow(i.uv) * _GlowIntensity;
                color *= _Exposure;

                // ACES filmic approximation.
                color = (color * (2.51 * color + 0.03)) /
                        (color * (2.43 * color + 0.59) + 0.14);
                color = saturate(color);

                float l = Luma(color);
                color = lerp(l.xxx, color, _Saturation);
                color = (color - 0.5) * _Contrast + 0.5;
                color = lerp(_CoolTint.rgb, _WarmTint.rgb, saturate(l * 1.15)) * color;

                float2 d = i.uv - 0.5;
                float vig = saturate(1.0 - dot(d, d) * _Vignette * 2.0);
                color *= vig;
                return fixed4(saturate(color), 1.0);
            }
            ENDCG
        }
    }
}
