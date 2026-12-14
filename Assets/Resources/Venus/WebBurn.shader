Shader "Venus/WebBurn" {
Properties { _BaseMap("Silk",2D)="white"{} _BaseColor("Color",Color)=(.35,.33,.3,.8) _BurnOrigin("Origin",Vector)=(0,0,0,0) _BurnRadius("Radius",Float)=-1 }
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
Pass { HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
CBUFFER_START(UnityPerMaterial)
float4 _BaseMap_ST,_BaseColor,_BurnOrigin;float _BurnRadius;
CBUFFER_END
struct A{float4 p:POSITION;float2 uv:TEXCOORD0;float3 n:NORMAL;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;float3 world:TEXCOORD1;float3 n:TEXCOORD2;};
V vert(A i){V o;o.world=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.world);o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.n=TransformObjectToWorldNormal(i.n);return o;}
float hash(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
float noise(float3 p){float3 a=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(lerp(hash(a),hash(a+float3(1,0,0)),f.x),lerp(hash(a+float3(0,1,0)),hash(a+float3(1,1,0)),f.x),f.y),lerp(lerp(hash(a+float3(0,0,1)),hash(a+float3(1,0,1)),f.x),lerp(hash(a+float3(0,1,1)),hash(a+1),f.x),f.y),f.z);}
half4 frag(V i):SV_Target {half4 silk=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv);clip(silk.a-.12);float d=distance(i.world,_BurnOrigin.xyz)+(noise(i.world*8)-.5)*.21+(noise(i.world*23)-.5)*.055;float edge=d-_BurnRadius;clip(edge);float hot=1-smoothstep(.015,.105,edge);float charred=1-smoothstep(.10,.32,edge);Light l=GetMainLight();float lighting=.24+abs(dot(normalize(i.n),l.direction))*.35;float3 base=silk.rgb*_BaseColor.rgb*lighting;float3 ash=float3(.025,.018,.013);float flicker=.86+.14*sin(_Time.y*21+i.world.y*18);float3 ember=lerp(float3(2.2,.08,.004),float3(3.5,.85,.07),hot)*hot*flicker;return half4(lerp(base,ash,charred)+ember,silk.a*_BaseColor.a);}
ENDHLSL }}}
