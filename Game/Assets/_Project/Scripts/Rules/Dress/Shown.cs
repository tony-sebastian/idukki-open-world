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

        /// <summary>The mundu let down to the ankle, as it lies under a shirt: its top is not seen and is not there.</summary>
        public readonly bool MunduDown;

        /// <summary>The mundu let down to the ankle, whole, tied at the waist: as it is seen when he wears no shirt.</summary>
        public readonly bool MunduDownBare;

        /// <summary>The shirt as it hangs outside.</summary>
        public readonly bool ShirtOut;

        /// <summary>The shirt as it lies under a mundu folded up.</summary>
        public readonly bool ShirtTucked;

        /// <summary>Knee and shin. Not drawn under a mundu at the ankle: a knee would come through the cloth at every step.</summary>
        public readonly bool Legs;

        /// <summary>Boxer and thighs, but for the top of the boxer where a shirt's tail hangs over it.</summary>
        public readonly bool Hips;

        /// <summary>The top of the boxer, where a shirt's tail hangs over it.</summary>
        public readonly bool HipsUnderShirt;

        /// <summary>What the shirt covers.</summary>
        public readonly bool Chest;

        public Shown(bool mundu, bool folded, bool shirt)
        {
            bool down = mundu && !folded;
            MunduUp = mundu && folded;
            MunduDown = down && shirt;
            MunduDownBare = down && !shirt;
            ShirtOut = shirt && !MunduUp;
            ShirtTucked = shirt && MunduUp;
            Legs = !down;
            Hips = !mundu;
            HipsUnderShirt = !mundu && !shirt;
            Chest = !shirt;
        }
    }
}
