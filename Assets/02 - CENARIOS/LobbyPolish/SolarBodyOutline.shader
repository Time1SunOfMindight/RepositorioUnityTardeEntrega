Shader "Lobby/Thin Solar Body Outline" {
 Properties {_OutlineColor("Outline color",Color)=(1.7,1.08,.2,1) _OutlinePixels("Width in pixels",Range(.5,4))=1.4}
 SubShader {Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+15"}
 Pass {Cull Front ZWrite Off ZTest LEqual
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _OutlineColor;float _OutlinePixels;
 CBUFFER_END
 struct A{float4 p:POSITION;float3 n:NORMAL;};struct V{float4 p:SV_POSITION;};
 V vert(A i){V o;o.p=TransformObjectToHClip(i.p.xyz);float2 n=TransformWorldToViewDir(TransformObjectToWorldNormal(i.n)).xy;n/=max(length(n),.0001);o.p.xy+=n*(_OutlinePixels*2/_ScaledScreenParams.xy)*o.p.w;return o;}
 half4 frag(V i):SV_Target{return _OutlineColor;}
 ENDHLSL
 }
 }
}
