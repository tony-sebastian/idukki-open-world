namespace OpenWorld.Rules.Water
{
    /// <summary>Where a crocodile lives: in a lake, and in a river only where it is broad and runs slowly.</summary>
    public static class QuietReach
    {
        /// <summary>Half the width of the water, in metres, from which on a river is broad enough.</summary>
        public const float HalfWidth = 8f;

        /// <summary>Metres a second above which the water is too quick to lie in wait in.</summary>
        public const float Quickest = 1.1f;

        public static bool IsOne(bool lake, float halfWidth, float metresPerSecond)
        {
            return lake || (halfWidth > HalfWidth && metresPerSecond < Quickest);
        }
    }
}
