namespace OpenWorld.Rules.People
{
    /// <summary>
    /// How people keep clear of vehicles: out of the way of one that will be here in a moment. Children see it sooner and are quicker,
    /// and nothing on wheels ever meets them.
    /// </summary>
    public static class OutOfTheWay
    {
        /// <summary>Seconds between two looks.</summary>
        public const float LooksEvery = 0.12f;

        /// <summary>Further off than this, in metres, no vehicle is looked at.</summary>
        public const float LooksWithin = 45f;

        /// <summary>With a vehicle this near, a child has no body it could meet.</summary>
        public const float CloseTo = 4.5f;

        /// <summary>How long one jump aside lasts, in seconds.</summary>
        public const float Lasts = 0.65f;

        const float Stands = 1.2f;

        /// <summary>
        /// Whether he jumps aside for a vehicle: <paramref name="ahead"/> metres before it on its way (behind it, less than nothing),
        /// <paramref name="aside"/> metres beside that way, and it goes at <paramref name="speed"/> metres a second.
        /// </summary>
        public static bool Jumps(bool child, float ahead, float aside, float speed)
        {
            if (speed < Stands || ahead < -1f)
            {
                return false;
            }

            float inSeconds = ahead / speed;
            return inSeconds <= (child ? 2.6f : 1.3f) && aside <= (child ? 2.2f : 1.5f);
        }

        /// <summary>How fast he gets aside, in metres a second.</summary>
        public static float Quick(bool child) => child ? 5.5f : 3.8f;
    }
}
