// What the rain has wetted. Dry stays what lies under a roof, an awning or a vehicle that stands (World/WeatherParts/RoofsAround: a small map of what is overhead, round the player). High spots dry first, hollows
// later, puddles last of all.
#ifndef IDUKKI_WET
#define IDUKKI_WET
float _IdukkiWet, _IdukkiPools, _IdukkiRain; // how wet, how full the puddles, how hard it rains, each 0 to 1 (World/Weather)
TEXTURE2D(_IdukkiRoofs); SAMPLER(sampler_IdukkiRoofs); float4 _IdukkiRoofsAt; // the map's corner, one over its width (0: none), the height it counts from

// 1 under the open sky, 0 under something.
half OpenToTheSky(float3 world)
{
    float2 uv = (world.xz - _IdukkiRoofsAt.xy) * _IdukkiRoofsAt.z; float aside = max(abs(uv.x - 0.5), abs(uv.y - 0.5)); if (_IdukkiRoofsAt.z <= 0 || aside > 0.49) return 1;
    float over = SAMPLE_TEXTURE2D_LOD(_IdukkiRoofs, sampler_IdukkiRoofs, uv, 0).r + _IdukkiRoofsAt.w - world.y; return 1 - smoothstep(0.4, 1.3, over) * smoothstep(0.49, 0.42, aside);
}
// How wet a place is that looks up. low: 0 on a hump, 1 in a hollow.
half Rained(float3 world, half low) { half wet = saturate(_IdukkiWet * 1.6 - 0.6 * (1 - low)); return wet > 0.004 ? wet * OpenToTheSky(world) : 0; }
#endif
