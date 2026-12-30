namespace Idukki.Rules.Home
{
    /// <summary>His own vehicle and the yard of his house: when he sleeps it is brought home and put right, unless it stands there whole.</summary>
    public static class Yard
    {
        /// <summary>Within so many metres of its parking place it counts as standing in the yard.</summary>
        public const float Reach = 30f;

        /// <summary>How upright it must stand: the height of its own "up", 1 when level.</summary>
        public const float Upright = 0.8f;

        /// <summary>It is in the world, in the yard and on its wheels.</summary>
        public static bool StandsThere(bool inTheWorld, float metresFromItsPlace, float up)
        {
            return inTheWorld && metresFromItsPlace < Reach && up > Upright;
        }

        /// <summary>It has to be fetched or mended.</summary>
        public static bool MustBeBrought(bool standsThere, bool hurt)
        {
            return !standsThere || hurt;
        }
    }
}
