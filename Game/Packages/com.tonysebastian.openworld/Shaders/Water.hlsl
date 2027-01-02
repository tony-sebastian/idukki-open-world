// What the water surface and the view under water share: the colour of hill water, how fast light dies in it, and the net of light the sun throws through ripples.
#ifndef OPENWORLD_WATER_INCLUDED
#define OPENWORLD_WATER_INCLUDED

TEXTURE2D(_WaterPatterns); SAMPLER(sampler_WaterPatterns);      // R: net of light, G: foam, B: soft noise. Set for all shaders by Rendering/UnderwaterView.
// Light left after one metre: red goes first. Clean monsoon-fed water over laterite: green-brown, clear for a few metres.
static const half3 WaterDies = half3(0.52, 0.27, 0.40);
static const half3 WaterGlows = half3(0.026, 0.050, 0.030);

half3 WaterLeft(float metres) { return exp(-WaterDies * metres); }

half LightNet(float2 p, float time)
{
    half a = SAMPLE_TEXTURE2D_LOD(_WaterPatterns, sampler_WaterPatterns, p * 0.23 + float2(time * 0.021, time * 0.013), 0).r;
    half b = SAMPLE_TEXTURE2D_LOD(_WaterPatterns, sampler_WaterPatterns, p.yx * 0.19 - float2(time * 0.017, time * 0.023) + 0.37, 0).r;
    half c = a + b; return c * c * 0.95;
}
#endif
