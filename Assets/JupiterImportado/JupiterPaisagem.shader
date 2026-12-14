Shader "Jupiter/Paisagem"
{
 Properties {
 _Fire ("Basalto",2D)="white"{} _Ice ("Neve",2D)="white"{}
 _Stone ("Pedra fria",2D)="white"{} _Lava ("Lava",2D)="white"{}
 _Split ("Divisao",Vector)=(1,0,0,0)
 }
 SubShader { Tags {"RenderType"="Opaque" "Queue"="Geometry"} Pass {
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 sampler2D _Fire,_Ice,_Stone,_Lava; float4 _Split;
 struct V{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float3 n:TEXCOORD1;float hill:TEXCOORD2;};
 V vert(appdata_base v){V o;o.pos=UnityObjectToClipPos(v.vertex);o.p=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);o.hill=1-step(20,length(mul((float3x3)unity_ObjectToWorld,float3(1,0,0))));return o;}
 float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
 float noise(float2 p){float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(hash(k),hash(k+float2(1,0)),f.x),lerp(hash(k+float2(0,1)),hash(k+1),f.x),f.y);}
 float3 tri(sampler2D t,float3 p,float3 w){return tex2D(t,p.zy).rgb*w.x+tex2D(t,p.xz).rgb*w.y+tex2D(t,p.xy).rgb*w.z;}
 float crack(float2 p){float2 k=floor(p),f=frac(p);float first=8,second=8;
 [unroll] for(int x=-1;x<=1;x++){[unroll] for(int y=-1;y<=1;y++){float2 j=float2(x,y);float2 d=j+.16+.68*float2(hash(k+j),hash(k+j+17))-f;float v=dot(d,d);second=min(second,max(first,v));first=min(first,v);}}
 return second-first;}
 fixed4 frag(V i):SV_Target{
 float3 n=normalize(i.n),p=i.p,w=pow(abs(n),4); w/=max(.001,w.x+w.y+w.z);
 float broad=noise(p.xz*.018),detail=noise(p.xz*.089+p.y*.025);
 float light=.67+.33*saturate(dot(n,normalize(float3(-.36,.8,.47))));
 float3 rock=tri(_Stone,p/38,w);float grain=dot(rock,float3(.28,.55,.17));
 float strata=.5+.5*sin(p.y*.23+4*broad+1.7*detail);
 float3 basalt=lerp(float3(.063,.061,.075),float3(.22,.205,.207),saturate(grain*1.25+.22*broad+.09*strata));
 basalt*=.81+.23*broad+.10*strata;
 float3 slate=lerp(float3(.12,.16,.21),float3(.38,.43,.48),saturate(grain+.25*strata));
 float3 snow=tri(_Ice,p/42,w)*float3(.82,.90,.98);
 float altitude=p.y+12;
 float cap=smoothstep(46,69,altitude+17*(broad-.5)+8*(detail-.5)+16*(n.y-.5));
 cap*=lerp(.22,1,smoothstep(.12,.66,n.y));
 float3 coldHill=lerp(slate,snow,cap);
 float crust=crack(p.xz/49+float2(broad,detail)*.25);
 float veins=(1-smoothstep(.006,.034,crust))*smoothstep(.30,.70,broad);
 float3 ash=tri(_Fire,p/31,w)*float3(.58,.47,.46)*(.85+.25*broad);
 float3 magma=tex2D(_Lava,p.xz/24).rgb*float3(1.17,.79,.50)+float3(.18,.015,.001);
 float3 hot=lerp(lerp(ash,magma,veins),basalt,i.hill);
 float3 coldGround=lerp(snow*float3(.81,.89,.98),snow,smoothstep(.13,.76,broad+.12*detail));
 float3 cold=lerp(coldGround,coldHill,i.hill);
 float side=smoothstep(-2,2,dot(p.xz,_Split.xz)+_Split.w+(broad-.5)*5);
 float3 col=lerp(hot,cold,side)*light;
 float haze=saturate((distance(_WorldSpaceCameraPos,p)-160)/950)*.23;
 return float4(lerp(col,lerp(float3(.37,.32,.33),float3(.53,.65,.74),side),haze),1);
 }
 ENDCG
 } }
}
