using OpenWorld.Rules.Water;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>The beds under the rivers.</summary>
    public static class RiverBeds
    {
        public static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 2f), Mathf.RoundToInt(p.y * 2f));

        /// <summary>How deep the bed is cut under the surface: pools and shallows by turns, deeper where it is wide. By the place in the world, so both sides
        /// of a seam agree.</summary>
        public static float Depth(Run water, int i, Vector2 shift)
        {
            Vector2 p = water.P[i] + shift;
            float pool = Noise.At(p.x * 0.017f + 40f, p.y * 0.017f + 90f);
            return water.Way.cls == "river" ? RiverSize.RiverDepth(pool) : RiverSize.StreamDepth(WorldWindow.BedHalf(water, i), pool);
        }
    }
}
