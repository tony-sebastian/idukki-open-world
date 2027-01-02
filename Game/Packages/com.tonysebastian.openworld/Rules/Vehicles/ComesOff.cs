namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// A man does not stay on a motorcycle that lies on its side: he comes off it, rolls clear and is on his feet. (He lay in the fire astride it until he was
    /// told to get out: the owner's recording of 2027-01-02.)
    /// </summary>
    public sealed class ComesOff
    {
        /// <summary>It stands less upright than this: 1 upright, 0 flat on its side.</summary>
        public const float Lies = 0.5f;

        /// <summary>So long it has to lie, in seconds: not for a wobble.</summary>
        public const float After = 0.15f;

        float _lay;

        /// <summary>A moment more. True in the one in which he comes off.</summary>
        /// <param name="rides">He sits on a machine with two wheels.</param>
        /// <param name="upright">How far it stands up (the height of its upward direction).</param>
        public bool Step(bool rides, float upright, float dt)
        {
            _lay = rides && upright < Lies ? _lay + dt : 0f;
            return _lay > After;
        }
    }
}
