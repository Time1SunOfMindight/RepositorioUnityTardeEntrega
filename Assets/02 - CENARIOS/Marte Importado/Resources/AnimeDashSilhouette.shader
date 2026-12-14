Shader "Sol/Anime Dash Silhouette"
{
    Properties { _Color("Cor",Color)=(0,0,0,0.8) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float4 positionOS:POSITION; };
            struct Varyings { float4 positionCS:SV_POSITION; };
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            Varyings Vert(Attributes input) { Varyings output;output.positionCS=TransformObjectToHClip(input.positionOS.xyz);return output; }
            half4 Frag(Varyings input):SV_Target { return _Color; }
            ENDHLSL
        }
    }
}
