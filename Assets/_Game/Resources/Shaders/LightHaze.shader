Shader "Signal/LightHaze"
{
    Properties
    {
        _Tint ("Scattering color and strength", Color) = (1,1,1,.1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend SrcAlpha One
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Tint;

            fixed4 frag(v2f_img i) : SV_Target
            {
                float2 edge=abs(i.uv*2-1);
                float window=(1-smoothstep(.52,1,edge.x)) *
                    (1-smoothstep(.05,1,edge.y));
                return fixed4(_Tint.rgb,_Tint.a*window);
            }
            ENDCG
        }
    }
}
