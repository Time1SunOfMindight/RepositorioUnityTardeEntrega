Shader "Lobby/Planet Photograph"
{
 Properties { _MainTex("Original photograph",2D)="white" {} _PhotoCrop("Crop scale and offset",Vector)=(1,1,0,0) _Exposure("Matched brightness",Float)=1 }
 SubShader {
 Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Cull Off ZWrite On
 Pass {
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
 CBUFFER_START(UnityPerMaterial)
 float4 _MainTex_ST;float4 _PhotoCrop;float _Exposure;
 CBUFFER_END
 struct A{float4 positionOS:POSITION;float2 uv:TEXCOORD0;};
 struct V{float4 positionCS:SV_POSITION;float2 uv:TEXCOORD0;};
 V vert(A v){V o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.uv=v.uv*_PhotoCrop.xy+_PhotoCrop.zw;return o;}
  half4 frag(V i):SV_Target {float3 rgb=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,i.uv).rgb;rgb=rgb*_Exposure/(1+rgb*(_Exposure-1));return half4(saturate(rgb),1);}
 ENDHLSL
 }
 }
}
