Shader "Signal/Blizzard"
{
    Properties
    {
        _Strength ("Snow veil", Range(0,1)) = 0
        _WeatherClock ("Weather time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-1" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION;float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION;float2 uv:TEXCOORD0; };
            float _Strength,_WeatherClock;
            v2f vert(appdata v){v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float t=_WeatherClock;
                float clouds=.5+.5*sin(i.uv.x*9+i.uv.y*4+t*.7+sin(i.uv.y*8-t*.6));
                float wisps=.5+.5*sin(i.uv.y*43+sin(i.uv.x*7-t*1.4)*2+t*4);
                float density=.68+clouds*.24+wisps*.08;
                return fixed4(float3(.39,.50,.62),_Strength*density);
            }
            ENDCG
        }
    }
}
