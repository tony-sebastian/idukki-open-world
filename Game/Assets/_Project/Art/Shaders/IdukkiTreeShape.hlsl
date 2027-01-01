// No two trees alike, though each kind is one model: where a tree stands decides how its trunk bends and how each limb turns, droops, how long it is, and which limbs it has lost. Tools/blender/make_trees.py
// writes into every point the joint of its limb and the limb's number (0: a plant without parts, left as it is; 1: the trunk; 2 and up: limbs). No draw more: all trees of a kind stay one call.
#ifndef IDUKKI_TREE_SHAPE
#define IDUKKI_TREE_SHAPE
#include "IdukkiWind.hlsl"

// Three dice from three whole numbers (the sum known as PCG). Whole numbers on purpose: the tree, its shadow and its depth are worked out apart, and have to get the very same.
float3 TreeDice(int3 from)
{
    uint3 v = asuint(from) * 1664525u + 1013904223u; v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y; v ^= v >> 16; v.x += v.y * v.z; v.y += v.z * v.x; v.z += v.x * v.y;
    return float3(v >> 8) / 16777216.0;
}

// How far the trunk has gone aside at a height: a lean that grows upwards, and a slow bend to and fro.
float2 TrunkAside(float high, float3 die)
{
    high = max(high, 0); float2 lean = (die.xy - 0.5) * 0.0045 * high * high; float turn = die.z * 6.28;
    return lean + float2(sin(high * 0.42 + turn), cos(high * 0.36 + turn) - cos(turn)) * 0.14 * saturate(high * 0.2);
}

struct TreePoint { float3 at, facing, along; };
// flat: the joint's x and z; rest: its height, and the number of the limb.
TreePoint Grown(float3 at, float3 facing, float3 along, float2 flat_, float2 rest)
{
    TreePoint o; o.at = at; o.facing = facing; o.along = along; if (rest.y < 0.5) return o;
    int2 seat = (int2)floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) * 8 + 0.5); float3 die = TreeDice(int3(seat, 1));
    if (rest.y < 1.5) { o.at.xz += TrunkAside(at.y, die); return o; }
    float3 limb = TreeDice(int3(seat, (int)(rest.y + 0.5)));
    float3 joint = float3(flat_.x, rest.x, flat_.y), q = at - joint; float s, c; sincos((limb.x - 0.5) * 1.0, s, c);
    float long_ = limb.z < 0.06 ? 0 : lerp(0.68, 1.06, limb.z); // one limb in sixteen is gone; none much longer, or it stands out alone and seems to float
    q.xz = float2(q.x * c - q.z * s, q.x * s + q.z * c); q.y += length(q.xz) * (limb.y - 0.65) * 0.42;
    o.at = joint + q * long_; o.at.xz += TrunkAside(joint.y, die);
    o.facing.xz = float2(facing.x * c - facing.z * s, facing.x * s + facing.z * c); o.along.xz = float2(along.x * c - along.z * s, along.x * s + along.z * c); return o;
}
#endif
