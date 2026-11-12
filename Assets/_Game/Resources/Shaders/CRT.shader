Shader "Signal/CRT"
{
    Properties
    {
        _MainTex ("Display", 2D) = "black" {}
        _Tint ("Tint", Color) = (.3,1,.85,1)
        _Power ("Power", Range(0,1)) = 1
        _SignalMode ("Signal overlay", Float) = 0
        _Reception ("Tuned reception", Range(0,1)) = 1
        _Speaking ("Speaking contact", Vector) = (0,0,0,0)
        _Contacts ("Received contacts", Vector) = (0,0,0,0)
        _Contact0 ("Contact 1", Vector) = (.28,.47,0,0)
        _Contact1 ("Contact 2", Vector) = (.5,.68,0,0)
        _Contact2 ("Contact 3", Vector) = (.74,.36,0,0)
        _Contact3 ("Contact 4", Vector) = (.48,.27,0,0)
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
            float4 _Tint, _Contacts, _Speaking, _Contact0, _Contact1, _Contact2, _Contact3;
            float _Power, _SignalMode, _Reception;
            float marker(float2 uv, float2 p)
            {
                float d=length((uv-p)*float2(1.3333,1));
                float ring=smoothstep(.019,.016,d)-smoothstep(.014,.011,d);
                return ring+smoothstep(.006,.003,d);
            }
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            fixed4 frag(v2f i):SV_Target
            {
                float2 uv=i.uv;
                float2 center=uv-.5;
                uv += center * dot(center,center) * .065;
                float edge=saturate(1-dot(center*1.5,center*1.5));
                float3 image=tex2D(_MainTex,uv).rgb * _Tint.rgb;
                float overlay=0;
                if(_SignalMode>.5 && _SignalMode<1.5)
                    overlay=marker(uv,_Contact0.xy)*_Contacts.x*(.12+.88*_Speaking.x)+marker(uv,_Contact1.xy)*_Contacts.y*(.12+.88*_Speaking.y)+marker(uv,_Contact2.xy)*_Contacts.z*(.12+.88*_Speaking.z)+marker(uv,_Contact3.xy)*_Contacts.w*(.12+.88*_Speaking.w);
                if(_SignalMode>1.5)
                {
                    float4 received=_Contacts*_Reception, voices=_Speaking*_Reception;
                    overlay=marker(uv,float2(103./512.,192./384.))*received.x*(.12+.88*voices.x)+marker(uv,float2(103./512.,149./384.))*received.y*(.12+.88*voices.y)+marker(uv,float2(103./512.,106./384.))*received.z*(.12+.88*voices.z)+marker(uv,float2(103./512.,63./384.))*received.w*(.12+.88*voices.w);
                    float4 rows=step(abs(uv.y-float4(192,149,106,63)/384.),float4(18,18,18,18)/384.);
                    float row=dot(rows,float4(1,1,1,1));
                    if(row>.5 && uv.x>.055 && uv.x<.945) image=lerp(tex2D(_MainTex,float2(.02,uv.y)).rgb*_Tint.rgb,image*lerp(.28,1,saturate(dot(rows,voices))),saturate(dot(rows,received)));
                    if(uv.y>.62 && uv.y<.83)
                    {
                        float active=saturate(dot(voices,float4(1,1,1,1)));
                        float flat=1-smoothstep(.001,.004,abs(uv.y-274./384.));
                        image=lerp(GammaToLinearSpace(float3(.035,.09,.11))+GammaToLinearSpace(float3(.08,.22,.14))*flat,image,active);
                    }
                    if(_Reception<.5 && uv.y>.62 && uv.y<.83)
                    {
                        float grain=frac(sin(dot(float2(floor(uv.x*512),floor(_Time.y*22)),float2(12.9898,78.233)))*43758.5453);
                        float trace=1-smoothstep(.002,.007,abs(uv.y-(.714+(grain-.5)*.12)));
                        image=GammaToLinearSpace(float3(.035,.07,.08))+GammaToLinearSpace(float3(.42,.46,.45))*trace;
                    }
                    // One continuous grid over the whole glass, independent of the received rows.
                    float2 gridUv=i.uv*float2(16,12);
                    float2 distanceToLine=abs(frac(gridUv+.5)-.5);
                    float2 pixelWidth=max(fwidth(gridUv)*.55,float2(.001,.001));
                    float2 lines=1-smoothstep(pixelWidth,pixelWidth*2,distanceToLine);
                    image+=GammaToLinearSpace(float3(.022,.040,.038))*max(lines.x,lines.y);
                }
                image+=float3(.16,.73,.48)*overlay;
                float scan=.98+.02*sin(uv.y*920);
                float startup=smoothstep(0,.24,_Power)*smoothstep(0,.08,_Power-abs(center.y)*1.5);
                float noise=frac(sin(dot(uv,float2(12.1,31.7)))*4375.3);
                float3 c=(image*scan+noise*.0025)*(.8+.2*edge)*startup;
                c+=float3(.003,.009,.009);
                return fixed4(c,1);
            }
            ENDCG
        }
    }
}
