using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// Which gear a driver has in, and how he changes it. He changes up early when he drives gently and late when he wants all of it, takes a lower gear when
    /// he puts his foot down, goes straight to the gear he needs when he has braked, and keeps the gear when he lets a hill pull him: then the engine
    /// holds him back. The clutch lets go and takes hold again; the pull does not stop and come back at once.
    /// </summary>
    public sealed class Gearbox
    {
        const float PedalDown = 0.05f;
        const float FootDown = 0.85f;
        const float KicksDownBelow = 0.62f; // of the revs at which he changes up
        const float GentlyUpAt = 0.58f; // the same, with hardly any pedal
        const float NeverOver = 0.97f; // of the governed revs: then he changes up even with the pedal up
        const float StaysInItFor = 0.9f; // seconds before he goes back to the gear he came from
        const float LetsGoBy = 0.2f; // of the time a change takes
        const float TakesHoldFrom = 0.55f;

        readonly VehicleSpec _spec;
        float _left;
        float _since = 10f;
        int _way;

        public Gearbox(VehicleSpec spec) => _spec = spec;

        /// <summary>1 is first gear; -1 is reverse.</summary>
        public int Gear { get; private set; } = 1;

        /// <summary>A gear is being changed this moment, up (1) or down (-1); 0 otherwise.</summary>
        public int Changing => _left > 0f ? _way : 0;

        /// <summary>How firmly the clutch holds, 0 to 1.</summary>
        public float Holds
        {
            get
            {
                if (_left <= 0f)
                {
                    return 1f;
                }

                float gone = 1f - _left / _spec.ShiftSeconds;
                return gone < LetsGoBy ? 1f - gone / LetsGoBy : Maths.Clamp((gone - TakesHoldFrom) / (1f - TakesHoldFrom), 0f, 1f);
            }
        }

        /// <summary>He puts it into reverse, or from reverse into first.</summary>
        public void Takes(bool reverse)
        {
            if (reverse != (Gear == -1))
            {
                Gear = reverse ? -1 : 1;
                _left = 0f;
            }
        }

        /// <summary>A moment more on a forward gear.</summary>
        /// <param name="forward">Metres a second.</param>
        /// <param name="pedal">How far the gas is down, 0 to 1.</param>
        /// <param name="brakes">His foot is on the brake.</param>
        /// <param name="hill">The slope pulls back with so many newtons.</param>
        public void Step(float forward, float pedal, bool brakes, float hill, float dt)
        {
            _since += dt;
            _left = MathF.Max(0f, _left - dt);
            if (_left > 0f)
            {
                return;
            }

            int next = Wants(MathF.Max(0f, forward), pedal, brakes, hill);
            int way = Math.Sign(next - Gear);
            if (way == 0 || (way != _way && _since < StaysInItFor))
            {
                return;
            }

            _way = way;
            Gear = next;
            _left = _spec.ShiftSeconds;
            _since = 0f;
        }

        int Wants(float forward, float pedal, bool brakes, float hill)
        {
            int at = Gear - 1;
            float revs = _spec.RpmAt(forward, at);
            if (pedal < PedalDown && revs < _spec.GovernedRpm * NeverOver)
            {
                return Lower(forward, at, brakes, hill) + 1;
            }

            if (pedal > FootDown && at > 0 && revs < _spec.ShiftUpRpm * KicksDownBelow)
            {
                bool room = _spec.RpmAt(forward, at - 1) < _spec.ShiftUpRpm * 0.95f;
                return (room ? at - 1 : at) + 1;
            }

            int next = _spec.NextGear(forward, at, hill, true, Maths.Lerp(GentlyUpAt, 1f, pedal / FootDown));
            return (next < at ? Lower(forward, at, brakes, hill) : next) + 1;
        }

        // Without gas he changes down as it gets slow. Braking hard he leaves out the gears between and takes the one he will need.
        int Lower(float forward, int at, bool brakes, float hill)
        {
            int gear = at;
            while (gear > 0 && _spec.NextGear(forward, gear, hill) < gear)
            {
                gear--;
                if (!brakes)
                {
                    break;
                }
            }

            return gear;
        }
    }
}
