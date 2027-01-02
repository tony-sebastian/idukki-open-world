using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>
    /// The water at one place: how high its surface stands, which way and how fast it runs (metres a second; the rule is Rules/Water/WaterCourse), and half
    /// its width there.
    /// </summary>
    public readonly struct Water
    {
        public readonly float Surface;
        public readonly float HalfWidth;
        public readonly Vector3 Flow;
        public readonly bool Lake;

        public Water(float surface, Vector3 flow, float halfWidth, bool lake = false)
        {
            Surface = surface;
            Flow = flow;
            HalfWidth = halfWidth;
            Lake = lake;
        }
    }
}
