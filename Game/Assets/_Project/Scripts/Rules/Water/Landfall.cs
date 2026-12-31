namespace Idukki.Rules.Water
{
    /// <summary>
    /// A swimmer coming to where he can stand: he brings his feet down and comes upright, and for that moment makes a movement
    /// of its own instead of going from a stroke straight into a walk. It is only made where the water is still deep enough to
    /// have been swimming in; one who is lifted out, or lands on a bank, simply walks.
    /// </summary>
    public sealed class Landfall
    {
        /// <summary>The name of the movement (his clip).</summary>
        public const string Movement = "SwimOut";

        /// <summary>How long he takes to get his feet under him, in seconds.</summary>
        public const float Lasts = 1.2f;

        /// <summary>In water shallower than this, in metres, he was not swimming a moment ago in any way worth showing.</summary>
        public const float AtLeastDeep = 0.6f;

        bool _swam;
        float _left;

        /// <summary>True while he is getting his feet under him.</summary>
        public bool ComingUpright => _left > 0f;

        /// <summary>
        /// One step of time. <paramref name="swimming"/> is true while he swims, <paramref name="depth"/> is the water over his
        /// soles. Gives the movement to make: this one while he comes upright, <paramref name="otherwise"/> at any other time.
        /// </summary>
        public string Step(float dt, bool swimming, float depth, string otherwise)
        {
            if (swimming)
            {
                _swam = true;
                _left = 0f;
                return otherwise;
            }

            if (_swam)
            {
                _swam = false;
                _left = depth >= AtLeastDeep ? Lasts : 0f;
            }

            if (_left <= 0f)
            {
                return otherwise;
            }

            _left -= dt;
            return otherwise == null ? Movement : otherwise;
        }
    }
}
