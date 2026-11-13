Shader "Signal/CRTText"
{
    Properties
    {
        _MainTex ("Font atlas", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Power ("Power", Range(0,1)) = 1
        _ScreenY ("World to centered screen Y", Vector) = (0,1,0,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Lighting Off Cull Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "CRTPower.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float screenY:TEXCOORD1; };
            sampler2D _MainTex;
            float4 _ScreenY;
            fixed4 _Color;
            float _Power;
            v2f vert(appdata v)
            {
                v2f o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color*_Color;
                o.screenY=dot(_ScreenY,mul(unity_ObjectToWorld,v.vertex));return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=i.color;c.a*=tex2D(_MainTex,i.uv).a*SignalCRTPower(i.screenY,_Power);return c;
            }
            ENDCG
        }
    }
}
