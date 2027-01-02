namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// A swimmer coming to where he can stand. As a rule he has come upright and trodden water before his feet touch
    /// (<see cref="Footing"/>), and then he walks. Where the bank is steep there was no time for it: he treads for that moment all the same and
    /// does not go from a stroke straight into a walk. Lifted out, or on a bank, he simply walks.
    /// </summary>
    public sealed class Landfall
    {
        /// <summary>He has trodden water for at least this long before he walks, in seconds.</summary>
        public const float TreadsFor = 0.45f;

        /// <summary>In water shallower than this, in metres, he was not swimming a moment ago in any way worth showing.</summary>
        public const float AtLeastDeep = 0.6f;

        float _trod = TreadsFor;

        /// <summary>
        /// One step of time. <paramref name="swimming"/> is true while he swims, <paramref name="depth"/> is the water over his
        /// soles. Gives the movement to make: treading while he comes upright, <paramref name="otherwise"/> at any other time.
        /// </summary>
        public string Step(float dt, bool swimming, float depth, string otherwise)
        {
            if (swimming)
            {
                _trod = otherwise == Strokes.Tread ? _trod + dt : 0f;
                return otherwise;
            }

            if (_trod >= TreadsFor || depth < AtLeastDeep)
            {
                _trod = TreadsFor;
                return otherwise;
            }

            _trod += dt;
            return otherwise ?? Strokes.Tread;
        }
    }
}
