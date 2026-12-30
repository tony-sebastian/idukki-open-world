namespace Idukki.Rules.Home
{
    /// <summary>A house as far as he is concerned at this moment: whose it is and how far its bed and its door are.</summary>
    public readonly struct HouseNear
    {
        /// <summary>It is his.</summary>
        public readonly bool Owned;

        /// <summary>Metres from him to its bed.</summary>
        public readonly float ToBed;

        /// <summary>Metres from him to the place before its door.</summary>
        public readonly float ToDoor;

        public HouseNear(bool owned, float toBed, float toDoor)
        {
            Owned = owned;
            ToBed = toBed;
            ToDoor = toDoor;
        }
    }
}
