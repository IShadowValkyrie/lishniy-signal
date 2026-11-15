Shader "Signal/Surface"
{
    Properties
    {
        _Color ("Paint", Color) = (.3,.35,.3,1)
        _Metallic ("Metal", Range(0,1)) = 0
        _Glossiness ("Smoothness", Range(0,1)) = .25
        [HDR] _EmissionColor ("Emission", Color) = (0,0,0,0)
        _SurfaceKind ("Grain: 0 paint, 1 wood, 2 paper", Float) = 0
        [Toggle] _GrainAlongZ ("Wood grain along world Z", Float) = 0
        _UseDesktopTex ("Use painted desktop", Range(0,1)) = 0
        _DesktopTex ("Painted desktop color", 2D) = "white" {}
        _Wear ("Varnish wear", Range(0,1)) = 0
        _WearMap ("Scratches / stains / worn varnish", 2D) = "black" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        struct Input { float3 worldPos; float3 worldNormal; };
        fixed4 _Color; half _Metallic, _Glossiness, _SurfaceKind, _Wear, _GrainAlongZ; half4 _EmissionColor;
        sampler2D _WearMap; float4 _WearMap_ST;
        sampler2D _DesktopTex; float4 _DesktopTex_ST; half _UseDesktopTex;
        float hash(float3 p) { p=frac(p*.1031); p+=dot(p,p.yzx+33.33); return frac((p.x+p.y)*p.z); }
        float noise(float3 p)
        {
            float3 i=floor(p), f=frac(p); f=f*f*(3-2*f);
            return lerp(lerp(lerp(hash(i),hash(i+float3(1,0,0)),f.x),lerp(hash(i+float3(0,1,0)),hash(i+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(i+float3(0,0,1)),hash(i+float3(1,0,1)),f.x),lerp(hash(i+float3(0,1,1)),hash(i+1),f.x),f.y),f.z);
        }
        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            float fine=noise(p*180);
            float variation;
            if(_SurfaceKind>.5 && _SurfaceKind<1.5)
            {
                // Floor planks run along Z; swap only the wood sampling axes for their materials.
                float3 grainPos=lerp(p,p.zyx,saturate(_GrainAlongZ));
                float grain=sin(grainPos.z*240+noise(float3(grainPos.x*.8,grainPos.y*3,grainPos.z*12))*15)*.5+.5;
                variation=.78+grain*.12+noise(float3(grainPos.x*1.2,grainPos.y*5,grainPos.z*70))*.19;
            }
            else if(_SurfaceKind>1.5) variation=.93+fine*.07;
            else variation=.93+noise(p*6)*.10+fine*.045;
            o.Albedo=_Color.rgb*variation;
            if(_UseDesktopTex>.5)
            {
                float top=saturate((abs(IN.worldNormal.y)-.65)*3);
                float3 painted=tex2D(_DesktopTex,p.xz*_DesktopTex_ST.xy+_DesktopTex_ST.zw).rgb;
                o.Albedo=lerp(o.Albedo,painted,top);
            }
            o.Metallic=_Metallic; o.Smoothness=saturate(_Glossiness+(fine-.5)*.07);
            // World-space detail survives the build-time mesh combining without stretching.
            // Disabled on other room materials; no decals, extra geometry or update loop.
            if(_Wear>0)
            {
                float top=saturate((abs(IN.worldNormal.y)-.65)*3);
                float3 marks=tex2D(_WearMap,p.xz*_WearMap_ST.xy+_WearMap_ST.zw).rgb;
                float bevel=4*abs(IN.worldNormal.y)*(1-abs(IN.worldNormal.y));
                float edge=bevel*smoothstep(.32,.73,fine);
                float wear=saturate(marks.b*.65+marks.r*.95)*top*_Wear;
                wear=saturate(wear+edge*.22*_Wear);
                o.Albedo=lerp(o.Albedo,o.Albedo*1.6+float3(.13,.075,.029),wear);
                o.Albedo*=1-marks.g*top*_Wear*.68;
                o.Smoothness=saturate(o.Smoothness-wear*.28-marks.g*top*_Wear*.12);
            }
            o.Emission=_EmissionColor.rgb; o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Standard"
}
