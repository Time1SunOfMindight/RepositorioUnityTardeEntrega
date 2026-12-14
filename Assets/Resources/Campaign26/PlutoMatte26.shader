Shader "Campaign26/PlutoMatte" {
 Properties { [MainColor] _Tint26("Color",Color)=(.3,.2,.4,1) }
 SubShader { Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry"}
 Pass { Tags {"LightMode"="UniversalForwardOnly"} Cull Back ZWrite On
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _Tint26;
 CBUFFER_END
 struct Attributes {float4 positionOS:POSITION;float3 normalOS:NORMAL;};
 struct Varyings {float4 positionCS:SV_POSITION;float3 normalWS:TEXCOORD0;};
 Varyings vert(Attributes v){Varyings o;o.positionCS=TransformObjectToHClip(v.positionOS.xyz);o.normalWS=TransformObjectToWorldNormal(v.normalOS);return o;}
 half4 frag(Varyings i):SV_Target {float shade=.5+.5*saturate(dot(normalize(i.normalWS),normalize(float3(.4,.8,-.6))));return half4(_Tint26.rgb*shade,1);}
 ENDHLSL
 } }
}
