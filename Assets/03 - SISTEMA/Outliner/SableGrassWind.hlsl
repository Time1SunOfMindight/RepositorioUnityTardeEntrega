#ifndef SABLE_GRASS_WIND_INCLUDED
#define SABLE_GRASS_WIND_INCLUDED
float3 SableLobbyGrassPosition(float3 positionOS,float2 bladeRange)
{
 float3 world=TransformObjectToWorld(positionOS);
 float tip=saturate((positionOS.y-bladeRange.x)/max(.001,bladeRange.y));
 float swell=sin(dot(world.xz,float2(.27,.16))-_Time.y*1.75);
 float ripple=sin(dot(world.xz,float2(-.61,.47))-_Time.y*3.2);
 float3 wind=float3(.115,0,.065)*(swell*.78+ripple*.22)*tip*tip;
 return positionOS+TransformWorldToObjectDir(wind,false);
}
#endif
