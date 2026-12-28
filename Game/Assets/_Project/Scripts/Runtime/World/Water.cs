using UnityEngine;

namespace Idukki.World
{
    /// <summary>The water at one place: how high its surface stands, which way and how fast it runs (metres a second), and half its width there.</summary>
    public readonly struct Water
    {
        public readonly float Surface, HalfWidth; public readonly Vector3 Flow; public readonly bool Lake;
        public Water(float surface, Vector3 flow, float halfWidth, bool lake = false) { Lake = lake; Surface = surface; Flow = flow; HalfWidth = halfWidth; }

        /// <summary>
        /// How fast a stream runs, from how steeply it falls and how wide it is (Manning's rule for a stony bed): a wide river on a slope of 1 in 500 runs at
        /// about 1.3 m/s, a brook on 1 in 10 at about 3. Still water does not run at all.
        /// </summary>
        public static float Speed(float slope, float halfWidth) { if (slope < 1e-4f) return 0f; float deep = Mathf.Lerp(0.35f, 1.6f, Mathf.InverseLerp(1f, 12f, halfWidth)); return Mathf.Min(3.2f, Mathf.Pow(deep, 0.667f) / 0.05f * Mathf.Sqrt(slope)); }
    }
}
