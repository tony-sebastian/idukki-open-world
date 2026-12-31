namespace Idukki.Rules.People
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

        /// <summary>
        /// Out in the rain he puts his umbrella up. Those under a roof or with their hands full do not (<paramref name="canHoldOne"/>),
        /// a child does not, and one in five has forgotten it.
        /// </summary>
        public static bool TakesAnUmbrella(float raining, bool canHoldOne, bool child, int voice)
        {
            return raining > 0.12f && canHoldOne && !child && voice % 5 != 4;
        }

        /// <summary>How fast his legs go in the walking clip, for the speed he has: 1 as it was made.</summary>
        public static float LegsGo(float speed, float clipSpeed)
        {
            float slow = clipSpeed * 0.75f;
            return speed > 0.2f && speed < slow ? Maths.Clamp(speed / slow, 0.6f, 1f) : 1f;
        }
    }
}
