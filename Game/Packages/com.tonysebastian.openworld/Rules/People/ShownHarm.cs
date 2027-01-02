using System;

namespace OpenWorld.Rules.People
{
    /// <summary>From which side of him it came.</summary>
    public enum CameFrom
    {
        Front,
        Back,
        Left,
        Right,
    }

    /// <summary>How somebody is seen to take it. Each is a movement of that name (docs/CHARACTERS.md, "Licensed movements").</summary>
    public enum Taken
    {
        HitHead,
        HitHeadLeft,
        HitHeadRight,
        HitChest,
        HitBack,
        HitLeft,
        HitRight,
        HitBelly,

        /// <summary>He goes down on his knees, holding his belly, and comes up again.</summary>
        HitBellyHard,

        FallLeg,
        FallBack,
        FallForward,

        /// <summary>He flies back from what met him, and lands on his back.</summary>
        Thrown,

        /// <summary>From behind: he flies before it.</summary>
        ThrownForward,
        DieBack,
        DieForward,
        DieBelly,
        DieThrown,
        RiseBack,
        RiseFront,
    }

    /// <summary>How he gets about from then on.</summary>
    public enum Goes
    {
        Well,

        /// <summary>He drags a leg.</summary>
        Limps,

        /// <summary>He holds his arm.</summary>
        HoldsHisArm,
    }

    /// <summary>What it looks like when somebody is struck: by where it met him, from which side, and what it did.</summary>
    public static class ShownHarm
    {
        const float ThrowsFrom = 5f;

        /// <param name="degrees">Where it came from, against the way he faces: 0 before him, 90 on his right.</param>
        public static CameFrom Side(float degrees)
        {
            float off = Math.Abs(degrees);
            if (off <= 50f)
            {
                return CameFrom.Front;
            }

            if (off >= 130f)
            {
                return CameFrom.Back;
            }

            return degrees > 0f ? CameFrom.Right : CameFrom.Left;
        }

        /// <summary>He keeps his feet.</summary>
        /// <param name="kneels">A cut in the belly brings him to his knees. A woman's clothes are not made for that: she doubles over.</param>
        public static Taken Staggers(BodyPart part, CameFrom side, bool kneels)
        {
            if (side == CameFrom.Back)
            {
                return Taken.HitBack;
            }

            if (Strike.IsAbove(part))
            {
                return side == CameFrom.Front ? Taken.HitHead
                    : side == CameFrom.Left ? Taken.HitHeadLeft
                    : Taken.HitHeadRight;
            }

            if (part == BodyPart.Belly)
            {
                return kneels ? Taken.HitBellyHard : Taken.HitBelly;
            }

            if (side == CameFrom.Front)
            {
                return Taken.HitChest;
            }

            return side == CameFrom.Left ? Taken.HitLeft : Taken.HitRight;
        }

        /// <summary>He is knocked down where he stands.</summary>
        public static Taken Falls(BodyPart part, CameFrom side)
        {
            if (side == CameFrom.Back)
            {
                return Taken.FallForward;
            }

            return part == BodyPart.Leg ? Taken.FallLeg : Taken.FallBack;
        }

        public static Taken Dies(BodyPart part, CameFrom side)
        {
            if (side == CameFrom.Back)
            {
                return Taken.DieForward;
            }

            return part == BodyPart.Belly ? Taken.DieBelly : Taken.DieBack;
        }

        /// <summary>A vehicle meets him: slowly it takes his legs from under him, faster it throws him.</summary>
        /// <param name="speed">In metres a second, straight at him.</param>
        public static Taken ByAVehicle(CameFrom side, float speed, bool dies)
        {
            if (dies)
            {
                return side == CameFrom.Back ? Taken.DieForward : Taken.DieThrown;
            }

            if (speed < ThrowsFrom)
            {
                return Falls(BodyPart.Leg, side);
            }

            return side == CameFrom.Back ? Taken.ThrownForward : Taken.Thrown;
        }

        /// <summary>How he gets up again: from his back or from his face, as the fall left him.</summary>
        public static Taken Rises(Taken fell) => fell == Taken.FallForward ? Taken.RiseFront : Taken.RiseBack;

        /// <summary>How long it holds him, in seconds: a stagger until he can do something else, getting up until he stands.</summary>
        public static float Holds(Taken taken)
        {
            return taken switch
            {
                Taken.HitBellyHard => 2.3f,
                Taken.HitBelly => 0.9f,
                Taken.RiseBack => 3.7f,
                Taken.RiseFront => 4.3f,
                _ => 0.7f,
            };
        }

        /// <summary>When he who dies meets the ground, in seconds after it began.</summary>
        public static float MeetsTheGroundAfter(Taken taken)
        {
            return taken switch
            {
                Taken.DieBelly => 2.7f,
                Taken.DieThrown => 1.1f,
                _ => 0.95f,
            };
        }

        /// <summary>The most he makes of his legs, in metres a second.</summary>
        public static float FastestWhen(Goes how)
        {
            return how switch
            {
                Goes.Limps => 2.2f,
                Goes.HoldsHisArm => 2.6f,
                _ => float.MaxValue,
            };
        }
    }
}
