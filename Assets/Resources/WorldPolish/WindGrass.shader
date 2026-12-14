Shader "Sun of Midnight/Grama ao vento"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; half4 color : COLOR; half fog : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, half4 color : COLOR)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(position);
                float gust = sin(dot(p.xz, float2(.27, .16)) - _Time.y * 1.75);
                float ripple = sin(dot(p.xz, float2(-.61, .47)) - _Time.y * 3.2);
                float tip = color.a * color.a;
                p.xz += float2(.115, .065) * tip * (gust * .78 + ripple * .22);
                o.position = TransformWorldToHClip(p);
                o.fog = ComputeFogFactor(o.position.z);
                o.color = color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(MixFog(i.color.rgb, i.fog), 1); }
            ENDHLSL
        }

        Pass {
            Name "SableGrassMask" Tags {"LightMode"="SableGrassMask"}
            Cull Off ZWrite Off ZTest Always Blend One One BlendOp Max
            HLSLPROGRAM
            #pragma vertex MaskVert
            #pragma fragment MaskFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            float4 _BladeRange,_BaseMap_ST;float _Cutoff;
            struct A {float4 positionOS:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 positionCS:SV_POSITION;float depth:TEXCOORD0;float2 uv:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            V MaskVert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);float3 world=TransformObjectToWorld(i.positionOS.xyz);
            float gust=sin(dot(world.xz,float2(.27,.16))-_Time.y*1.75);
 float ripple=sin(dot(world.xz,float2(-.61,.47))-_Time.y*3.2);
 world.xz+=float2(.115,.065)*i.color.a*i.color.a*(gust*.78+ripple*.22);
            o.positionCS=TransformWorldToHClip(world);o.depth=-TransformWorldToView(world).z;o.uv=TRANSFORM_TEX(i.uv,_BaseMap);return o;}
            half4 MaskFrag(V i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).a-_Cutoff);
                #endif
                float scene=LinearEyeDepth(SampleSceneDepth(i.positionCS.xy/_ScaledScreenParams.xy),_ZBufferParams);
                clip(max(.08,scene*.002)-(i.depth-scene));return 1;
            }
            ENDHLSL
        }
    }
}
