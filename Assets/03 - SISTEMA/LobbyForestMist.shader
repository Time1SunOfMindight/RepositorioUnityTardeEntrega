Shader "Lobby/Forest Depth Mist"
{
 Properties { _MistColor("Mist",Color)=(.38,.44,.49,1) _Density("Density",Float)=.035 }
 SubShader {
 Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" "RenderType"="Transparent" }
 Pass {
 Cull Front ZWrite Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _MistColor; float _Density;
 CBUFFER_END
 struct A {float4 positionOS:POSITION;};
 struct V {float4 positionCS:SV_POSITION; float3 world:TEXCOORD0;};
 V vert(A v){V o; o.world=TransformObjectToWorld(v.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);return o;}
 half4 frag(V i):SV_Target {
 float2 uv=i.positionCS.xy/_ScaledScreenParams.xy;
 float depth=SampleSceneDepth(uv);
 #if !UNITY_REVERSED_Z
 depth=lerp(UNITY_NEAR_CLIP_VALUE,1,depth);
 #endif
 float3 opaque=ComputeWorldSpacePosition(uv,depth,UNITY_MATRIX_I_VP);
 float3 origin=_WorldSpaceCameraPos; float3 dir=normalize(i.world-origin);
 float3 safeDir=dir+step(abs(dir),float3(.00001,.00001,.00001))*.00001;
 float3 a=(float3(-258,-1,207)-origin)/safeDir;
 float3 b=(float3(22,29,497)-origin)/safeDir;
 float3 lo=min(a,b),hi=max(a,b);
 float entry=max(0,max(lo.x,max(lo.y,lo.z)));
 float exit=min(distance(origin,opaque),min(hi.x,min(hi.y,hi.z)));
 float len=max(0,exit-entry); float sum=0;
 [unroll] for(int n=0;n<32;n++) {
 float3 p=origin+dir*(entry+(n+.5)*len/32);
 float radius=length((p.xz-float2(-118,352))/float2(53,65));
 float forest=smoothstep(1.0,1.5,radius);
 float height=exp(-max(0,p.y-1)*.16)*smoothstep(-1,1,p.y);
 float wisps=.82+.18*sin(p.x*.11+p.z*.07)*sin(p.z*.09-p.y*.2);
 sum+=forest*height*wisps;
 }
 float alpha=1-exp(-sum*len/32*_Density);
 return half4(_MistColor.rgb,saturate(alpha)*.92);
 }
 ENDHLSL
 }
 }
}
