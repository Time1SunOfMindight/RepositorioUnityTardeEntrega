Shader "Marte/Traço de tinta"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+1" }

        Pass
        {
            Tags { "LightMode"="UniversalForwardOnly" }
            Cull Front
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half fog : TEXCOORD0;
            };

            Varyings Vert(float3 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(positionOS);
                float3 normalWS = TransformObjectToWorldNormal(normalOS);
                float4 clip = TransformWorldToHClip(positionWS);
                float4 shifted = TransformWorldToHClip(positionWS + normalWS);
                float2 direction = shifted.xy * clip.w - clip.xy * shifted.w;
                float2 pixelDirection = direction * _ScaledScreenParams.xy;
                pixelDirection *= rsqrt(max(dot(pixelDirection, pixelDirection), .000001));
                clip.xy += pixelDirection * (1.6 / _ScaledScreenParams.xy) * clip.w;
                output.positionCS = clip;
                output.fog = ComputeFogFactor(clip.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                return half4(MixFog(half3(.065, .039, .028), input.fog), 1);
            }
            ENDHLSL
        }
    }
}
