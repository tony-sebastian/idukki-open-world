using System;

namespace Idukki.Rules.World
{
    /// <summary>
    /// Which town has its festival. One town in three at a time, and the feast moves on after a while; which towns is settled by the
    /// town's name and the time, so it is the same on every visit within one feast.
    /// </summary>
    public static class FestivalCalendar
    {
        /// <summary>How long a feast lasts before it moves on, in seconds.</summary>
        public const float Lasts = 1500f;

        /// <summary>The town has its festival at this time. The town the game begins in always has it during the first feast.</summary>
        public static bool IsOn(string town, bool whereTheGameBegins, float secondsSinceTheWorldBegan)
        {
            int feast = (int)MathF.Floor(secondsSinceTheWorldBegan / Lasts);
            if (whereTheGameBegins && feast == 0)
            {
                return true;
            }

            int lot = feast * 7;
            foreach (char letter in town)
            {
                lot = unchecked(lot * 31 + letter);
            }

            return Math.Abs(lot % 3) == 0;
        }
    }
}
