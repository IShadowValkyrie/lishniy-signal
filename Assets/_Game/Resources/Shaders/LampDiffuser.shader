Shader "Signal/LampDiffuser"
{
    Properties { _Color ("Opal light", Color) = (.95,.78,.5,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; };
            struct v2f { float4 vertex:SV_POSITION; float2 disc:TEXCOORD0; };
            fixed4 _Color;
            v2f vert(appdata v) { v2f o; o.vertex=UnityObjectToClipPos(v.vertex);o.disc=v.vertex.xz*2;return o; }
            fixed4 frag(v2f i):SV_Target
            {
                float soft=.8+.2*pow(saturate(1-dot(i.disc,i.disc)),.6);
                return fixed4(_Color.rgb*soft,1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}
