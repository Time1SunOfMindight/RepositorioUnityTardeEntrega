Shader "Lobby/Solar Heat Particle" {
 Properties {_Color("Tint",Color)=(1,.45,.08,1)}
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent"}
 Pass {Blend SrcAlpha One ZWrite Off Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A{float4 positionOS:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
 struct V{float4 positionCS:SV_POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;};
 V vert(A v){V o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.color=v.color;o.uv=v.uv;return o;}
 half4 frag(V i):SV_Target{float2 p=i.uv*2-1;float r=dot(p,p);float alpha=exp(-r*5)*smoothstep(1,.6,r);return half4(i.color.rgb*1.3,i.color.a*alpha);}
 ENDHLSL
 }
 }
}
