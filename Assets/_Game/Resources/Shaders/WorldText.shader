Shader "Signal/WorldText"
{
    Properties { _MainTex ("Font atlas", 2D) = "white" {} _Color ("Ink", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off ZTest LEqual ZWrite Off
        CGPROGRAM
        #pragma surface surf Lambert alpha:fade vertex:vert noforwardadd
        #pragma target 3.0
        sampler2D _MainTex;
        fixed4 _Color;
        struct Input { float2 uv_MainTex; fixed4 ink; };
        void vert(inout appdata_full v, out Input o) { UNITY_INITIALIZE_OUTPUT(Input,o);o.ink=v.color; }
        void surf(Input i,inout SurfaceOutput o)
        {
            o.Albedo=i.ink.rgb*_Color.rgb;
            o.Alpha=tex2D(_MainTex,i.uv_MainTex).a*i.ink.a*_Color.a;
        }
        ENDCG
    }
}
