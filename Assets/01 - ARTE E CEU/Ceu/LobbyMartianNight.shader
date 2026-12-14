Shader "Lobby/Martian Night Sky"
{
 Properties{
 _RotationSpeed("Sky Rotation (degrees/sec)",Range(0,1))=.2
 [HideInInspector] _SkyTime("Preview Time",Float)=-1
 _Zenith("Night Zenith",Color)=(.012,.022,.065,1)
 _Horizon("Night Horizon",Color)=(.10,.12,.20,1)
 _Ground("Below Horizon",Color)=(.025,.035,.065,1)
 _StarColor("Stars",Color)=(.92,.88,.72,1)
 }
 SubShader{
 Tags{"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline"}
 Cull Off ZWrite Off
 Pass{
 HLSLPROGRAM
 #pragma vertex Vert
 #pragma fragment Frag
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 float4 _Zenith,_Horizon,_Ground,_StarColor;float _RotationSpeed,_SkyTime;
 struct A{float3 positionOS:POSITION;};struct V{float4 positionCS:SV_POSITION;float3 direction:TEXCOORD0;};
 V Vert(A i){V o;o.positionCS=TransformObjectToHClip(i.positionOS);o.direction=i.positionOS;return o;}
 float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 half4 Frag(V i):SV_Target{
 float3 d=normalize(i.direction);float time=_SkyTime>=0?_SkyTime:_Time.y;
 float angle=time*_RotationSpeed*.0174532925;float sn=sin(angle),cs=cos(angle);
 d.xz=float2(cs*d.x-sn*d.z,sn*d.x+cs*d.z);float height=saturate(d.y);
 // The same quiet, broad color fields as Mars, shifted to blue night tones.
 float3 color=lerp(_Horizon.rgb,_Zenith.rgb,pow(height,.55));
 color=lerp(_Ground.rgb,color,smoothstep(-.18,.02,d.y));
 float2 uv=float2(atan2(d.z,d.x)/6.2831853+.5,asin(d.y)/3.1415927+.5);
 float2 grid=uv*float2(320,160),cell=floor(grid);float seed=Hash(cell);
 float2 offset=(float2(Hash(cell+17),Hash(cell+43))-.5)*.55;
 float dist=length(frac(grid)-.5-offset);
 float radius=.09+Hash(cell+71)*.09;
 float aa=max(length(fwidth(grid))*.3,.015);
 float star=(1-smoothstep(radius-aa,radius+aa,dist))*step(.991,seed)*smoothstep(.02,.25,d.y);
 float glow=.72+.16*sin(time*.45+seed*90);
 color+=_StarColor.rgb*star*glow;
 return half4(color,1);
 }
 ENDHLSL
 }
 }
}
