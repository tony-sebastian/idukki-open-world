namespace OpenWorld.Rules.Vehicles
{
    /// <summary>What the vehicle beside him offers.</summary>
    public enum AtTheDoor
    {
        Nothing,

        /// <summary>He can get in.</summary>
        GetIn,

        /// <summary>It lies on its side or roof, and he can push it back onto its wheels.</summary>
        SetUpright,
    }

    /// <summary>Getting into a vehicle: from how far, into which, and what can be done with one that has rolled over.</summary>
    public static class Boarding
    {
        /// <summary>How far from the door he may stand, in metres.</summary>
        public const float Reach = 2.6f;

        /// <summary>One that has rolled over has its doors anywhere: this near to any part of it will do.</summary>
        public const float ReachOfOverturned = 1.8f;

        const float GoesByAbove = 12f;

        /// <summary>Nobody gets into a vehicle as it goes by.</summary>
        public static bool GoesBy(float speedKmh) => speedKmh > GoesByAbove;

        /// <summary>Whether he is near enough: <paramref name="metresAway"/> from the door, or from any part of one that has rolled over.</summary>
        public static bool InReach(float metresAway, bool overturned) => metresAway < (overturned ? ReachOfOverturned : Reach);

        /// <summary>
        /// What the nearest vehicle offers a man on foot. <paramref name="usable"/>: it neither burns nor is a wreck;
        /// <paramref name="walking"/>: he is on his feet, not climbing, swimming or lying.
        /// </summary>
        public static AtTheDoor Offer(bool usable, bool overturned, bool walking)
        {
            if (!usable)
            {
                return AtTheDoor.Nothing;
            }

            if (overturned)
            {
                return AtTheDoor.SetUpright;
            }

            return walking ? AtTheDoor.GetIn : AtTheDoor.Nothing;
        }
    }
}
