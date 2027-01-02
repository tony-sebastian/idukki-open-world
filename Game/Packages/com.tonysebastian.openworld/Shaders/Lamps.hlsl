// The lamps near the player (street lamps, shop fronts, headlamps), for leaves and grass, which are lit at their points and know nothing of URP's own lists. Filled in by World/NightLights.
#ifndef OPENWORLD_LAMPS
#define OPENWORLD_LAMPS
#define LAMPS_MOST 10
float4 _LampAt[LAMPS_MOST];          // where, and one over the square of its reach
float4 _LampWay[LAMPS_MOST];         // which way it shines, and the cosine at the edge of its cone (-2: every way)
float4 _LampGlow[LAMPS_MOST];        // colour, and one over the width of the soft edge
float _LampCount;
half3 LampLight(float3 p, half3 n)
{
    half3 sum = 0; int many = (int)_LampCount; UNITY_LOOP for (int i = 0; i < many; i++)
    {
        float3 to = _LampAt[i].xyz - p; float r2 = max(dot(to, to), 0.2), left = saturate(1 - r2 * r2 * _LampAt[i].w * _LampAt[i].w); if (left <= 0) continue; float3 l = to * rsqrt(r2);
        float cone = _LampWay[i].w < -1.5 ? 1 : saturate((dot(-l, _LampWay[i].xyz) - _LampWay[i].w) * _LampGlow[i].w); sum += _LampGlow[i].rgb * (left * left * cone * cone / r2 * (0.45 + 0.55 * saturate(dot(n, l))));
    }
    return sum;
}
#endif
