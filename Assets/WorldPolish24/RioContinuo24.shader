Shader "Sun of Midnight/Rio continuo 24"
{
 Properties { _BaseColor("Agua profunda",Color)=(.035,.25,.34,1) }
 SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+8" }
 Pass { Cull Off
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct V { float4 position:SV_POSITION;float3 world:TEXCOORD0;half fog:TEXCOORD1; };
 CBUFFER_START(UnityPerMaterial)
 float4 _BaseColor;
 CBUFFER_END
 V Vert(float3 p:POSITION){V o;o.world=TransformObjectToWorld(p);o.position=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.position.z);return o;}
 half4 Frag(V i):SV_Target {float2 p=i.world.xz;float time=_Time.y*.32;float wave=sin(p.x*.64+p.y*.3-time)+.4*sin(p.y*1.1-p.x*.17+time*.7);float current=sin(p.x*.31+p.y*.61+wave*.25-time*.6);float ripple=smoothstep(.94,1,sin(p.x*1.4+p.y*.68-time*2+wave*.18))*.12;half3 color=_BaseColor.rgb+half3(.035,.075,.08)*(wave*.2+.45)+half3(.16,.25,.23)*ripple;color+=half3(.008,.025,.025)*current;return half4(MixFog(color,i.fog),1);}
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Unlit/DepthOnly"
 UsePass "Universal Render Pipeline/Unlit/DepthNormalsOnly"
 }
}
