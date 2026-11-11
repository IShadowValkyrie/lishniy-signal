Shader "Signal/Atmosphere"
{
    Properties { _MainTex ("Source", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv;
                float3 c = tex2D(_MainTex, uv).rgb;
                float2 p = uv * 2 - 1;
                float vignette = 1 - dot(p, p) * .14;
                float noise = frac(sin(dot(uv + _Time.y * .01, float2(12.9898,78.233))) * 43758.5453) - .5;
                c = c * vignette + noise * .0015;
                return fixed4(c, 1);
            }
            ENDCG
        }
    }
}
