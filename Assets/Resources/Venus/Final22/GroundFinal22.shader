Shader "Venus/GroundFinal22"{
Properties{_BaseColor("Ground color",Color)=(.5,.25,.1,1) _FacetSize("Triangle size",Float)=2.6}
SubShader{Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}Pass{Tags{"LightMode"="UniversalForward"}HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
CBUFFER_START(UnityPerMaterial)
float4 _BaseColor;float _FacetSize;
CBUFFER_END
struct A{float4 p:POSITION;float3 n:NORMAL;};struct V{float4 p:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;};V vert(A i){V o;o.w=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.w);o.n=TransformObjectToWorldNormal(i.n);return o;}
float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
half4 frag(V i):SV_Target{float2 p=i.w.xz/max(.1,_FacetSize);float2 lattice=float2(p.x-p.y*.57735027,p.y*1.15470054);float2 cell=floor(lattice),f=frac(lattice);float tri=step(1,f.x+f.y);float variation=lerp(.96,1.04,hash(cell+float2(tri*73,tri*19)));Light light=GetMainLight(TransformWorldToShadowCoord(i.w));float3 facetNormal=normalize(i.n+float3((hash(cell+tri)-.5)*.055,0,(hash(cell+tri+17)-.5)*.055));float grain=lerp(.96,1.04,hash(floor(i.w.xz*18))); float3 direct=light.color*saturate(dot(facetNormal,light.direction))*light.shadowAttenuation; float3 illumination=SampleSH(facetNormal)*.7+direct*.8+float3(.09,.075,.06); return half4(_BaseColor.rgb*variation*grain*illumination,1);}
ENDHLSL}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Hidden/Sable/GeometryNormals/DepthNormalsOnly"
}}
