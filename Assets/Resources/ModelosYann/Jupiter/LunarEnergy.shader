Shader "SunOfMidnight/LunarEnergy"
{
    Properties
    {
        _Amber ("Veios de energia laranja", 2D) = "white" {}
        _Violet ("Veios de energia violeta", 2D) = "white" {}
        _Blue ("Veios de energia azul", 2D) = "white" {}
        [HDR] _Tint ("Cor", Color) = (1,1,1,1)
        _Effect ("Forma, textura, fase, intensidade", Vector) = (0,0,0,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+40" "RenderType"="Transparent" }
        Pass
        {
            Name "LunarEnergy"
            Blend SrcAlpha One
            Cull Off
            ZWrite Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_Amber); SAMPLER(sampler_Amber);
            TEXTURE2D(_Violet); SAMPLER(sampler_Violet);
            TEXTURE2D(_Blue); SAMPLER(sampler_Blue);

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float4 _Effect;
            CBUFFER_END

            struct Attributes
            {
                float4 position : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };
            struct Varyings
            {
                float4 position : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                output.position = TransformObjectToHClip(input.position.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float2 p = input.uv * 2.0 - 1.0;
                float radius = length(p);
                if (_Effect.x < 0.5)
                {
                    float band = pow(saturate(1.0 - abs(p.y)), 2.7);
                    return half4(input.color.rgb * 2.2, input.color.a * band);
                }

                float2 uv = input.uv * 1.8 + float2(_Effect.z * 0.32, -_Effect.z * 0.21);
                half3 streaks;
                if (_Effect.y < 0.5)
                    streaks = SAMPLE_TEXTURE2D(_Amber, sampler_Amber, uv).rgb;
                else if (_Effect.y < 1.5)
                    streaks = SAMPLE_TEXTURE2D(_Violet, sampler_Violet, uv).rgb;
                else
                    streaks = SAMPLE_TEXTURE2D(_Blue, sampler_Blue, uv).rgb;
                half veins = max(streaks.r, max(streaks.g, streaks.b));
                half edge = 1.0 - smoothstep(0.58, 1.0, radius);
                half halo = pow(saturate(1.0 - radius), 1.7);
                half core = pow(saturate(1.0 - radius), 5.0);
                half opacity = edge * (veins * 0.62 + halo * 0.4 + core * 0.9);
                if (_Effect.x > 1.5)
                {
                    half rim = 1.0 - smoothstep(0.015, 0.1, abs(radius - 0.77));
                    half ripple = 1.0 - smoothstep(0.014, 0.055, abs(radius - 0.59));
                    opacity = rim * (0.48 + veins * 0.53) + ripple * veins * 0.55;
                    opacity += edge * veins * (_Effect.x < 2.5 ? 0.26 : 0.09);
                    core = halo * max(0.0, 0.38 - _Effect.z * 1.3);
                }

                half3 color = lerp(_Tint.rgb * (1.0 + veins * 1.1), half3(2.1, 2.2, 2.4), core);
                return half4(color, saturate(opacity * _Tint.a * _Effect.w));
            }
            ENDHLSL
        }
    }
}
