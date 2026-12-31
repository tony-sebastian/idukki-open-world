namespace Idukki.Rules.Water
{
    /// <summary>Which places suit a crocodile.</summary>
    public static class CrocodilePlaces
    {
        /// <summary>It swims in water deeper than this, in metres.</summary>
        public const float SwimsIn = 0.55f;

        /// <summary>It goes to live where the water is deeper than this.</summary>
        public const float DivesIn = 0.9f;

        /// <summary>It walks into water deeper than this.</summary>
        public const float WadesIn = 0.12f;

        const float LeastWayOut = 3f;
        const float TurningCosts = 0.045f;
        const float ThroughHim = 0.9f;

        /// <summary>To lie in the sun: just above the water, and flat enough.</summary>
        public static bool IsABank(float aboveTheWater, float uneven)
        {
            return aboveTheWater > 0.05f && aboveTheWater < 0.6f && uneven < 0.35f;
        }

        /// <summary>The depth from which water carries it as it goes now: walking, it is in the water sooner.</summary>
        public static float FloatsFrom(CrocodileMood mood) => mood == CrocodileMood.Walking ? WadesIn : SwimsIn;

        /// <summary>Out of the water, neither walking there on purpose nor lying there, it has run aground.</summary>
        public static bool RunsAground(CrocodileMood mood, bool wet) =>
            !wet && mood is not (CrocodileMood.Walking or CrocodileMood.Basking);

        /// <summary>How good a way out is, the higher the better: far from him, little to turn, not past his legs. None where the water ends at once.</summary>
        /// <param name="open">Metres of water to dive in that way.</param>
        /// <param name="endsFromHim">How far from him it leads, in metres.</param>
        /// <param name="turns">How far it must turn, in degrees.</param>
        /// <param name="passesHimAt">How near him it begins, in metres.</param>
        public static float? WayOut(float open, float endsFromHim, float turns, float passesHimAt)
        {
            if (open < LeastWayOut)
            {
                return null;
            }

            return endsFromHim - TurningCosts * turns - (passesHimAt < ThroughHim ? 3f : 0f);
        }
    }
}
