using System.Numerics;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>Getting up onto something or over it: what a person can climb without a run-up, how long it takes, and the way his body goes.</summary>
    public static class ClimbOver
    {
        /// <summary>The lowest thing that is climbed and not simply walked up, in metres: a step too high for a stride.</summary>
        public const float Lowest = 0.45f;

        /// <summary>The highest: a wall he can just reach the top of.</summary>
        public const float Highest = 2.15f;

        const float QuickestClimb = 0.42f;
        const float LongerForEachMetre = 0.34f;

        /// <summary>A height a person gets up on.</summary>
        public static bool CanBeClimbed(float height)
        {
            return height >= Lowest && height <= Highest;
        }

        /// <summary>How long the climb takes, in seconds.</summary>
        public static float Seconds(float height)
        {
            return QuickestClimb + LongerForEachMetre * height;
        }

        /// <summary>
        /// Where he is, so far through the climb (0 to 1): first in to the wall, up it while his hands are on the top, then over the
        /// edge to where he will stand.
        /// </summary>
        public static Vector3 Where(Vector3 from, Vector3 top, Vector3 to, float done)
        {
            float up = Maths.SmoothStep(0f, 1f, Maths.InverseLerp(0f, 0.72f, done));
            float over = Maths.SmoothStep(0f, 1f, Maths.InverseLerp(0.5f, 1f, done));
            var atTheWall = new Vector3(top.X, from.Y, top.Z);
            Vector3 low = Vector3.Lerp(from, atTheWall, Maths.InverseLerp(0f, 0.4f, done));
            low.Y = Maths.Lerp(from.Y, to.Y, up);
            return Vector3.Lerp(low, to, over);
        }
    }
}
