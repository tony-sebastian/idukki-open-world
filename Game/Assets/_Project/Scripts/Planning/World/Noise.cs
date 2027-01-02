using System;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>
    /// The uneven in the world: smooth chance, the same at the same place. It is the engine's own, and cannot be had without the engine running: a quick test
    /// puts another in its place.
    /// </summary>
    public static class Noise
    {
        public static Func<float, float, float> Of { get; set; } = Mathf.PerlinNoise;

        /// <summary>0 to 1, seldom far from the half.</summary>
        public static float At(float x, float y) => Of(x, y);

        /// <summary>Two scales of it mixed, 0 to 1.</summary>
        public static float Mixed(float wx, float wz, float scale, float seed) =>
            At(wx / scale + seed, wz / scale + seed * 1.7f) * 0.6f
            + At(wx / (scale * 0.37f) + seed * 2.3f, wz / (scale * 0.37f) + seed) * 0.4f;
    }
}
