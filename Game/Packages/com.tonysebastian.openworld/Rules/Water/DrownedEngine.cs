namespace OpenWorld.Rules.Water
{
    /// <summary>Once water reaches its air intake an engine drowns, and will not start again until it has stood dry for a while.</summary>
    public sealed class DrownedEngine
    {
        const float DrownsAfter = 0.35f;
        const float DriesFor = 4f;

        float _wetFor;
        float _dryFor;

        public bool Drowned { get; private set; }

        /// <param name="gulps">The intake is under water.</param>
        public void Step(bool gulps, float dt)
        {
            _wetFor = gulps ? _wetFor + dt : 0f;
            _dryFor = gulps || !Drowned ? 0f : _dryFor + dt;
            if (_wetFor > DrownsAfter)
            {
                Drowned = true;
            }

            if (_dryFor > DriesFor)
            {
                Drowned = false;
            }
        }
    }
}
