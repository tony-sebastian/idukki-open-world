using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// The driver's hands on the wheel. A key is either down or up, but hands take time: the wheel is turned at a human rate, and runs back faster than it
    /// was wound on. And nobody turns further than the vehicle can take at the speed it is doing.
    /// </summary>
    public sealed class Steering
    {
        const float LeftAtSpeed = 0.35f;
        const float Gravity = 9.81f;
        const float Degrees = 57.29578f;

        /// <summary>The furthest the front wheels turn, in degrees.</summary>
        public float MostDegrees { get; set; } = 34f;

        /// <summary>The lock shrinks towards this speed.</summary>
        public float FadesByKmh { get; set; } = 100f;

        /// <summary>Full locks a second, winding on.</summary>
        public float WindsOn { get; set; } = 2.6f;

        /// <summary>Full locks a second, running back.</summary>
        public float RunsBack { get; set; } = 4.5f;

        /// <summary>
        /// The lock is held to this much sideways acceleration, as a share of a fall: a three-wheeler tips before it slides. None leaves it unlimited (the
        /// jeep slides before it tips).
        /// </summary>
        public float WithinG { get; set; }

        /// <summary>The distance between the axles, in metres.</summary>
        public float Wheelbase { get; set; } = 2.1f;

        /// <summary>How far the wheel is turned: -1 full left to 1 full right.</summary>
        public float Taken { get; private set; }

        /// <summary>The furthest the front wheels may turn at the present speed, in degrees.</summary>
        public float LockNow { get; private set; } = 30f;

        /// <summary>The angle of the front wheels in degrees; positive steers right.</summary>
        public float Angle { get; private set; }

        public void Step(float wanted, float kmh, float dt)
        {
            bool unwinding = MathF.Abs(wanted) < MathF.Abs(Taken) || wanted * Taken < 0f;
            Taken = Maths.Towards(Taken, wanted, (unwinding ? RunsBack : WindsOn) * dt);
            LockNow = MathF.Min(MostDegrees * Maths.Lerp(1f, LeftAtSpeed, kmh / FadesByKmh), BeforeItTips(kmh / 3.6f));
            Angle = LockNow * Taken;
        }

        float BeforeItTips(float metresPerSecond)
        {
            if (WithinG <= 0f || metresPerSecond <= 1f)
            {
                return float.MaxValue;
            }

            return MathF.Atan(Wheelbase * WithinG * Gravity / (metresPerSecond * metresPerSecond)) * Degrees;
        }
    }
}
