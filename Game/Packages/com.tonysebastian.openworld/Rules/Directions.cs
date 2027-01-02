using System;
using System.Numerics;

namespace OpenWorld.Rules
{
    /// <summary>The few sums with directions that more than one rule needs, so that no rule has to ask the engine for them.</summary>
    public static class Directions
    {
        const float AsGoodAsNothing = 1e-5f;

        /// <summary>The same way, one metre long; nothing stays nothing.</summary>
        public static Vector3 Unit(this Vector3 v)
        {
            float length = v.Length();
            return length > AsGoodAsNothing ? v / length : Vector3.Zero;
        }

        /// <summary>No longer than so much.</summary>
        public static Vector3 AtMost(this Vector3 v, float length)
        {
            float now = v.Length();
            return now > length ? v * (length / now) : v;
        }

        /// <summary>What is left of it across a direction: its part along that is taken out.</summary>
        public static Vector3 Across(this Vector3 v, Vector3 way)
        {
            float square = way.LengthSquared();
            return square < float.Epsilon ? v : v - way * (Vector3.Dot(v, way) / square);
        }

        /// <summary>Between two places, by a share that is held between 0 and 1.</summary>
        public static Vector3 Between(Vector3 from, Vector3 to, float share) => from + (to - from) * Maths.Clamp(share, 0f, 1f);

        /// <summary>Between two directions, turning evenly from one to the other; the share is held between 0 and 1.</summary>
        public static Vector3 Turning(Vector3 from, Vector3 to, float share)
        {
            share = Maths.Clamp(share, 0f, 1f);
            float one = from.Length();
            float other = to.Length();
            if (one < AsGoodAsNothing || other < AsGoodAsNothing)
            {
                return Between(from, to, share);
            }

            float cosine = Vector3.Dot(from, to) / (one * other);
            if (cosine > 1f - AsGoodAsNothing)
            {
                return Between(from, to, share);
            }

            float length = Maths.Lerp(one, other, share);
            Vector3 beside = cosine < AsGoodAsNothing - 1f ? Beside(from) : (to / other - from / one * cosine).Unit();
            float angle = MathF.Acos(Maths.Clamp(cosine, -1f, 1f)) * share;
            return (from / one * MathF.Cos(angle) + beside * MathF.Sin(angle)) * length;
        }

        // Straight back: there is no shorter way round, and any will do.
        static Vector3 Beside(Vector3 way)
        {
            Vector3 other = MathF.Abs(way.X) < 0.7f * way.Length() ? Vector3.UnitX : Vector3.UnitY;
            return other.Across(way).Unit();
        }
    }
}
