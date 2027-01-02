namespace OpenWorld.Rules.OnFoot
{
    /// <summary>What he does beyond walking and jumping.</summary>
    public enum Trick
    {
        None,
        Roll,
        Slide,
        Flip,

        /// <summary>A few steps along a wall, if there is one beside him.</summary>
        WallRun,
    }

    /// <summary>What he asks for, and how he stands to it. Which trick comes of it is <see cref="Which"/>.</summary>
    public struct TrickSight
    {
        public bool Grounded;
        public bool Walking;
        public bool Jumping;
        public bool Falling;

        /// <summary>Still taken up with a landing or a roll.</summary>
        public bool Busy;

        public bool DiveAsked;
        public bool JumpAsked;

        /// <summary>He is pushed in some direction by the player.</summary>
        public bool Steered;

        /// <summary>He has had his flip, his steps along a wall, since he last stood on the ground.</summary>
        public bool Flipped;
        public bool HadHisWall;

        public float InTheAirFor;
        public float AlongSpeed;
        public float Rising;
        public float WaterDepth;

        /// <summary>One key does what fits: the dive key rolls, or slides at a run; a second jump in the air is a flip.</summary>
        public readonly Trick Which()
        {
            if (Grounded)
            {
                bool may = DiveAsked && !Busy && Walking && WaterDepth < 0.3f;
                if (!may)
                {
                    return Trick.None;
                }

                return Acrobatics.Slides(AlongSpeed) ? Trick.Slide : Trick.Roll;
            }

            if (InTheAirFor < 0.08f)
            {
                return Trick.None;
            }

            if (JumpAsked && !Flipped && (Jumping || Falling) && Acrobatics.CanFlip(Rising))
            {
                return Trick.Flip;
            }

            bool wall = !HadHisWall && Jumping && Steered && AlongSpeed >= Acrobatics.WallRunFrom;
            return wall ? Trick.WallRun : Trick.None;
        }
    }
}
