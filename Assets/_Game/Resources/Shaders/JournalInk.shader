Shader "Signal/JournalInk"
{
    Properties
    {
        _MainTex ("Pencil mask", 2D) = "white" {}
        _Color ("Graphite", Color) = (.045,.048,.044,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+50" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Offset -1,-1
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex; fixed4 _Color;
            struct input {float4 vertex:POSITION; float2 uv:TEXCOORD0;};
            struct output {float4 vertex:SV_POSITION; float2 uv:TEXCOORD0;};
            output vert(input v){output o;o.vertex=UnityObjectToClipPos(v.vertex);o.uv=v.uv;return o;}
            fixed4 frag(output i):SV_Target {return fixed4(_Color.rgb,tex2D(_MainTex,i.uv).a*_Color.a);}
            ENDCG
        }
    }
}
