Shader "Terra2/Gate Dissolve"
{
    Properties
    {
        [MainColor] _BaseColor ("Color", Color) = (0.12,0.16,0.22,1)
        _EdgeColor ("Evaporation edge", Color) = (0.3,0.85,1,1)
        _Progress ("Dissolve", Range(0,1.01)) = 0
        _MinY ("Bottom", Float) = 0
        _MaxY ("Top", Float) = 5
        _UseVertexColors ("Fragment colors", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float3 world:TEXCOORD0; float3 normal:TEXCOORD1; float4 color:COLOR; };
            float4 _BaseColor, _EdgeColor;
            float _Progress, _MinY, _MaxY, _UseVertexColors;
            v2f vert(appdata v)
            {
                v2f o; o.vertex=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.normal=UnityObjectToWorldNormal(v.normal); o.color=v.color; return o;
            }
            float4 frag(v2f i):SV_Target
            {
                float3 cell=floor(i.world*8);
                float noise=frac(sin(dot(cell,float3(12.9898,78.233,37.719)))*43758.5453);
                float height=saturate((i.world.y-_MinY)/max(.01,_MaxY-_MinY));
                float remaining=(1-height)*.65+noise*.35-_Progress;
                clip(remaining);
                float edge=(1-smoothstep(0,.07,remaining))*step(.001,_Progress);
                float shade=.58+.42*saturate(dot(normalize(i.normal),normalize(float3(-.3,.8,.4))));
                float3 base=lerp(_BaseColor.rgb,i.color.rgb,_UseVertexColors);
                return float4(lerp(base*shade,_EdgeColor.rgb*1.7,edge),1);
            }
            ENDCG
        }
    }
    Fallback "Unlit/Color"
}
