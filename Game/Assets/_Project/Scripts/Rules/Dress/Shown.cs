namespace Idukki.Rules.Dress
{
    /// <summary>
    /// Which pieces of a man and his clothes are drawn. His body is whole under the clothes, in parts that are hidden while cloth
    /// covers them.
    /// </summary>
    public readonly struct Shown
    {
        /// <summary>The mundu folded up.</summary>
        public readonly bool MunduUp;

        /// <summary>The mundu let down to the ankle.</summary>
        public readonly bool MunduDown;

        /// <summary>The shirt as it hangs outside.</summary>
        public readonly bool ShirtOut;

        /// <summary>The shirt as it lies under a mundu folded up.</summary>
        public readonly bool ShirtTucked;

        /// <summary>Knee and shin. Not drawn under a mundu at the ankle: a knee would come through the cloth at every step.</summary>
        public readonly bool Legs;

        /// <summary>Boxer and thighs.</summary>
        public readonly bool Hips;

        /// <summary>What the shirt covers.</summary>
        public readonly bool Chest;

        public Shown(bool munduUp, bool munduDown, bool shirtOut, bool shirtTucked, bool legs, bool hips, bool chest)
        {
            MunduUp = munduUp;
            MunduDown = munduDown;
            ShirtOut = shirtOut;
            ShirtTucked = shirtTucked;
            Legs = legs;
            Hips = hips;
            Chest = chest;
        }
    }
}
