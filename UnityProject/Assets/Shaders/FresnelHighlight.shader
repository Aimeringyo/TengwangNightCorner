Shader "Tengwang/FresnelHighlight"
{
    Properties
    {
        _Color ("Base Color", Color) = (0.6, 0.25, 0.12, 1)
        _Metallic ("Metallic", Range(0, 1)) = 0.1
        _Smoothness ("Smoothness", Range(0, 1)) = 0.55
        _RimColor ("Rim Color", Color) = (1.0, 0.55, 0.16, 1)
        _RimPower ("Rim Power", Range(1, 8)) = 3.2
        _RimIntensity ("Rim Intensity", Range(0, 3)) = 0.85
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" }
        LOD 200

        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0

        fixed4 _Color;
        half _Metallic;
        half _Smoothness;
        fixed4 _RimColor;
        half _RimPower;
        half _RimIntensity;

        struct Input
        {
            float3 viewDir;
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            o.Albedo = _Color.rgb;
            o.Metallic = _Metallic;
            o.Smoothness = _Smoothness;

            half fresnel = 1.0 - saturate(dot(normalize(IN.viewDir), o.Normal));
            fresnel = pow(fresnel, _RimPower);
            o.Emission = _RimColor.rgb * fresnel * _RimIntensity;
            o.Alpha = 1.0;
        }
        ENDCG
    }

    FallBack "Diffuse"
}
