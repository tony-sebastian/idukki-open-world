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

// The last swap of all: from a tree of its own to its card in the far forest (Idukki/FarForest). Each tree by itself, by how far it stands from him, over some metres (Rules/World/TreeCells.CardShare,
// word for word): before, all trees of a cell of 128 metres went over in one picture, and he saw it from the jeep (P-0121).
float4 _IdukkiTreesEye; // where he is; w: as far as this there are trees of their own, in metres (0: they stay everywhere)
half _Stays;            // 1: a tree that has no card in the forest (those of the town)

float CardShare(float2 root)
{
    return _IdukkiTreesEye.w <= 0 ? 0 : saturate((distance(root, _IdukkiTreesEye.xz) - _IdukkiTreesEye.w) / 22.0 + 1.0);
}

// Of the tree that is drawn now: 0 it is itself, 1 only its card is left.
float Handed() { return _Stays > 0.5 ? 0 : CardShare(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23)); }

// A tree that is all card is drawn nowhere.
void Gone(inout float4 clipPosition, float handed) { if (handed >= 1) clipPosition = float4(2, 2, 2, 1); }

// How much of a point each of the two covers. First the card comes in under the tree, which is whole as long; then the tree goes. So the crown never gets thin in between.
half OwnCover(float4 clipPosition, half handed) { return saturate(2 - 2 * handed + (InterleavedGradientNoise(clipPosition.xy, 0) - 0.5) * 0.25); }
half CardCover(float4 clipPosition, half handed) { return saturate(2 * handed + (InterleavedGradientNoise(clipPosition.xy, 0) - 0.5) * 0.25); }

// Where a point is there or not there: scattered points in the same shares.
void OwnLeaves(float4 clipPosition, half handed) { if (handed > 0) clip(2 - 2 * handed - InterleavedGradientNoise(clipPosition.xy, 1)); }
void CardComes(float4 clipPosition, half handed) { if (handed < 1) clip(2 * handed - InterleavedGradientNoise(clipPosition.yx, 2)); }

#endif
