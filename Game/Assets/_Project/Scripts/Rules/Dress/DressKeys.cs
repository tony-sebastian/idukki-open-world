namespace Idukki.Rules.Dress
{
    /// <summary>Which of his keys for his clothes he has just pressed.</summary>
    public readonly struct DressKeys
    {
        /// <summary>Fold the mundu up, or let it down.</summary>
        public readonly bool Fold;

        /// <summary>Take the shirt off, or put it on.</summary>
        public readonly bool Shirt;

        /// <summary>Take the mundu off, or put it on.</summary>
        public readonly bool Mundu;

        public DressKeys(bool fold, bool shirt, bool mundu)
        {
            Fold = fold;
            Shirt = shirt;
            Mundu = mundu;
        }
    }
}
