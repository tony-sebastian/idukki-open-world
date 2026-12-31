namespace Idukki.Rules.Combat
{
    /// <summary>
    /// The whirl: a wheel on his right, a wheel on his left, and over again, always turning the same way, because a flexible blade whose
    /// turning is reversed falls together. The numbers were found by trying some hundreds and keeping what holds the blade open and off
    /// his body (UrumiPreview.Search).
    /// </summary>
    public struct UrumiWheels
    {
        /// <summary>How far the wheels lean outwards, in radians.</summary>
        public float Lean;

        /// <summary>Where the middle of the right wheel is, to his right.</summary>
        public float Right;

        /// <summary>And of the left one.</summary>
        public float Left;
        public float High;
        public float Ahead;

        /// <summary>How big a circle the hand makes.</summary>
        public float Radius;

        /// <summary>How far it goes ahead of the blade, in radians.</summary>
        public float Lead;

        /// <summary>Which way round: 1 or -1.</summary>
        public float Way;

        /// <summary>Turns a second.</summary>
        public float Rate;
    }
}
