Shader "Lobby/External Solar Aura" {
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent-5" "RenderType"="Transparent"}
 Pass {Cull Off ZWrite Off Blend SrcAlpha One
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A v){V o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv;return o;}
 half4 frag(V i):SV_Target {float2 p=i.uv*2-1;float r=length(p);float ring=exp(-pow((r-.62)/.24,2));float edge=1-smoothstep(.78,1,r);float ripple=.94+.06*sin(p.y*15+_Time.y*1.3);return half4(1,.67,.23,ring*edge*ripple*.19);}
 ENDHLSL
 }
 }
}
