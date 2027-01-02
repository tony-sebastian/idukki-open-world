namespace OpenWorld.Rules.People
{
    /// <summary>What somebody of the village turns to at a moment.</summary>
    public enum Turn
    {
        /// <summary>He stands where he is, or goes on with what he passes the time with.</summary>
        Nothing,

        /// <summary>Out of the way of a vehicle.</summary>
        JumpAside,
        Fight,
        RunAway,

        /// <summary>To a place he has to be at.</summary>
        Errand,

        /// <summary>To the player, who has come up to him.</summary>
        Attend,

        /// <summary>Up and down his stretch of the road.</summary>
        WalkBeat,
    }

    /// <summary>All that calls for somebody at a moment, and which of it he answers.</summary>
    public struct PersonNow
    {
        public bool Jumping;
        public bool Fights;
        public bool Afraid;
        public bool HasAnErrand;

        /// <summary>The player stands near him, on foot, and his hands are not full.</summary>
        public bool Attending;
        public bool WalksABeat;

        /// <summary>What he passes the time with is done sitting: he does not get up because somebody comes by.</summary>
        public bool Sits;
        public bool Speaks;
        public bool OnABench;

        /// <summary>His hands are full: he drums, or carries.</summary>
        public bool Busy;

        /// <summary>He staggers from a blow.</summary>
        public bool Reels;

        /// <summary>Something will not wait: a vehicle, a fight, a fright, or where he has to go.</summary>
        public readonly bool Pressed => Jumping || Fights || Afraid || HasAnErrand;

        /// <summary>He has time for what he passes the time with.</summary>
        public readonly bool HasTime => !Pressed && (Sits || !Attending);

        /// <summary>He can hold something in them, such as an umbrella.</summary>
        public readonly bool HandsAreFree => !Busy && !OnABench && !Afraid && !Fights && !Reels;

        /// <summary>One thing at a time, the most pressing first.</summary>
        public readonly Turn Which()
        {
            if (Jumping)
            {
                return Turn.JumpAside;
            }

            if (Fights)
            {
                return Turn.Fight;
            }

            if (Afraid)
            {
                return Turn.RunAway;
            }

            if (HasAnErrand)
            {
                return Turn.Errand;
            }

            if (Attending)
            {
                return Turn.Attend;
            }

            return WalksABeat ? Turn.WalkBeat : Turn.Nothing;
        }

        /// <summary>How he looks: -1 frightened or angry, 1 glad.</summary>
        public readonly float Mood()
        {
            if (Afraid || Fights)
            {
                return -1f;
            }

            if (Speaks)
            {
                return 0.7f;
            }

            return Attending ? 0.35f : 0f;
        }
    }
}
