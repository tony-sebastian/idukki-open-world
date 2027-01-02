using System.Numerics;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>A vehicle has run into him on foot: at a walk it only pushes him; faster it throws him along its way, and hurts him by its speed.</summary>
    public static class Knocked
    {
        /// <summary>Slower than this it only pushes him, in metres a second straight at him.</summary>
        public const float ThrownAbove = 2.5f;

        /// <summary>Not again before so many seconds: one blow is one blow.</summary>
        public const float OnceIn = 1f;

        const float HurtByEachMetreASecond = 5f;
        const float TakesOfItsSpeed = 0.7f;
        const float LiftsHim = 0.16f;
        const float LiftsAtMost = 3.4f;
        const float Fastest = 14f;

        /// <summary>He is thrown.</summary>
        public static bool IsThrown(float straightAtHim) => straightAtHim > ThrownAbove;

        /// <summary>What the blow itself costs him, in points; the road he falls on is counted by <see cref="Landing"/>.</summary>
        public static float Hurt(float straightAtHim) => Maths.Clamp(straightAtHim - ThrownAbove, 0f, 100f) * HurtByEachMetreASecond;

        /// <summary>The speed he flies off with.</summary>
        public static Vector3 Flies(Vector3 itsSpeed)
        {
            var along = new Vector3(itsSpeed.X, 0f, itsSpeed.Z);
            float fast = along.Length();
            if (fast < 0.01f)
            {
                return Vector3.Zero;
            }

            float his = Maths.Clamp(fast * TakesOfItsSpeed, 0f, Fastest);
            return along / fast * his + Vector3.UnitY * Maths.Clamp(0.8f + fast * LiftsHim, 0f, LiftsAtMost);
        }
    }
}
