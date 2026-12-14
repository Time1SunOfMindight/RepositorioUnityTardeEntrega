Shader "Lobby/Galaxy Sky"
{
 Properties {
  _MainTex("Panorama",2D)="black" {}
  _Exposure("Exposure",Range(.2,3))=1
  _Azimuth("Galaxy azimuth",Range(0,360))=0
  _ElevationOffset("Elevation offset",Range(-60,60))=30
  _TwinkleStrength("Star twinkle",Range(0,1))=.42
  _DriftSpeed("Galaxy drift (degrees/second)",Range(0,.2))=.025
  _MeteorInterval("Shooting star interval (seconds)",Range(8,60))=14
  [HideInInspector] _PreviewTime("Preview time",Float)=-1
 }
 SubShader {
 Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _MainTex; float _Exposure,_Azimuth,_ElevationOffset;
 float _TwinkleStrength,_DriftSpeed,_MeteorInterval,_PreviewTime;
 struct appdata {float4 vertex:POSITION;};
 struct v2f {float4 position:SV_POSITION;float3 dir:TEXCOORD0;};
 v2f vert(appdata v){v2f o;o.position=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float3 stars(float3 d,float time){
  float2 st=float2(atan2(d.x,d.z)/(2*UNITY_PI)+.5,asin(clamp(d.y,-1,1))/UNITY_PI+.5);
  float3 color=float3(.0015,.002,.006);
  for(int k=0;k<2;k++){
   float density=k==0?410:123;float2 p=st*float2(density,density*.5);float2 cell=floor(p);float2 f=frac(p);
   float rnd=hash(cell+float2(k*317,23));float2 offset=float2(hash(cell+13),hash(cell+71))*.7+.15;
   float r=length(f-offset);float width=k==0?.055:.025;
   float starCore=exp(-r*r/(width*width));float halo=exp(-r*r/.014)*.12;
   float intensity=pow(rnd,5)*(k==0?.7:1.7);
   float phase=hash(cell+91)*6.283185;
   float wave=sin(time*(.65+hash(cell+113)*1.4)+phase)*.72+sin(time*2.3+phase*3)*.28;
   intensity*=1+wave*_TwinkleStrength*step(.55,hash(cell+167));
   color+=(starCore+halo)*intensity*lerp(float3(.53,.69,1),float3(1,.94,.85),hash(cell+45));
  }
  return color;
 }
 float3 meteor(float3 d,float time){
  float interval=max(8,_MeteorInterval);float cycle=floor(time/interval);
  float seed=hash(float2(cycle,731));float delay=2+hash(float2(cycle,19))*5;
  float life=1.0+hash(float2(cycle,43))*.45;float age=time-cycle*interval-delay;
  if(age<0||age>life||seed<.12)return 0;
  float2 start=float2((hash(float2(cycle,59))-.5)*2.7,.70+hash(float2(cycle,83))*.55);
  float side=seed>.55?1:-1;float2 velocity=float2(side*(.28+seed*.15),-.30);
  float2 head=start+velocity*age;
  float2 sky=float2(atan2(d.x,d.z),asin(clamp(d.y,-1,1)));
  float2 delta=sky-head;delta.x=atan2(sin(delta.x),cos(delta.x));
  float along=clamp(dot(delta,-velocity)/dot(velocity,velocity),0,.32);
  float2 residual=delta+velocity*along;
  float dist2=dot(residual,residual);
  float tail=exp(-dist2/.0000025)*pow(saturate(1-along/.32),1.5);
  float core=exp(-dot(delta,delta)/.000012);
  float halo=exp(-dot(delta,delta)/.00015)*.18;
  float envelope=smoothstep(0,.10,age)*(1-smoothstep(life*.65,life,age));
  return float3(.64,.80,1)*(tail*.9+core*2+halo)*envelope;
 }
 fixed4 frag(v2f i):SV_Target {
  float time=_PreviewTime>=0?_PreviewTime:_Time.y;
  float3 worldDir=normalize(i.dir);
  float3 d=worldDir;float a=radians(_Azimuth+time*_DriftSpeed);float s=sin(a),c=cos(a);
  d=float3(c*d.x-s*d.z,d.y,s*d.x+c*d.z);
  a=radians(_ElevationOffset);s=sin(a);c=cos(a);d=float3(d.x,c*d.y-s*d.z,s*d.y+c*d.z);
  float2 uv=float2(atan2(d.x,d.z)/radians(110)+.5,asin(clamp(d.y,-1,1))/radians(65)+.62);
  float edge=min(min(uv.x,1-uv.x),min(uv.y,1-uv.y));float blend=smoothstep(0,.10,edge);
  float3 background=stars(worldDir,time);
  float3 galaxy=tex2D(_MainTex,saturate(uv)).rgb;
  float3 skyColor=lerp(background,galaxy+background*.12,blend);
  return float4((skyColor+meteor(worldDir,time))*_Exposure,1);
 }
 ENDCG
 }
 }
 Fallback Off
}
