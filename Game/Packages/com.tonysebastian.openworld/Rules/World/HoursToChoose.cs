using System;
using System.Collections.Generic;

namespace OpenWorld.Rules.World
{
    /// <summary>The hours he can set the clock to in the settings, three apart: one sees how each looks without waiting for it.</summary>
    public static class HoursToChoose
    {
        /// <summary>From one morning to the end of the night.</summary>
        public static readonly IReadOnlyList<float> All = new[] { 6f, 9f, 12f, 15f, 18f, 21f, 0f, 3f };

        /// <summary>As a person says it: "9 am", "12 noon", "12 midnight".</summary>
        public static string Word(float hour)
        {
            int h = (int)hour;
            return h switch
            {
                0 => "12 midnight",
                12 => "12 noon",
                < 12 => $"{h} am",
                _ => $"{h - 12} pm",
            };
        }

        /// <summary>Which of them the clock stands nearest to, round midnight too.</summary>
        public static int Nearest(float hour)
        {
            int best = 0;
            for (int i = 1; i < All.Count; i++)
            {
                if (Away(All[i], hour) < Away(All[best], hour))
                {
                    best = i;
                }
            }

            return best;
        }

        static float Away(float a, float b)
        {
            float between = Maths.Repeat(a - b, 24f);
            return Math.Min(between, 24f - between);
        }
    }
}
