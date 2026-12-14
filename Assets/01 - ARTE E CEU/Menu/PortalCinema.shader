Shader "UI/PortalCinema"
{
    Properties { _MainTex("Video",2D)="black"{} _Brightness("Brightness",Float)=1 _ScreenAspect("Screen Aspect",Float)=1.77778 }
    SubShader
    {
        Tags { "Queue"="Background" "IgnoreProjector"="True" "RenderType"="Transparent" }
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct input { float4 vertex:POSITION; float2 uv:TEXCOORD0; };
            struct output { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; };
            sampler2D _MainTex; float _Brightness; float _ScreenAspect;
            output vert(input v) { output o; o.vertex=UnityObjectToClipPos(v.vertex); o.uv=v.uv; return o; }
            fixed4 frag(output i):SV_Target
            {
                float2 uv=i.uv;
                float ratio=_ScreenAspect/1.7777778;
                if(ratio>1) uv.x=(uv.x-.5)*ratio+.5;
                else uv.y=(uv.y-.5)/ratio+.5;
                if(any(uv<0) || any(uv>1)) return float4(0,0,0,1);
                float3 c=tex2D(_MainTex,uv).rgb;
                float left=smoothstep(.05,.72,i.uv.x);
                c*=lerp(.20,.82,left)*_Brightness;
                float2 edge=i.uv*2-1;
                float border=min(min(i.uv.x,1-i.uv.x),min(i.uv.y,1-i.uv.y));
                float vignette=saturate(1-pow(dot(edge,edge)*.6,1.4))*smoothstep(0,.035,border);
                return float4(c*vignette,1);
            }
            ENDCG
        }
    }
}
