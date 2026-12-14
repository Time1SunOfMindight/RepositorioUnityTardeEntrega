Shader "Sun of Midnight/Rio low poly"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+8" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Varyings { float4 position : SV_POSITION; float3 world : TEXCOORD0; half fog : TEXCOORD1; };
            Varyings Vert(float3 position : POSITION)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(o.world);
                o.fog = ComputeFogFactor(o.position.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = float2(i.world.x * .72, i.world.z * .50);
                float2 flow = p + float2(-.65, .21) * _Time.y;
                float2 grid = floor(flow);
                grid.x += step(1, frac(flow.x) + frac(flow.y));
                float facet = frac(sin(dot(grid, float2(12.9898, 78.233))) * 43758.54);
                float bend = sin(flow.y * .65 + sin(flow.x * .21)) * .29;
                float ripple = sin(flow.x * 2.8 + bend + flow.y * .66);
                float glint = smoothstep(.96, 1, ripple) * smoothstep(.17, .78, sin(flow.y * 1.85 - flow.x * .26));
                half3 water = lerp(half3(.025, .22, .32), half3(.07, .43, .50), facet * .47 + .21);
                water += half3(.32, .47, .43) * glint * .55;
                return half4(MixFog(water, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
