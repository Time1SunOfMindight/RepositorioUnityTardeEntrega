Shader "Lobby/Facetas"
{
    Properties
    {
        _BaseColor ("Cor", Color) = (1,1,1,1)
        _BaseMap ("Textura original", 2D) = "white" {}
        _FacetSize ("Escala das facetas em metros", Float) = 3
        _FacetContrast ("Contraste das facetas", Range(0, .45)) = .18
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

            float Facet(float2 p)
            {
                p = float2(p.x - p.y * .57735, p.y * 1.1547);
                float2 cell = floor(p);
                float2 local = frac(p);
                float halfCell = step(1, local.x + local.y);
                float edge = min(min(local.x, 1 - local.x), min(local.y, 1 - local.y));
                edge = min(edge, abs(local.x + local.y - 1) * .7);
                float variation = frac(sin(dot(cell + halfCell * .51, float2(127.1, 311.7))) * 43758.5453);
                float broad = frac(sin(dot(floor(cell / 3), float2(37.1, 73.7))) * 19642.13);
                float blend = smoothstep(0, max(.004, fwidth(p.x) + fwidth(p.y)), edge);
                return lerp(.5, variation * .72 + broad * .28, blend);
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 normal = normalize(input.normalWS);
                half3 weight = pow(abs(normal), 4);
                weight /= max(.001, weight.x + weight.y + weight.z);
                float3 p = input.positionWS / max(.02, _FacetSize);
                float facet = Facet(p.zy) * weight.x + Facet(p.xz) * weight.y + Facet(p.xy) * weight.z;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                albedo *= 1 + (facet - .5) * (2 * _FacetContrast);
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

