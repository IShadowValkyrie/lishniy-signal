Shader "Signal/LampOpal"
{
    Properties
    {
        _Color ("Opal glass", Color) = (0.95,0.85,0.68,1)
        [HDR] _EmissionColor ("Glow", Color) = (1.15,0.95,0.6,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        struct Input { float3 worldPos; float3 worldNormal; };
        fixed4 _Color;
        half4 _EmissionColor;
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            half facing=saturate(dot(normalize(_WorldSpaceCameraPos-IN.worldPos),normalize(IN.worldNormal)));
            o.Albedo=_Color.rgb*.45;
            o.Metallic=0;
            o.Smoothness=.34;
            // A frosted bulb remains a curved volume even when lit; no flat emissive disk.
            o.Emission=_EmissionColor.rgb*(.28+.52*pow(facing,.65));
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Standard"
}
