// One wind for everything that grows. A single slow pattern makes grass look as if it were under water (the owner's video of 2026-12-29, references/owner-videos.md, number 8), so there are three at
// once, all fast: gusts, large and drawn out, running with the wind; a middle pattern at a slant to them; small swirls almost against them. World/Weather says how strong it blows.
#ifndef OPENWORLD_WIND
#define OPENWORLD_WIND
float _WorldWind;          // 1: a breezy day; 0: nobody has said, and then it is a breezy day too

float WindDice(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float WindPattern(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(WindDice(i), WindDice(i + float2(1, 0)), f.x), lerp(WindDice(i + float2(0, 1)), WindDice(i + 1), f.x), f.y);
}

// Which way and how far things lean at a place (xy, about 0 to 1), and how much they tremble (z).
float3 WindAt(float2 at)
{
    const float2 along = float2(0.87, 0.49), across = float2(-0.49, 0.87); float t = _Time.y; float2 p = float2(dot(at, along), dot(at, across));
    float gust = WindPattern(float2(p.x * 0.032 - t * 0.33, p.y * 0.075));                                              // 30 m long, 13 m wide, 10 m a second
    float2 s = float2(p.x * 0.82 + p.y * 0.57, p.y * 0.82 - p.x * 0.57); float slant = WindPattern(s * 0.16 - float2(t * 1.1, 0));       // 6 m, 7 m a second, 35 degrees off
    float2 b = float2(-p.x * 0.90 + p.y * 0.44, -p.y * 0.90 - p.x * 0.44); float swirl = WindPattern(b * 0.55 - float2(t * 2.4, 0));      // 2 m, 4 m a second, back towards the wind
    gust *= gust; float lean = gust * 0.80 + slant * (0.12 + 0.35 * gust) + (swirl - 0.5) * (0.10 + 0.25 * gust), side = (slant - 0.5) * 0.30 + (swirl - 0.5) * 0.28 * (0.3 + gust);
    return float3(along * lean + across * side, 0.25 + gust + swirl * 0.3) * (_WorldWind > 0 ? _WorldWind : 1);
}
#endif
