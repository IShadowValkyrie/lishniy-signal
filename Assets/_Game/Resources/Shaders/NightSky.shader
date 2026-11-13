Shader "Signal/NightSky"
{
    Properties
    {
        _MainTex ("Moonless mountain and relay panorama", 2D) = "black" {}
        _MoonTex ("Original moon source", 2D) = "black" {}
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
            sampler2D _MainTex, _MoonTex;
            float _TimeAdvance;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv=i.uv;
                float3 background=tex2D(_MainTex,uv).rgb;
                const float2 origin=float2(.25,.87);
                float2 center=lerp(origin,float2(.62,.82),_TimeAdvance);
                float2 delta=uv-center;
                float distance=length(delta*float2(2,1));
                float disc=1-smoothstep(.031,.035,distance);
                float3 moon=tex2D(_MoonTex,origin+delta).rgb;
                float halo=exp(-distance*distance/.0025)*(1-disc);
                // The scenery is one immutable plate; only the moon layer moves with time.
                return fixed4(lerp(background,moon,disc)+float3(.005,.008,.013)*halo,1);
            }
            ENDCG
        }
    }
}
