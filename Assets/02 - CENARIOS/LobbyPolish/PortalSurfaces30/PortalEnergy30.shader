Shader "Lobby/Continuous Portal Energy" {
 Properties { _Tint("Realm color",Color)=(1,.5,.1,1) _Phase("Phase",Float)=0 }
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10"}
 Pass {Cull Off ZWrite On
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint;float _Phase;
 CBUFFER_END
 struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A v){V o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;return o;}
 half4 frag(V i):SV_Target{
 float2 p=(i.uv-.5)*2;float t=_Time.y*.32+_Phase;
 float r=length(p*float2(1,.78));float a=atan2(p.y,p.x);
 float flow=sin(a*4-r*12+t*3+sin(p.y*8-t)*.7)*.5+.5;
 float veil=sin(p.x*11+sin(p.y*7+t)*2-t)*sin(p.y*13-p.x*4+t)*.5+.5;
 float light=pow(flow,5)*.48+pow(veil,7)*.32;
 float edge=pow(saturate(abs(p.x)),7)*.5;
 float3 col=_Tint.rgb*(.12+light*1.9+edge)+float3(.7,.85,1)*pow(flow,20)*.18;
 col*=.85+.15*sin(r*6-t);return half4(col,1);}
 ENDHLSL
 }}
}