#ifndef IDUKKI_SWAP_INCLUDED
#define IDUKKI_SWAP_INCLUDED

// One level of a tree goes over into the next. On a computer in scattered points, which are smoothed away over time; on a phone, where nothing
// smooths them, in one step half way (_IdukkiSwapAtOnce, set by QualityLevels): scattered there, a tree that stood in between stayed speckled.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
float _IdukkiSwapAtOnce;

void Swap(float4 clipPosition)
{
    if (_IdukkiSwapAtOnce > 0.5) clip(unity_LODFade.x - CopySign(0.5, unity_LODFade.x));
    else LODFadeCrossFade(clipPosition);
}

// The same where the chip takes several samples for a point (phones): first the new shape comes in over the old one, which is whole as long; then the old one goes. A crown is never
// thinner in between, and no step is seen (the owner, 2027-01-01: "trees are growing, the leaves are changing whenever I am moving"). How much of the point this shape covers, 0 to 1.
half SwapCover(float4 clipPosition)
{
    #if defined(LOD_FADE_CROSSFADE)
    half there = unity_LODFade.x > 0 ? unity_LODFade.x : 1 + unity_LODFade.x; return saturate(there * 2 + (InterleavedGradientNoise(clipPosition.xy, 0) - 0.5) * 0.25);
    #else
    return 1;
    #endif
}

#endif
