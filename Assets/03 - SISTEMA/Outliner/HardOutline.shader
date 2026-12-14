Shader "Custom/HardOutline"
{
    Properties
    {
        _GrassOutlineStrength("Grass Ink Strength",Range(0,1)) = 0.035
        _OutlineColor("Ink Color", Color) = (0.025,0.02,0.035,0.92)
        _Thickness("Width at 1080p", Range(0.5,4)) = 1
        _DepthThreshold("Relative Depth Threshold", Range(0.001,0.1)) = 0.012
        _NormalThreshold("Normal Threshold", Range(0.05,1)) = 0.4
        _ColorThreshold("High Contrast / Transparent Edges", Range(0.1,4)) = 0.7
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            TEXTURE2D_X(_SableGrassMask);
            float4 _OutlineColor;
            float _GrassOutlineStrength;
            float _Thickness, _DepthThreshold, _NormalThreshold, _ColorThreshold;
            float Eye(float raw) {
                if (unity_OrthoParams.w > 0.5) {
                    #if UNITY_REVERSED_Z
                    raw = 1-raw;
                    #endif
                    return lerp(_ProjectionParams.y, _ProjectionParams.z, raw);
                }
                return LinearEyeDepth(raw, _ZBufferParams);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.texcoord;
                // Point-sampled depth requires symmetric integer texel offsets. Subpixel offsets
                // can sample the center on only one side, creating bands on grazing floors.
                float pixelRadius = max(1.0, round(_Thickness * _ScaledScreenParams.y / 1080.0));
                float2 stepUV = _BlitTexture_TexelSize.xy * pixelRadius;
                float depth = Eye(SampleSceneDepth(uv));
                float3 normal = SampleSceneNormals(uv);
                half4 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_LinearClamp, uv);
                float edge = 0;
                float grass = SAMPLE_TEXTURE2D_X(_SableGrassMask,sampler_PointClamp,uv).r;
                [unroll] for(int y=-1;y<=1;y++) [unroll] for(int x=-1;x<=1;x++)
                {
                    if(x==0 && y==0) continue;
                    float2 p = saturate(uv + float2(x,y)*stepUV);
                    grass = max(grass,SAMPLE_TEXTURE2D_X(_SableGrassMask,sampler_PointClamp,p).r);
                    float neighborDepth = Eye(SampleSceneDepth(p));
                    float3 neighborNormal = SampleSceneNormals(p);
                    // Inverse eye depth is affine over a perspective-projected plane.
                    // A centered second difference rejects grazing floor gradients
                    // while retaining discontinuities at silhouettes and contacts.
                    float oppositeDepth=Eye(SampleSceneDepth(saturate(uv-float2(x,y)*stepUV)));
                    float inverseCenter=rcp(max(.001,depth));
                    float d=unity_OrthoParams.w>.5 ? abs(neighborDepth+oppositeDepth-2*depth)/max(.1,depth) :
                        abs(rcp(max(.001,neighborDepth))+rcp(max(.001,oppositeDepth))-2*inverseCenter)/max(.000001,inverseCenter);
                    float n = 1-saturate(dot(normal,neighborNormal));
                    // Ignore absent normals (sky). Depth still outlines the horizon.
                    n *= step(0.1,dot(normal,normal))*step(0.1,dot(neighborNormal,neighborNormal));
                    float3 c = SAMPLE_TEXTURE2D_X(_BlitTexture,sampler_LinearClamp,p).rgb;
                    float contrast = length(color.rgb-c)/max(1.0,length(color.rgb));
                    edge = max(edge, max(step(_DepthThreshold,d),max(step(_NormalThreshold,n),step(_ColorThreshold,contrast))));
                }
                edge *= lerp(1.0,_GrassOutlineStrength,grass);
                return half4(lerp(color.rgb,_OutlineColor.rgb,edge*_OutlineColor.a),color.a);
            }
            ENDHLSL
        }
    }
}



