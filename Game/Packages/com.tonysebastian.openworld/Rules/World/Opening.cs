namespace OpenWorld.Rules.World
{
    /// <summary>
    /// How the game opens: at another part of the day than the last time, and not always in fair weather (the owner, 2027-01-01: "whenever I am opening the
    /// game it should open at a different time ... I never saw the night"). Chance comes in as numbers from 0 to 1.
    /// </summary>
    public static class Opening
    {
        // The parts of a day, by the hour in their middle; each is as likely as another.
        static readonly float[] Parts = { 5.2f, 6.8f, 9.5f, 12.5f, 15.5f, 17.9f, 20f, 22f, 0.3f };
        const float Wavers = 0.7f; // hours to either side

        /// <summary>The hour it opens at: never in the part of the day it was when he left.</summary>
        public static float Hour(float left, float part, float within)
        {
            int last = PartOf(left);
            int next = (last + 1 + (int)Maths.Clamp(part * (Parts.Length - 1), 0f, Parts.Length - 2)) % Parts.Length;
            return Maths.Repeat(Parts[next] + (within * 2f - 1f) * Wavers, 24f);
        }

        /// <summary>The weather it opens in. It hangs in the valleys as mist in the early morning only.</summary>
        public static WeatherKind Weather(float hour, float roll)
        {
            bool early = hour is > 4f and < 9f;
            return roll < 0.50f ? WeatherKind.Clear
                : roll < 0.70f ? WeatherKind.Cloudy
                : roll < 0.80f ? (early ? WeatherKind.Mist : WeatherKind.Cloudy)
                : roll < 0.95f ? WeatherKind.Rain
                : WeatherKind.Downpour;
        }

        static int PartOf(float hour)
        {
            int nearest = 0;
            for (int i = 1; i < Parts.Length; i++)
            {
                if (Apart(hour, Parts[i]) < Apart(hour, Parts[nearest]))
                {
                    nearest = i;
                }
            }

            return nearest;
        }

        static float Apart(float a, float b)
        {
            float d = Maths.Repeat(a - b, 24f);
            return d > 12f ? 24f - d : d;
        }
    }
}
