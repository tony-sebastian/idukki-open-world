namespace OpenWorld.Rules.World
{
    /// <summary>What becomes of the way to the marked spot as he goes.</summary>
    public enum WayNews
    {
        Same,

        /// <summary>He is there: the mark goes.</summary>
        Reached,

        /// <summary>What lies behind him is dropped.</summary>
        Shorter,

        /// <summary>He has left it: it is worked out again.</summary>
        Lost,
    }

    public static class MarkedWay
    {
        public const float ReachedWithin = 25f;
        public const float LostBeyond = 60f;

        /// <summary>So many points behind him are kept before they are dropped.</summary>
        const int KeptBehind = 6;

        /// <param name="toGoal">Metres to the spot, on the flat.</param>
        /// <param name="nearest">The point of the way nearest to him.</param>
        /// <param name="toNearest">Metres to that point.</param>
        public static WayNews Judge(float toGoal, int nearest, float toNearest)
        {
            if (toGoal < ReachedWithin)
            {
                return WayNews.Reached;
            }

            if (nearest < 0 || toNearest > LostBeyond)
            {
                return WayNews.Lost;
            }

            return nearest > KeptBehind ? WayNews.Shorter : WayNews.Same;
        }
    }
}
