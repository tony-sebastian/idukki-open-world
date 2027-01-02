namespace OpenWorld.Rules.People
{
    /// <summary>Where somebody is struck. Each has a shape of its own that goes with his bones (Runtime/People/PersonParts/BodyShape).</summary>
    public enum BodyPart
    {
        Head,
        Neck,
        Chest,
        Belly,
        Arm,
        Leg,
    }

    /// <summary>What it means to be struck there. A hundred points are as much as anybody bears.</summary>
    public static class Strike
    {
        /// <summary>As much as anybody bears.</summary>
        public const float Bears = 100f;

        const float OrdinaryCut = 15f;
        const float LightestCut = 0.6f;
        const float HeaviestCut = 1.3f;
        const float TakesAHeadFrom = 14f;
        const float AVest = 0.6f;
        const float LegsUpTo = 0.5f;
        const float TrunkUpTo = 0.82f;

        /// <summary>Head and neck.</summary>
        public static bool IsAbove(BodyPart part) => part == BodyPart.Head || part == BodyPart.Neck;

        /// <summary>What a cut costs: by the part, and by how fast the steel goes, in metres a second.</summary>
        public static float ByABlade(BodyPart part, float speed, bool wearsAVest)
        {
            float force = Maths.Clamp(speed / OrdinaryCut, LightestCut, HeaviestCut);
            bool covered = wearsAVest && (part == BodyPart.Chest || part == BodyPart.Belly);
            return CutAt(part) * force * (covered ? AVest : 1f);
        }

        /// <summary>A cut at the neck, fast enough, takes the head; so does the leaping stroke wherever it meets head or neck.</summary>
        public static bool Beheads(BodyPart part, float speed, bool leaps)
        {
            if (part == BodyPart.Neck)
            {
                return leaps || speed >= TakesAHeadFrom;
            }

            return part == BodyPart.Head && leaps;
        }

        /// <summary>How much more, or less, a blow counts there.</summary>
        public static float ByAFist(BodyPart part)
        {
            return part switch
            {
                BodyPart.Head => 1.6f,
                BodyPart.Neck => 1.4f,
                BodyPart.Arm => 0.6f,
                BodyPart.Leg => 0.6f,
                _ => 1f,
            };
        }

        /// <summary>From what speed on a vehicle kills whom it meets there, in metres a second: 50, 40 and 30 km/h.</summary>
        public static float AVehicleKillsFrom(BodyPart highest)
        {
            return highest switch
            {
                BodyPart.Leg => 13.9f,
                BodyPart.Arm => 13.9f,
                BodyPart.Head => 8.3f,
                BodyPart.Neck => 8.3f,
                _ => 11.1f,
            };
        }

        /// <summary>What part of somebody who stands is at a height, as a share of his own.</summary>
        public static BodyPart AtHeight(float share)
        {
            if (share < LegsUpTo)
            {
                return BodyPart.Leg;
            }

            return share < TrunkUpTo ? BodyPart.Chest : BodyPart.Head;
        }

        static float CutAt(BodyPart part)
        {
            return part switch
            {
                BodyPart.Head => 170f,
                BodyPart.Neck => 170f,
                BodyPart.Chest => 70f,
                BodyPart.Belly => 75f,
                BodyPart.Leg => 40f,
                _ => 35f,
            };
        }
    }
}
