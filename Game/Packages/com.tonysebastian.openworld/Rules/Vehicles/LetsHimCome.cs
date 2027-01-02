namespace OpenWorld.Rules.Vehicles
{
    /// <summary>A driver who stands, and somebody who walks up to his door: he does not drive off under his hand. Not for ever, nor again at once.</summary>
    public sealed class LetsHimCome
    {
        /// <summary>So near his vehicle, in metres.</summary>
        public const float Within = 3.2f;

        /// <summary>So long he waits, in seconds.</summary>
        public const float WaitsFor = 12f;

        const float NotAgainFor = 15f;
        const float StandsBelow = 1.5f;

        float _waited;
        float _rests;

        /// <param name="metres">From the man to the nearest side of the vehicle.</param>
        /// <returns>He stays where he is.</returns>
        public bool Step(float metres, float speed, float dt)
        {
            _rests -= dt;
            if (_rests > 0f || metres > Within || speed > StandsBelow)
            {
                _waited = metres > Within ? 0f : _waited;
                return false;
            }

            _waited += dt;
            if (_waited < WaitsFor)
            {
                return true;
            }

            _waited = 0f;
            _rests = NotAgainFor;
            return false;
        }
    }
}
