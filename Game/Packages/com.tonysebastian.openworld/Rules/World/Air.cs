namespace OpenWorld.Rules.World
{
    /// <summary>The air at a moment: how much cloud, how dark, how thick with mist, how hard it rains.</summary>
    public readonly struct Air
    {
        /// <summary>How much of the sky is cloud, 0 to 1.</summary>
        public readonly float Cloud;

        /// <summary>How dark the cloud is, 0 to 1.</summary>
        public readonly float Dark;

        /// <summary>How many times thicker the air is than on a clear day, on top of that day's own haze.</summary>
        public readonly float Mist;

        /// <summary>How hard it rains, 0 to 1.</summary>
        public readonly float Rain;

        public Air(float cloud, float dark, float mist, float rain)
        {
            Cloud = cloud;
            Dark = dark;
            Mist = mist;
            Rain = rain;
        }
    }
}
