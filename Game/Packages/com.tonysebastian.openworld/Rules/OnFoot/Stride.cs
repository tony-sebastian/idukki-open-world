using System;
using System.Numerics;
using OpenWorld.Rules.Water;

namespace OpenWorld.Rules.OnFoot
{
    /// <summary>The ordinary movement of a person on foot: his pace, his jump, and when being off the ground is a fall.</summary>
    public static class Stride
    {
        /// <summary>At a run the last step of a jump throws him forward at no less than this, in metres a second.</summary>
        public const float LeapSpeed = 5.6f;

        const float LeapsFrom = 2.5f;
        const float PaceAfterAHardLanding = 0.35f;
        const float PaceUpAWetBank = 1.1f;
        const float Shallow = 0.15f;
        const float LongInTheAir = 0.35f;
        const float DroppingFast = -3f;
        const float BarelyDropping = -0.5f;

        /// <summary>
        /// How fast he goes for the pace he would keep on dry level ground: water drags, a hard landing takes a moment to walk off,
        /// and up a wet bank he goes on hands and feet.
        /// </summary>
        public static float Pace(float dry, float waterDepth, bool landing, bool scramblingOut)
        {
            float pace = dry * Wading.Pace(waterDepth);
            if (landing)
            {
                return pace * PaceAfterAHardLanding;
            }

            if (scramblingOut && waterDepth < Shallow)
            {
                return MathF.Min(pace, PaceUpAWetBank);
            }

            return pace;
        }

        /// <summary>
        /// The moment he jumps: how fast he leaves the ground, for the height the jump reaches. At a run it is a leap, higher and
        /// thrown forward; not out of water, which holds his legs.
        /// </summary>
        public static TakeOff TakeOff(Vector3 along, float waterDepth, float gravity, float standingHeight, float runningHeight)
        {
            float speed = along.Length();
            bool leap = speed > LeapsFrom;
            float height = leap ? runningHeight : standingHeight;
            float up = MathF.Sqrt(2f * gravity * height);
            if (leap && waterDepth < Shallow)
            {
                along = along / speed * MathF.Max(speed, LeapSpeed);
            }

            return new TakeOff(along, up);
        }

        /// <summary>Off the ground and going down: a fall, unless it is only the drop of a step.</summary>
        public static bool IsFalling(float secondsInTheAir, float rising)
        {
            bool more = secondsInTheAir > LongInTheAir || rising < DroppingFast;
            return more && rising < BarelyDropping;
        }

        /// <summary>His speed up or down a moment later: he falls, or is pressed to the ground a little (slopes, steps).</summary>
        public static float Falls(bool grounded, float up, float gravity, float seconds) => grounded ? -2f : up - gravity * seconds;
    }
}
