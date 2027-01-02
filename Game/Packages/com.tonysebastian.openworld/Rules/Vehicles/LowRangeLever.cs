using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// The driver's hand on the low range. First gear's low range comes in by itself on a hill that needs it
    /// (<see cref="VehicleSpec.Crawl"/> goes by the slope the whole vehicle stands on). A ledge or a hole under one axle
    /// is steeper than that slope: he stands there with the pedal down and the wheels gripping, and goes nowhere. A driver takes low
    /// range then, and lets it go when he is moving again.
    /// </summary>
    public sealed class LowRangeLever
    {
        /// <summary>Slower than this, in metres a second, he is standing.</summary>
        public const float StandsBelow = 0.4f;

        /// <summary>How long he stands with the pedal down before he reaches for the lever, in seconds.</summary>
        public const float WaitsFor = 0.7f;

        /// <summary>How long the lever takes to go in or come out, in seconds.</summary>
        public const float TakesToMove = 0.5f;

        /// <summary>Faster than this, in metres a second, he lets it go.</summary>
        public const float LetsGoAbove = 2.2f;

        const float PedalDown = 0.5f;
        const float PedalUp = 0.1f;
        const float WheelsSpin = 0.5f;

        float _stood;
        bool _wanted;

        /// <summary>How far the lever is in: 0 not at all, 1 fully.</summary>
        public float Taken { get; private set; }

        /// <summary>
        /// One step of time. <paramref name="pedal"/> is how far the pedal is down, 0 to 1; <paramref name="slip"/> how much the
        /// driven wheels spin, 0 to 1; <paramref name="braked"/> is true while the hand brake holds the vehicle.
        /// </summary>
        public float Step(float dt, float pedal, float metresPerSecond, float slip, bool braked)
        {
            float speed = MathF.Abs(metresPerSecond);
            bool held = pedal > PedalDown && speed < StandsBelow && slip < WheelsSpin && !braked;
            _stood = held ? _stood + dt : 0f;
            if (_stood > WaitsFor)
            {
                _wanted = true;
            }

            if (pedal < PedalUp || speed > LetsGoAbove || braked)
            {
                _wanted = false;
            }

            Taken = Maths.Towards(Taken, _wanted ? 1f : 0f, dt / TakesToMove);
            return Taken;
        }
    }
}
