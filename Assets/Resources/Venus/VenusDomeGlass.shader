Shader "Venus/Vidro da cupula"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            struct Output
            {
                float4 clip : SV_POSITION;
                float3 position : TEXCOORD0;
                float3 normal : TEXCOORD1;
            };

            Output Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Output output;
                output.position = TransformObjectToWorld(position);
                output.clip = TransformWorldToHClip(output.position);
                output.normal = TransformObjectToWorldNormal(normal);
                return output;
            }

            half4 Frag(Output input) : SV_Target
            {
                float3 normal = normalize(input.normal);
                float3 view = SafeNormalize(GetWorldSpaceViewDir(input.position));
                float facing = dot(normal, view);
                float grazing = 1.0 - saturate(abs(facing));
                float3 surface = facing >= 0 ? normal : -normal;

                half bevel = pow(grazing, 3.2);
                half lip = pow(grazing, 11.0);
                half innerEdge = smoothstep(.43, .73, grazing) * (1 - smoothstep(.73, .96, grazing));

                // Wide and narrow highlights read as reflections on curved glass.
                float3 reflected = reflect(-view, surface);
                half skyReflection = pow(saturate(dot(reflected, normalize(float3(-.35, .82, .44)))), 4);
                half softGlint = pow(saturate(dot(reflected, normalize(float3(.67, .69, -.27)))), 17);
                half warmGlint = pow(saturate(dot(reflected, normalize(float3(-.82, .42, -.39)))), 30);

                half3 glaze = lerp(half3(.40, .66, .72), half3(.83, .95, 1), saturate(bevel + skyReflection * .5));
                glaze = lerp(glaze, half3(1, .84, .69), warmGlint * .55);
                half polish = saturate(.032 + .09 * skyReflection + .18 * softGlint
                    + .15 * warmGlint + .12 * innerEdge + .32 * lip);

                // The opaque color copy is available in the desktop renderer.
                // Keep the tint and highlights if the camera has no color copy.
                if (_CameraOpaqueTexture_TexelSize.z < 4 || _CameraOpaqueTexture_TexelSize.w < 4)
                    return half4(glaze, polish);

                float2 screenUV = GetNormalizedScreenSpaceUV(input.clip);
                float2 viewNormal = TransformWorldToViewDir(surface, true).xy;
                float2 aspectCorrection = float2(_ScaledScreenParams.y / _ScaledScreenParams.x, 1);
                float2 offset = viewNormal * aspectCorrection * (.0015 + .010 * innerEdge + .016 * bevel);
                float2 spread = aspectCorrection * (.00045 + .0028 * bevel);
                float2 refractedUV = screenUV + offset;
                half3 sharp = SampleSceneColor(refractedUV);
                half3 soft = (
                    SampleSceneColor(refractedUV + float2(spread.x, 0)) +
                    SampleSceneColor(refractedUV - float2(spread.x, 0)) +
                    SampleSceneColor(refractedUV + float2(0, spread.y)) +
                    SampleSceneColor(refractedUV - float2(0, spread.y))) * .25;
                half3 glass = lerp(sharp, soft, .24 + .40 * bevel);
                half3 color = lerp(glass, glaze, polish);
                return half4(color, saturate(.24 + .37 * bevel + .11 * skyReflection + .2 * softGlint));
            }
            ENDHLSL
        }
    }
}
