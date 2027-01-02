namespace OpenWorld.Rules.People
{
    /// <summary>
    /// How much is done for somebody by how far off he is: the further, the less often he thinks and moves, and the less of him is drawn.
    /// </summary>
    public static class Attention
    {
        const float EveryPictureWithin = 35f;
        const float EverySecondWithin = 65f;
        const float ShadowWithin = 50f;
        const float FeetWithin = 30f;
        const float GoneFrom = 45f;
        const float GoneAfter = 12f;

        /// <summary>He thinks and moves in every so many pictures. <paramref name="pressing"/>: he fights or staggers.</summary>
        public static int Every(float metresAway, bool pressing)
        {
            if (pressing || metresAway < EveryPictureWithin)
            {
                return 1;
            }

            return metresAway < EverySecondWithin ? 2 : 4;
        }

        public static bool CastsAShadow(float metresAway) => metresAway < ShadowWithin;

        /// <summary>His feet feel the ground they stand on.</summary>
        public static bool FeelsTheGround(float metresAway) => metresAway < FeetWithin;

        /// <summary>Somebody who got down and walked away is gone for good once nobody would miss him.</summary>
        public static bool IsGone(float leftFor, float metresAway) => leftFor > GoneAfter && metresAway > GoneFrom;
    }
}
