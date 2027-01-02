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
    }
}
