Shader "Terra2/FacetedRiver"
{
 Properties { _BaseColor("Cor da agua",Color)=(0.08,0.55,0.66,1) _WaveHeight("Altura das ondas",Float)=0.085 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
 Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A { float4 positionOS:POSITION; float4 color:COLOR; };
 struct V { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; float4 color:COLOR; };
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor; float _WaveHeight;
 CBUFFER_END
 V vert(A i) {
  V o; float3 p=TransformObjectToWorld(i.positionOS.xyz);
  p.y+=sin(p.x*0.52+p.z*0.18+_Time.y*0.65)*_WaveHeight;
  p.y+=cos(p.z*0.43-p.x*0.12-_Time.y*0.48)*_WaveHeight*0.55;
  o.world=p; o.positionCS=TransformWorldToHClip(p); o.color=i.color; return o;
 }
 half4 frag(V i):SV_Target {
  float3 n=normalize(cross(ddy(i.world),ddx(i.world))); if(n.y<0)n=-n;
  float diffuse=saturate(dot(n,normalize(float3(-0.35,0.88,0.30))));
  float shade=0.80+0.22*diffuse;
  return half4(_BaseColor.rgb*i.color.rgb*shade,1);
 }
 ENDHLSL
 }
 }
}
