Shader "Signal/DossierPortrait"
{
    Properties { _MainTex ("Portrait", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -1, -1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; float4 _MainTex_ST;
            struct input {float4 vertex:POSITION; float2 uv:TEXCOORD0;};
            struct output {float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; float2 localUV:TEXCOORD1;};
            output vert(input v) {output o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=TRANSFORM_TEX(v.uv,_MainTex);o.localUV=v.uv;return o;}
            fixed4 frag(output i):SV_Target
            {
                fixed4 c=tex2D(_MainTex,i.uv);
                float grey=dot(c.rgb,float3(.299,.587,.114));
                c.rgb=lerp(c.rgb,grey*float3(1.06,1,.86),.28);
                c.a*=smoothstep(0,.14,i.localUV.y)*.96;
                return c;
            }
            ENDCG
        }
    }
}
