Shader "Signal/LampReflector"
{
    Properties
    {
        _Color ("Reflector color", Color) = (.79,.78,.69,1)
        _Metallic ("Metal", Range(0,1)) = .15
        _Glossiness ("Smoothness", Range(0,1)) = .32
        [HDR] _EmissionColor ("Light from the bulb", Color) = (0,0,0,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "DisableBatching"="True" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows vertex:vert
        #pragma target 3.0

        struct Input { float reflectorDepth; };
        fixed4 _Color;
        half _Metallic, _Glossiness;
        half4 _EmissionColor;

        void vert(inout appdata_full vertex, out Input output)
        {
            UNITY_INITIALIZE_OUTPUT(Input,output);
            output.reflectorDepth=vertex.vertex.y;
        }

        void surf(Input input, inout SurfaceOutputStandard output)
        {
            // The open bell is deepest behind the bulb. Keep the rim less luminous.
            half depthFade=smoothstep(.005,.148,input.reflectorDepth);
            output.Albedo=_Color.rgb;
            output.Metallic=_Metallic;
            output.Smoothness=_Glossiness;
            output.Emission=_EmissionColor.rgb*lerp(.17,1,depthFade);
            output.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
