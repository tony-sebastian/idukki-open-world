namespace OpenWorld.Rules.OnFoot
{
    /// <summary>What one landing comes to.</summary>
    public readonly struct Landed
    {
        public readonly HowHeLands How;

        /// <summary>Seconds he is taken up with it.</summary>
        public readonly float BusyFor;

        /// <summary>Health it costs.</summary>
        public readonly float Hurt;

        /// <summary>How hard the feet come down, 0 to 1: what the sound of it follows.</summary>
        public readonly float Weight;

        public Landed(HowHeLands how, float busyFor, float hurt, float weight)
        {
            How = how;
            BusyFor = busyFor;
            Hurt = hurt;
            Weight = weight;
        }
    }
}
