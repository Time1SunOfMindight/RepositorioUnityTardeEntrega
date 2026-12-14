Shader "Terra2/LowPolyWater"
{
 Properties { _BaseColor("Agua",Color)=(.05,.55,.67,1) _WaveHeight("Ondas",Float)=.12 }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" } Pass {
 Cull Off
 HLSLPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A { float4 positionOS:POSITION; float4 color:COLOR; };
 struct V { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; float4 color:COLOR; };
 CBUFFER_START(UnityPerMaterial) float4 _BaseColor; float _WaveHeight; CBUFFER_END
 V vert(A i){V o;float3 p=TransformObjectToWorld(i.positionOS.xyz);p.y+=sin(p.x*.65+_Time.y*.8)*_WaveHeight+cos(p.z*.49-_Time.y*.65)*_WaveHeight*.6;o.world=p;o.positionCS=TransformWorldToHClip(p);o.color=i.color;return o;}
 half4 frag(V i):SV_Target{float3 n=normalize(cross(ddy(i.world),ddx(i.world)));float light=.68+.32*abs(dot(n,normalize(float3(.4,.9,.2))));float ripple=pow(saturate(sin(i.world.x*.27+i.world.z*.58+_Time.y*.6)),32)*.15;return half4(_BaseColor.rgb*light*i.color.rgb+ripple*float3(.5,.85,.95),1);}
 ENDHLSL
 } }
}
