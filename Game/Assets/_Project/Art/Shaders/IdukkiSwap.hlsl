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

#endif
