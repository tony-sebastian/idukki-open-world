#ifndef OPENWORLD_SWAP_INCLUDED
#define OPENWORLD_SWAP_INCLUDED

// One level of a tree goes over into the next. On a computer in scattered points, which are smoothed away over time; on a phone, where nothing
// smooths them, in one step half way (_WorldSwapAtOnce, set by QualityLevels): scattered there, a tree that stood in between stayed speckled.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
float _WorldSwapAtOnce;

// The trees near him are drawn by ourselves, all of a kind in one go (Runtime/World/TreeParts). Then the engine tells no share: each works out its own by how high it stands in the picture, from the
// same numbers that chose its shape (Rules/World/ShapeSteps; change both together).
float4 _ShapeSeen;  // x: the share of the picture a tree takes a metre away; y: the height of its middle; w: 1 if they are drawn so
float4 _ShapeSteps; // it ends, it begins to go; the finer one ended, began to go
float4 _ShapeEye;

// As unity_LODFade.x: of the shape that goes 1 to 0, of the one that comes -1 to 0.
float ShapeShare()
{
    if (_ShapeSeen.w < 0.5) return unity_LODFade.x;
    float3 middle = mul(UNITY_MATRIX_M, float4(0, _ShapeSeen.y, 0, 1)).xyz;
    float high = _ShapeSeen.x * length(float3(UNITY_MATRIX_M._m01, UNITY_MATRIX_M._m11, UNITY_MATRIX_M._m21)) / max(distance(middle, _ShapeEye.xyz), 0.01);
    if (high < _ShapeSteps.y) return saturate((high - _ShapeSteps.x) / (_ShapeSteps.y - _ShapeSteps.x));
    return min(-saturate((high - _ShapeSteps.z) / (_ShapeSteps.w - _ShapeSteps.z)), -0.0001);
}

void Swap(float4 clipPosition)
{
    float share = ShapeShare();
    half point_ = _WorldSwapAtOnce > 0.5 ? 0.5 : SAMPLE_TEXTURE2D(_DitheringTexture, sampler_PointRepeat, clipPosition.xy * _DitheringTextureInvSize).a; // the engine's own scattering
    clip(share - CopySign(point_, share));
}

// The same where the chip takes several samples for a point (phones): first the new shape comes in over the old one, which is whole as long; then the old one goes. A crown is never
// thinner in between, and no step is seen (the owner, 2027-01-01: "trees are growing, the leaves are changing whenever I am moving"). How much of the point this shape covers, 0 to 1.
half SwapCover(float4 clipPosition)
{
    #if defined(LOD_FADE_CROSSFADE)
    half share = ShapeShare(), there = share > 0 ? share : 1 + share; return saturate(there * 2 + (InterleavedGradientNoise(clipPosition.xy, 0) - 0.5) * 0.25);
    #else
    return 1;
    #endif
}

// The last swap of all: from a tree of its own to its card in the far forest (OpenWorld/FarForest). Each tree by itself, by how far it stands from him, over some metres (Rules/World/TreeCells.CardShare,
// word for word): before, all trees of a cell of 128 metres went over in one picture, and he saw it from the jeep (P-0121).
float4 _WorldTreesEye; // where he is; w: as far as this there are trees of their own, in metres (0: they stay everywhere)
half _Stays;            // 1: a tree that has no card in the forest (those of the town)

float CardShare(float2 root)
{
    return _WorldTreesEye.w <= 0 ? 0 : saturate((distance(root, _WorldTreesEye.xz) - _WorldTreesEye.w) / 22.0 + 1.0);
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
