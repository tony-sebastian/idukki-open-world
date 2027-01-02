namespace Idukki.Rules.Dress
{
    /// <summary>
    /// Nobody gets on a motorcycle in a mundu let down to the ankle: he folds it up first, and then sits down (the owner, 2027-01-02). Asked to get on he
    /// begins to fold; when it is done he gets on by himself, if the machine is still beside him. Getting off he wears it folded until he lets it down.
    /// </summary>
    public sealed class FoldsFirst
    {
        /// <summary>He is folding it to get on.</summary>
        public bool Waits { get; private set; }

        /// <summary>He wants to get in or on. True: at once.</summary>
        /// <param name="astride">With a leg on either side.</param>
        /// <param name="ready">What he wears lets him (<see cref="Wearing.ReadyToRide"/>).</param>
        public bool MayGetOn(bool astride, bool ready)
        {
            Waits = astride && !ready;
            return !Waits;
        }

        /// <summary>A moment more. True in the one in which he gets on.</summary>
        /// <param name="beside">He is on his feet and the machine within his reach.</param>
        public bool Step(bool beside, bool ready)
        {
            bool now = Waits && beside && ready;
            Waits = Waits && beside && !ready;
            return now;
        }
    }
}
