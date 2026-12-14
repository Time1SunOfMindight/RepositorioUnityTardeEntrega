Shader "Sun of Midnight/Solo facetado"
{
    Properties
    {
        _BaseColor ("Cor do solo", Color) = (.39,.38,.20,1)
        _Variation ("Variação", Range(0,.3)) = .12
        _FacetScale ("Escala", Float) = .31
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half _Variation;
                float _FacetScale;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; half3 normal : TEXCOORD1; half fog : TEXCOORD2; };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.normal = TransformObjectToWorldNormal(normal);
                o.position = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.world.xz * _FacetScale;
                p = float2(p.x + p.y * .42, p.y - p.x * .21);
                float2 cell = floor(p);
                float tri = step(1, frac(p.x) + frac(p.y));
                float facet = frac(sin(dot(cell, float2(12.9898, 78.233)) + tri * 14.17) * 43758.54);
                half3 n = normalize(i.normal);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    Light light = GetMainLight(ComputeScreenPos(TransformWorldToHClip(i.world)));
                #else
                    Light light = GetMainLight(TransformWorldToShadowCoord(i.world));
                #endif
                half diffuse = saturate(dot(n, light.direction)) * light.shadowAttenuation;
                half3 illumination = .52 + light.color * (diffuse * .62);
                half3 albedo = _BaseColor.rgb * (1 + (facet * 2 - 1) * _Variation);
                return half4(MixFog(albedo * illumination, i.fog), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Hidden/Sable/GeometryNormals/DepthNormalsOnly"
    }
}
