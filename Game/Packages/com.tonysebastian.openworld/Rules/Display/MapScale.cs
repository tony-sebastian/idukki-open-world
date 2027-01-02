namespace OpenWorld.Rules.Display
{
    /// <summary>The line at the map's foot that says how long so many metres are.</summary>
    public static class MapScale
    {
        const float LongestLine = 260f;
        static readonly float[] Lengths = { 5000f, 2000f, 1000f, 500f, 200f, 100f };

        /// <summary>The longest round length whose line still fits.</summary>
        public static float Metres(float zoom)
        {
            foreach (float metres in Lengths)
            {
                if (metres * zoom < LongestLine)
                {
                    return metres;
                }
            }

            return Lengths[Lengths.Length - 1];
        }

        public static string Words(float metres)
        {
            return metres >= 1000f ? $"{metres / 1000f:0} km" : $"{metres:0} m";
        }
    }
}
