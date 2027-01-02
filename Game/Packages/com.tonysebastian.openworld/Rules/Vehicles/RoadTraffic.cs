using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// The other vehicles on the roads round the player. A handful is enough, because they go with him: one that is left behind, or is
    /// stuck where nobody sees it, is put on the road again somewhere ahead. Fewer on the lowest graphics level, fewer late in the evening.
    /// </summary>
    public static class RoadTraffic
    {
        /// <summary>A vehicle is put on the road no nearer to the player than this, in metres.</summary>
        public const float Nearest = 85f;

        /// <summary>Nor further than this.</summary>
        public const float Furthest = 230f;

        /// <summary>Seconds between two looks at who is still wanted.</summary>
        public const float LooksEvery = 0.7f;

        /// <summary>No two are put on the road closer together than this, in metres.</summary>
        public const float Apart = 20f;

        /// <summary>How often a place is looked for before it is given up until the next look.</summary>
        public const int Tries = 60;

        const float LeftBehind = 290f;
        const float GivesUpAfter = 9f;
        const float TooNearToVanish = 40f;
        const float OutOfSightAnyway = 150f;
        const float OnItsSide = 0.4f;
        const float ShareLateInTheEvening = 0.35f;

        const float MinnalFrom = 18.5f;
        const float MinnalUntil = 6f;

        /// <summary>The fourth on the road is a bus, and at night the first.</summary>
        public static bool BusIsNext(bool oneIsOut, int others, float hour) => !oneIsOut && (others >= 3 || MinnalRuns(hour));

        /// <summary>The Minnal is a night service: it sets out towards seven in the evening and arrives about six. By day the Super Fast runs.</summary>
        public static bool MinnalRuns(float hour) => hour >= MinnalFrom || hour < MinnalUntil;

        /// <summary>Whether a bus whose hours are over can be taken off the road: nobody sees it, and it is not near.</summary>
        public static bool BusMayGo(float metresAway, bool seen) => !seen && metresAway > OutOfSightAnyway;

        /// <summary>How many drive about. <paramref name="late"/> is 0 by day and 1 when people have gone to bed.</summary>
        public static int Wanted(int most, int fewest, bool lowestGraphics, float late)
        {
            float wanted = (lowestGraphics ? fewest : most) * Maths.Lerp(1f, ShareLateInTheEvening, late);
            return Math.Max(1, (int)MathF.Round(wanted));
        }

        /// <summary>
        /// Whether a vehicle is taken from where it is and put on the road again: left far behind; or, where nobody sees it, stuck, lost
        /// or lying on its side (<paramref name="upright"/>: 1 on its wheels, 0 on its side).
        /// </summary>
        public static bool SentAgain(float metresAway, bool seen, float stuckFor, bool lost, float upright)
        {
            if (metresAway > LeftBehind)
            {
                return true;
            }

            if (seen || metresAway <= TooNearToVanish)
            {
                return false;
            }

            return stuckFor > GivesUpAfter || lost || upright < OnItsSide;
        }

        /// <summary>Whether a place is far enough, and not too far, for a vehicle to be put there; and the road wide enough for it.</summary>
        public static bool FitsThere(float metresAway, float halfRoad, float halfRoadNeeded)
        {
            return metresAway >= Nearest && metresAway <= Furthest && halfRoad >= halfRoadNeeded;
        }

        /// <summary>Whether it matters there that he sees the place. Further off nobody notices a vehicle that begins to be there.</summary>
        public static bool WouldBeNoticed(float metresAway)
        {
            return metresAway < OutOfSightAnyway;
        }
    }
}
