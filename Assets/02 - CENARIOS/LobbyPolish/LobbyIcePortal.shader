Shader "Lobby/Pale Earth Portal" {
 Properties {_MainTex("Energy",2D)="white" {}}
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
 Pass {Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float4 _MainTex_ST;
 CBUFFER_END
 struct A{float4 p:POSITION;float2 uv:TEXCOORD0;};struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A v){V o;o.p=TransformObjectToHClip(v.p.xyz);o.uv=v.uv*_MainTex_ST.xy+_MainTex_ST.zw;return o;}
 half4 frag(V i):SV_Target {float3 c=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv+float2(.007,.012)*_Time.y).rgb;float l=pow(saturate(dot(c,float3(.23,.42,.35))),.7);return half4(lerp(float3(.13,.27,.34),float3(.86,1.03,1.12),l),1);}
 ENDHLSL
 }
 }
}
