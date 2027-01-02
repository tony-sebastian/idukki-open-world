namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// He asks to get out. Where he only has to step out a press does it; off a vehicle that goes the key is held for a moment, so that nobody leaps by
    /// mistake.
    /// </summary>
    public sealed class AskingOut
    {
        /// <summary>So long it is held to leap off, in seconds.</summary>
        public const float HeldFor = 0.35f;

        float _held;
        bool _asked;

        /// <summary>A moment more. True in the one in which he gets out.</summary>
        /// <param name="pressed">The key went down now.</param>
        /// <param name="holds">It is down.</param>
        /// <param name="atOnce">A press is enough (<see cref="Alighting.AtOnce"/>).</param>
        public bool Step(bool pressed, bool holds, bool atOnce, float dt)
        {
            if (pressed)
            {
                _asked = true;
                _held = 0f;
            }

            _asked &= pressed || holds;
            _held += dt;
            if (!_asked || (!atOnce && _held < HeldFor))
            {
                return false;
            }

            _asked = false;
            return true;
        }
    }
}
