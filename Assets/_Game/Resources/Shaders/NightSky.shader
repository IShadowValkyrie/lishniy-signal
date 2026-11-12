Shader "Signal/NightSky"
{
    Properties
    {
        _MainTex ("Original panorama", 2D) = "black" {}
        _CleanSky ("Moonless sky plate", 2D) = "black" {}
        _TimeAdvance ("Two-hour advance", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex, _CleanSky;
            float _TimeAdvance;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float3 original = tex2D(_MainTex, uv).rgb;
                if (_TimeAdvance < .001) return fixed4(original, 1);
                const float2 origin = float2(.25, .87);
                float2 center = lerp(origin, float2(.62, .82), _TimeAdvance);
                // Repair only the old moon/glow area. Mountains and station remain pixel-identical.
                float oldDistance = length((uv - origin) * float2(2, 1));
                float repair = 1 - smoothstep(.08, .14, oldDistance);
                float3 background = lerp(original, tex2D(_CleanSky, uv).rgb, repair);
                float2 delta = uv - center;
                float distance = length(delta * float2(2, 1));
                float disc = 1 - smoothstep(.031, .035, distance);
                float3 moon = tex2D(_MainTex, origin + delta).rgb;
                float halo = exp(-distance * distance / .0025) * (1 - disc);
                return fixed4(lerp(background, moon, disc) + float3(.005, .008, .013) * halo, 1);
            }
            ENDCG
        }
    }
}
