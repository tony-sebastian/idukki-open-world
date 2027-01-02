// The edge of a leaf or a blade. Where the chip takes several samples for each point of the picture (phones), a leaf that covers half a point fills half of its samples, and the edge is smooth
// for next to nothing: "alpha to coverage", AlphaToMask in the pass. Where there is one sample (computers, which smooth over time; mirrors) it is there or not, as before.
// The edge is made one point wide whatever the distance, as Ben Golus describes it ("Anti-aliased Alpha Test", 2017) and URP does in its own shaders.
#ifndef OPENWORLD_LEAF_EDGE
#define OPENWORLD_LEAF_EDGE
float _WorldHardLeaves; // 1: cut hard all the same, to measure and to compare

// How much of the point is covered, to be given out as alpha. Nothing at all of it: the point is left out.
half LeafEdge(half alpha, half cut)
{
    half width = fwidth(alpha);
    if (_AlphaToMaskAvailable == 0 || _WorldHardLeaves > 0.5) { clip(alpha - cut); return 1; }
    half covered = saturate((alpha - cut) / max(width, 0.0001) + 0.5); clip(covered - 0.05); return covered;
}
#endif
