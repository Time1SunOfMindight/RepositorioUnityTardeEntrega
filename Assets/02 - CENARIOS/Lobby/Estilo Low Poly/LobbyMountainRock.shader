Shader "Lobby/Rocha estratificada"
{
    Properties
    {
        _BaseColor ("Cor", Color) = (1,1,1,1)
        _BaseMap ("Textura original", 2D) = "white" {}
        _FacetSize ("Escala da rocha em metros", Float) = 18
        _FacetContrast ("Intensidade da rocha", Range(0, 1)) = .85
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" "TerrainCompatible"="True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float4 _BaseMap_ST;
                float _FacetSize;
                float _FacetContrast;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Varyings output;
                VertexPositionInputs position = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = position.positionCS;
                output.positionWS = position.positionWS;
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 weight = pow(abs(normal), 4);
                weight /= max(.001, weight.x + weight.y + weight.z);
                float3 p = input.positionWS / max(.02, _FacetSize);
                float2 sideX = p.zy * float2(.82, 1.4);
                float2 sideZ = p.xy * float2(.9, 1.55) + float2(.19, .42);
                half3 rock = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, sideX).rgb * weight.x;
                rock += SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, p.xz).rgb * weight.y;
                rock += SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, sideZ).rgb * weight.z;
                float strata = sin(p.y * 20 + p.x * 2.3 + p.z * 1.4 + sin(p.x * 4 + p.z * 3));
                half3 albedo = _BaseColor.rgb * lerp(1, .40 + rock * 2.7, _FacetContrast);
                albedo *= .97 + strata * .09;
                Light sun = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                half direct = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 ambient = max(SampleSH(normal), half3(.33, .33, .36));
                half3 color = albedo * (ambient + sun.color * direct * .8);
                return half4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Hidden/Sable/GeometryNormals/DepthNormalsOnly"
    }
}

