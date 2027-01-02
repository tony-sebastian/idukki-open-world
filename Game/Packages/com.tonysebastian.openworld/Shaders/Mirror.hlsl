// What stands round a piece of water, mirrored in it from the picture that is there already: a ray goes out from the water in longer and longer steps until it is behind something, and what is seen there is what it mirrors.
// Costs nothing where there is no water, needs no second look at the world (as the river's own mirror does, Rendering/WaterMirror), and knows only what is on the screen: elsewhere the sky is mirrored as before.
// Needs DeclareDepthTexture.hlsl and DeclareOpaqueTexture.hlsl. After what has long been done in games; written for this one.
#ifndef OPENWORLD_MIRROR_INCLUDED
#define OPENWORLD_MIRROR_INCLUDED

float _WorldMirrorSteps;          // how many steps, by the graphics level; 0: the sky alone

// The colour that is met, and in w how sure it is.
half4 MirroredFromThePicture(float3 from, float3 way, float2 pixel)
{
    int steps = (int)_WorldMirrorSteps; if (steps < 1) return 0;
    float reach = 0.35 * (0.6 + 0.8 * InterleavedGradientNoise(pixel, 0)), gone = 0, before = 0;
    UNITY_LOOP for (int k = 0; k < steps; k++)
    {
        gone += reach; float4 clip = TransformWorldToHClip(from + way * gone); if (clip.w < 0.05) return 0;
        float2 uv = clip.xy / clip.w * 0.5 + 0.5;
    #if UNITY_UV_STARTS_AT_TOP
        uv.y = 1 - uv.y;
    #endif
        if (any(uv != saturate(uv))) return 0;
        float there = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams), behind = clip.w - there;
        if (behind > 0)
        {
            if (behind > reach * 1.6 + 0.3) return 0;          // it went by behind a thing that stands nearer
            float share = saturate(before / max(before + behind, 1e-3)); float3 met = from + way * (gone - reach * (1 - share)); clip = TransformWorldToHClip(met); uv = clip.xy / clip.w * 0.5 + 0.5;
        #if UNITY_UV_STARTS_AT_TOP
            uv.y = 1 - uv.y;
        #endif
            float2 edge = min(uv, 1 - uv); return half4(SampleSceneColor(saturate(uv)), saturate(min(edge.x, edge.y) * 9) * saturate(2 - 2 * (k + 1.0) / (steps + 1.0)));
        }
        before = -behind; reach *= 1.55;
    }
    return 0;
}
#endif
