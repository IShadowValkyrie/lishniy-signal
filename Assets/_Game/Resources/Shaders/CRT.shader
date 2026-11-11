Shader "Signal/CRT"
{
    Properties
    {
        _MainTex ("Display", 2D) = "black" {}
        _Tint ("Tint", Color) = (.3,1,.85,1)
        _Power ("Power", Range(0,1)) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            sampler2D _MainTex;
            float4 _Tint; float _Power;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=i.uv;
                float2 center=uv-.5;
                uv += center * dot(center,center) * .065;
                float edge=saturate(1-dot(center*1.5,center*1.5));
                float3 image=tex2D(_MainTex,uv).rgb * _Tint.rgb;
                float scan=.98+.02*sin(uv.y*920);
                float startup=smoothstep(0,.24,_Power)*smoothstep(0,.08,_Power-abs(center.y)*1.5);
                float noise=frac(sin(dot(uv+_Time.y*.02,float2(12.1,31.7)))*4375.3);
                float3 c=(image*scan+noise*.0025)*(.8+.2*edge)*startup;
                c+=float3(.003,.009,.009);
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
