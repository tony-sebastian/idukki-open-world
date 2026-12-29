using System;

namespace Idukki.Rules
{
    /// <summary>The few sums every rule needs, so that no rule has to ask the engine for them.</summary>
    public static class Maths
    {
        /// <summary>The value between two ends, by a share that is held between 0 and 1.</summary>
        public static float Lerp(float from, float to, float share)
        {
            float held = Clamp(share, 0f, 1f);
            return from + (to - from) * held;
        }

        /// <summary>How far a value has come from one end to the other, between 0 and 1.</summary>
        public static float InverseLerp(float from, float to, float value)
        {
            if (from == to) return 0f;
            float share = (value - from) / (to - from);
            return Clamp(share, 0f, 1f);
        }

        /// <summary>The value between two ends, by a share that eases in and out and is held between 0 and 1.</summary>
        public static float SmoothStep(float from, float to, float share)
        {
            float held = Clamp(share, 0f, 1f);
            float eased = -2f * held * held * held + 3f * held * held;
            return to * eased + from * (1f - eased);
        }

        /// <summary>A value wrapped round into the stretch from 0 up to a length, as the hours of a clock are.</summary>
        public static float Repeat(float value, float length)
        {
            float wrapped = value - MathF.Floor(value / length) * length;
            return Clamp(wrapped, 0f, length);
        }

        /// <summary>A value brought closer to its goal by no more than a step, never past it.</summary>
        public static float Towards(float value, float goal, float step)
        {
            float left = goal - value;
            if (MathF.Abs(left) <= step) return goal;
            return value + MathF.Sign(left) * step;
        }

        /// <summary>A value kept inside two limits.</summary>
        public static float Clamp(float value, float least, float most)
        {
            if (value < least) return least;
            if (value > most) return most;
            return value;
        }
    }
}
