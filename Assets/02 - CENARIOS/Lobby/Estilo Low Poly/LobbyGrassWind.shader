Shader "Sun of Midnight/Grama original do lobby ao vento"
{
    Properties
    {
        [MainTexture] _BaseMap("Textura", 2D) = "white" {}
        [MainColor] _BaseColor("Cor", Color) = (1,1,1,1)
        _Smoothness("Suavidade", Range(0,1)) = .5
        _Metallic("Metálico", Range(0,1)) = 0
        _SpecColor("Especular", Color) = (.2,.2,.2,1)
        _Cutoff("Recorte", Range(0,1)) = .5
        _OcclusionStrength("Oclusão", Range(0,1)) = 1
        _OcclusionMap("Mapa de oclusão", 2D) = "white" {}
        _MetallicGlossMap("Metálico e brilho", 2D) = "white" {}
        _BladeRange("Base e altura da lâmina", Vector) = (0,.4,0,0)
        [HideInInspector] _Surface("Superfície", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Faces", Float) = 2
    }

    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "UniversalMaterialType"="Lit" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull [_Cull]

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex GrassVertex
            #pragma fragment LitPassFragment
            #pragma multi_compile_instancing
            #pragma instancing_options renderinglayer
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            float4 _BladeRange;
            #include "Assets/03 - SISTEMA/Outliner/SableGrassWind.hlsl"

            Varyings GrassVertex(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz=SableLobbyGrassPosition(input.positionOS.xyz,_BladeRange.xy);
                return LitPassVertex(input);
            }
            ENDHLSL
        }





        Pass {
            Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"}
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex GrassWindVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            #include "Assets/03 - SISTEMA/Outliner/SableGrassWind.hlsl"
            float4 _BladeRange;
            Varyings GrassWindVertex(Attributes input){
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz=SableLobbyGrassPosition(input.positionOS.xyz,_BladeRange.xy);
                return ShadowPassVertex(input);
            }
            ENDHLSL
        }

        Pass {
            Name "DepthOnly" Tags {"LightMode"="DepthOnly"}
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex GrassWindVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            #include "Assets/03 - SISTEMA/Outliner/SableGrassWind.hlsl"
            float4 _BladeRange;
            Varyings GrassWindVertex(Attributes input){
                UNITY_SETUP_INSTANCE_ID(input);
                input.position.xyz=SableLobbyGrassPosition(input.position.xyz,_BladeRange.xy);
                return DepthOnlyVertex(input);
            }
            ENDHLSL
        }

        Pass {
            Name "DepthNormalsOnly" Tags {"LightMode"="DepthNormalsOnly"}
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex GrassWindVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _ALPHATEST_ON
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            #include "Assets/03 - SISTEMA/Outliner/SableGrassWind.hlsl"
            float4 _BladeRange;
            Varyings GrassWindVertex(Attributes input){
                UNITY_SETUP_INSTANCE_ID(input);
                input.positionOS.xyz=SableLobbyGrassPosition(input.positionOS.xyz,_BladeRange.xy);
                return DepthNormalsVertex(input);
            }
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
            #include "Assets/03 - SISTEMA/Outliner/SableGrassWind.hlsl"
            TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
            float4 _BladeRange,_BaseMap_ST;float _Cutoff;
            struct A {float4 positionOS:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 positionCS:SV_POSITION;float depth:TEXCOORD0;float2 uv:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            V MaskVert(A i){UNITY_SETUP_INSTANCE_ID(i);V o;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);float3 world=TransformObjectToWorld(i.positionOS.xyz);
            world=TransformObjectToWorld(SableLobbyGrassPosition(i.positionOS.xyz,_BladeRange.xy));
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
