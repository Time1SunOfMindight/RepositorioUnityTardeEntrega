Shader "Sun of Midnight/Continuous Water"
{
 Properties{
 _BaseColor("Water Color",Color)=(.08,.38,.50,1)
 _HorizonColor("Distant Water",Color)=(.13,.28,.43,1)
 _DetailStrength("Ripple Strength",Range(0,.2))=.025
 }
 SubShader{
 Tags{"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+8"}
 Pass{
 Name "ForwardLit" Tags{"LightMode"="UniversalForwardOnly"}
 Cull Off ZWrite On
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_instancing
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor,_HorizonColor;float _DetailStrength;
 CBUFFER_END
 struct A{float4 positionOS:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;};
 V Vert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;o.world=TransformObjectToWorld(i.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);return o;}
 half4 Frag(V i):SV_Target{
 float distanceXZ=length(i.world.xz-_WorldSpaceCameraPos.xz);
 float detail=1-smoothstep(90,400,distanceXZ);
 float2 p=i.world.xz*.23+float2(.12,-.08)*_Time.y;
 float ripple=sin(p.x*2.1+sin(p.y*.6))*sin(p.y*1.8+p.x*.3);
 float3 water=_BaseColor.rgb+ripple*_DetailStrength*detail;
 // Analytic surface: no giant displaced triangles or far-plane color seam.
 float grazing=1-saturate(abs(normalize(_WorldSpaceCameraPos-i.world).y)*7);
 float haze=saturate(max(smoothstep(250,2200,distanceXZ),grazing*.85));
 return half4(lerp(water,_HorizonColor.rgb,haze),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 UsePass "Hidden/Sable/GeometryNormals/DepthNormalsOnly"
 }
}
