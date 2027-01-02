using System;

namespace OpenWorld.Rules.People
{
    /// <summary>
    /// People on their way along the roads. Like the traffic they are a few who go with the player: more in a village than between
    /// villages, fewer in the evening and hardly anybody at night; one left behind is taken away where nobody sees it and set on the
    /// road again further on.
    /// </summary>
    public static class RoadWalkers
    {
        /// <summary>Nobody is set on the road nearer to the player than this, in metres.</summary>
        public const float Nearest = 55f;

        /// <summary>Nor further than this.</summary>
        public const float Furthest = 130f;

        /// <summary>Further behind than this, a walker is taken away whoever sees it.</summary>
        public const float LeftBehind = 165f;

        /// <summary>Seconds between two looks at who is still wanted.</summary>
        public const float LooksEvery = 0.45f;

        /// <summary>A shop within so many metres means he is in a village.</summary>
        public const float VillageWithin = 230f;

        const float ArrivedWithin = 1.4f;
        const float HardlyMoved = 0.2f;
        const float StoodTooLong = 14f;

        /// <summary>
        /// How many walk the roads round him. <paramref name="here"/> is how many the place has (a village or the open road);
        /// <paramref name="graphicsLevel"/> 0 is the lowest; <paramref name="dark"/> 0 by day and 1 at night;
        /// <paramref name="late"/> 1 when people have gone to bed.
        /// </summary>
        public static int Wanted(int here, int graphicsLevel, float dark, float late)
        {
            int wanted = here;
            if (graphicsLevel <= 0)
            {
                wanted = Math.Max(1, here / 3);
            }

            if (graphicsLevel == 1)
            {
                wanted = Math.Max(2, here / 2);
            }

            float share = Maths.Lerp(Maths.Lerp(1f, 0.6f, dark), 0.1f, late);
            return (int)MathF.Round(wanted * share);
        }

        /// <summary>He has come to the point he was walking to.</summary>
        public static bool Arrived(float metresToGo)
        {
            return metresToGo < ArrivedWithin;
        }

        /// <summary>How long a walker has stood in one place, after another look: it starts again whenever he has moved.</summary>
        public static float Stood(float stoodFor, float metresMovedSinceTheLastLook)
        {
            return metresMovedSinceTheLastLook < HardlyMoved ? stoodFor + LooksEvery : 0f;
        }

        /// <summary>
        /// Whether a walker is taken away: left far behind; or, where nobody sees it, stuck for a long time, or one of too many.
        /// </summary>
        public static bool TakenAway(float metresAway, float stoodFor, bool seen, bool tooMany)
        {
            if (metresAway >= LeftBehind)
            {
                return true;
            }

            if (seen)
            {
                return false;
            }

            if (stoodFor > StoodTooLong && metresAway > 25f)
            {
                return true;
            }

            return tooMany && metresAway > 60f;
        }

        /// <summary>Far enough from him for somebody to be set on the road there.</summary>
        public static bool FarEnoughToAppear(float metresAway)
        {
            return metresAway >= Nearest;
        }

        /// <summary>Two walk together: two times in five, by a roll of 0 to 4.</summary>
        public static bool Pair(int rollOfFive)
        {
            return rollOfFive < 2;
        }

        /// <summary>
        /// The side of the road he keeps to, by a roll of 0 to 3: most walk on the right (1), towards what comes; one in four on the
        /// left (-1).
        /// </summary>
        public static float Side(int rollOfFour)
        {
            return rollOfFour == 0 ? -1f : 1f;
        }
    }
}
