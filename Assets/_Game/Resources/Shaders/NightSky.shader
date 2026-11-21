Shader "Signal/NightSky"
{
    Properties
    {
        _MainTex ("Moonless mountain and relay panorama", 2D) = "black" {}
        _PanoramaAspect ("Panorama aspect", Float) = 2
        _FrameColor ("Side margins", Color) = (.025,.03,.04,1)
        _LaterTex ("Artist panorama after two hours", 2D) = "black" {}
        _MoonTex ("Original moon source", 2D) = "black" {}
        _TimeAdvance ("Two-hour advance", Range(0,1)) = 0
        _EmbeddedMoon ("Moon already painted in background", Float) = 0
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
            sampler2D _MainTex, _MoonTex, _LaterTex;
            float _TimeAdvance, _PanoramaAspect, _EmbeddedMoon;
            float4 _MainTex_ST;
            fixed4 _FrameColor;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv=i.uv*_MainTex_ST.xy+_MainTex_ST.zw;
                float inside=step(0,uv.x)*step(uv.x,1)*step(0,uv.y)*step(uv.y,1);
                float3 background=tex2D(_MainTex,uv).rgb;
                if(_EmbeddedMoon>.5)
                {
                    // The time jump switches the artist plates; never overlay a second moon.
                    if(_TimeAdvance>.5)background=tex2D(_LaterTex,uv).rgb;
                    return fixed4(lerp(_FrameColor.rgb,background,inside),1);
                }
                const float2 origin=float2(.25,.87);
                float2 center=lerp(origin,float2(.62,.82),_TimeAdvance);
                float2 delta=uv-center;
                float distance=length(delta*float2(_PanoramaAspect,1));
                float disc=1-smoothstep(.031,.035,distance);
                float3 moon=tex2D(_MoonTex,origin+delta*float2(_PanoramaAspect*.5,1)).rgb;
                float halo=exp(-distance*distance/.0025)*(1-disc);
                // The scenery is one immutable plate; only the moon layer moves with time.
                float3 scene=lerp(background,moon,disc)+float3(.005,.008,.013)*halo;
                return fixed4(lerp(_FrameColor.rgb,scene,inside),1);
            }
            ENDCG
        }
    }
}
