Shader "Signal/LampBeam"
{
    Properties
    {
        _Tint ("Scattering color and strength", Color) = (1,.58,.25,.20)
        _BeamBounds ("Proxy half-widths and length", Vector) = (.59,.59,.83,0)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True" }
        Pass
        {
            Blend SrcAlpha One
            Cull Front
            ZWrite Off
            ZTest Always

            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            float4 _BeamBounds;
            half4 _Tint;

            struct Interpolators
            {
                float4 position : SV_POSITION;
                float3 localPosition : TEXCOORD0;
                float4 screen : TEXCOORD1;
            };

            Interpolators vert(appdata_base vertex)
            {
                Interpolators output;
                output.position=UnityObjectToClipPos(vertex.vertex);
                output.localPosition=vertex.vertex.xyz;
                output.screen=ComputeScreenPos(output.position);
                return output;
            }

            half4 frag(Interpolators input) : SV_Target
            {
                float3 origin=mul(unity_WorldToObject,float4(_WorldSpaceCameraPos,1)).xyz;
                float3 ray=input.localPosition-origin;
                float rayLength=length(ray);
                float3 direction=ray/max(rayLength,.0001);
                float3 safeDirection=lerp(-1,1,step(0,direction))*max(abs(direction),.0001);
                float3 a=(float3(-_BeamBounds.xy,0)-origin)/safeDirection;
                float3 b=(_BeamBounds.xyz-origin)/safeDirection;
                float3 boxNear=min(a,b);
                float start=max(0,max(boxNear.x,max(boxNear.y,boxNear.z)));

                // Clip the ray at opaque room geometry before integrating the scattering.
                float depth=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(input.screen)));
                float end=min(rayLength,depth*rayLength/max(input.screen.w,.0001));
                float stride=max(0,end-start)/12;
                float density=0;
                [unroll] for(int j=0;j<12;j++)
                {
                    float3 samplePosition=origin+direction*(start+stride*(j+.5));
                    float axial=samplePosition.z;
                    float radius=length(samplePosition.xy);
                    float edge=1-smoothstep(max(.002,axial*.23),max(.006,axial*.69),radius);
                    float fadeIn=smoothstep(.002,.069,axial);
                    float fadeOut=1-smoothstep(.22,_BeamBounds.z,axial);
                    density+=edge*fadeIn*fadeOut;
                }
                return half4(_Tint.rgb,saturate(_Tint.a*density*stride));
            }
            ENDCG
        }
    }
}
