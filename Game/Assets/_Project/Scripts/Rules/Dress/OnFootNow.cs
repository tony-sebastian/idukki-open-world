namespace Idukki.Rules.Dress
{
    /// <summary>What a man is doing and means to do, as far as his clothes are concerned.</summary>
    public readonly struct OnFootNow
    {
        /// <summary>He stands, walks or runs.</summary>
        public readonly bool OnHisFeet;

        /// <summary>He climbs, rolls, slides or swims: nobody does that with a mundu at the ankle.</summary>
        public readonly bool HandsAndFeet;

        /// <summary>He is told to go somewhere.</summary>
        public readonly bool MeansToGo;

        /// <summary>And to run there.</summary>
        public readonly bool Running;

        public OnFootNow(bool onHisFeet, bool handsAndFeet, bool meansToGo, bool running)
        {
            OnHisFeet = onHisFeet;
            HandsAndFeet = handsAndFeet;
            MeansToGo = meansToGo;
            Running = running;
        }
    }
}
