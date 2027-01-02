namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// What kind of driver he was born: most wait, hoot and go round. One in six loses patience after a while and shoves the vehicle that stands in his way,
    /// at a walk. Nobody ever shoves a person, or a vehicle that somebody stands beside.
    /// </summary>
    public readonly struct Temper
    {
        /// <summary>One driver in so many is impatient.</summary>
        public const int OneIn = 6;

        /// <summary>How fast he creeps when he shoves, in metres a second.</summary>
        public const float ShovesAt = 1.3f;

        const float PressesHard = 1.4f;
        const float Soonest = 20f;
        const int Spread = 21;

        /// <summary>After so many seconds of not getting on he shoves; none: he never does.</summary>
        public readonly float? ShovesAfter;

        Temper(float? after) => ShovesAfter = after;

        /// <summary>How far the pedal is down while he shoves: hard until it gives way, never faster than a walk.</summary>
        public static float Pedal(float speed) => Maths.Clamp((ShovesAt - speed) * PressesHard, 0f, 1f);

        /// <param name="number">His own number, the same for him always.</param>
        /// <param name="drivesABus">He has people behind him: he never shoves.</param>
        public static Temper Of(int number, bool drivesABus = false)
        {
            int his = number & int.MaxValue;
            return !drivesABus && his % OneIn == 0 ? new Temper(Soonest + his / OneIn % Spread) : default;
        }
    }
}
