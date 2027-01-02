using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// A vehicle that lies on its side or its roof is rolled over as people do it: hard to get moving, easy once it is over the top, and always about
    /// its length, never end over end.
    /// </summary>
    public static class SettingUpright
    {
        /// <summary>Whoever pushes lets go when it falls by itself.</summary>
        public const float LetsGoAt = 0.8f;

        const float OnItsRoof = 150f;

        /// <summary>It lies more than 60 degrees from upright, and at rest.</summary>
        public static bool Overturned(float upright, float kmh) => upright < 0.5f && kmh < 4f;

        /// <summary>How far over it is, 0 to 1, for the share of the time that has gone.</summary>
        public static float Done(float share)
        {
            float even = Maths.SmoothStep(0f, 1f, share);
            return Maths.Lerp(even * even, even, even);
        }

        /// <summary>How far it is turned about its length in all, in degrees: the shorter way; from its roof, away from the pusher.</summary>
        public static float Turn(float toUpright, bool pusherOnItsRight)
        {
            if (MathF.Abs(toUpright) <= OnItsRoof)
            {
                return toUpright;
            }

            return pusherOnItsRight ? 180f : -180f;
        }
    }
}
