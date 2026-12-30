using System;

namespace Idukki.Rules.Home
{
    /// <summary>The screen going dark as he falls asleep and light again as he wakes: 0 is light, 1 is dark.</summary>
    public static class Darkness
    {
        /// <summary>How fast it goes dark, in shares of the whole a second.</summary>
        public const float Falls = 1.4f;

        /// <summary>How fast it lifts.</summary>
        public const float Lifts = 1.1f;

        /// <summary>The first step into the dark: anything above nothing counts as dark, and he can do nothing else meanwhile.</summary>
        public const float Begins = 0.01f;

        /// <summary>A step darker.</summary>
        public static float Darker(float dark, float dt)
        {
            return MathF.Min(1f, dark + dt * Falls);
        }

        /// <summary>A step lighter.</summary>
        public static float Lighter(float dark, float dt)
        {
            return MathF.Max(0f, dark - dt * Lifts);
        }
    }
}
