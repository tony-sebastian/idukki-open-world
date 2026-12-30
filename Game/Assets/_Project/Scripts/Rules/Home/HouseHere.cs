namespace Idukki.Rules.Home
{
    /// <summary>The house he is at, by its place in the list he was given, and what it offers; no house is -1 and nothing.</summary>
    public readonly struct HouseHere
    {
        /// <summary>Its place in the list, or -1.</summary>
        public readonly int Index;

        /// <summary>What it offers him.</summary>
        public readonly HomeOffer Offer;

        public HouseHere(int index, HomeOffer offer)
        {
            Index = index;
            Offer = offer;
        }
    }
}
