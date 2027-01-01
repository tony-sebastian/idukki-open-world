using System;

namespace Idukki.Rules.Vehicles
{
    /// <summary>
    /// What a driver does when he does not get on. Somebody who comes towards him he meets on the left, each at his own edge of the road.
    /// What stands in his lane he drives round on the other side after a moment. Wedged against something he backs off and tries again.
    /// (Two who met in a turning both pulled over to the right, into each other: P-0060.)
    /// </summary>
    public sealed class Patience
    {
        const float WaitsBeforePassing = 3f;
        const float PassesFor = 7f;
        const float KeepsToTheEdgeFor = 3f;
        const float ShiftsASecond = 0.8f;
        const float LongBlocked = 9f;
        const float GetsOnBy = 6f; // metres further than he ever was

        float _passing;
        float _backing;
        float _meeting;
        float _gone;
        float _furthest;

        /// <summary>How far over he is on the other side, 0 to 1.</summary>
        public float Over { get; private set; }

        /// <summary>How far out at his own edge he is, 0 to 1.</summary>
        public float Edge { get; private set; }

        /// <summary>Seconds he has stood behind something.</summary>
        public float BlockedFor { get; private set; }

        /// <summary>Seconds he has been trying to go and not moving.</summary>
        public float StuckFor { get; private set; }

        /// <summary>Seconds since he was last further along than ever before. Backing off and trying again at the same place is not getting on, and does
        /// not begin this anew as it does <see cref="StuckFor"/> (P-0099).</summary>
        public float NowhereFor { get; private set; }

        /// <summary>He drives round something.</summary>
        public bool Passes => _passing > 0f;

        /// <summary>Two short ones, and again after a while.</summary>
        public bool Hoots => BlockedFor > 1.6f && BlockedFor % 5f > 1.6f && BlockedFor % 5f < 2f;

        public bool Backs => _backing > 0f;

        /// <summary>He waits for a reason of his own, as a bus does at its stop.</summary>
        public void Waits()
        {
            BlockedFor = 0f;
            StuckFor = 0f;
            NowhereFor = 0f;
        }

        /// <summary>A moment more.</summary>
        /// <param name="clear">How far it is clear ahead.</param>
        /// <param name="meets">What is in his way comes towards him.</param>
        /// <param name="angle">Between his nose and the spot he steers for, in degrees.</param>
        /// <param name="metres">How far off that spot is.</param>
        public void Step(float dt, float clear, bool meets, float speed, float angle, float metres)
        {
            GetsOn(dt, speed);
            _meeting = meets ? KeepsToTheEdgeFor : _meeting - dt;
            bool edge = _meeting > 0f;
            _passing -= dt;
            if (edge)
            {
                _passing = 0f;
            }
            else if (BlockedFor > WaitsBeforePassing && _passing <= 0f)
            {
                _passing = PassesFor;
            }

            Over = Maths.Towards(Over, Passes ? 1f : 0f, dt * ShiftsASecond);
            Edge = Maths.Towards(Edge, edge ? 1f : 0f, dt * ShiftsASecond);
            if (Backs)
            {
                _backing -= dt;
                return;
            }

            BeginsToBack(speed, angle, metres);
            if (Backs)
            {
                return;
            }

            BlockedFor = clear < AtTheWheel.Gap + 2.5f && speed < 1f ? BlockedFor + dt : 0f;
            StuckFor = speed < 0.5f ? StuckFor + dt : 0f;
        }

        void GetsOn(float dt, float speed)
        {
            _gone += speed * dt;
            NowhereFor += dt;
            if (_gone > _furthest + GetsOnBy)
            {
                _furthest = _gone;
                NowhereFor = 0f;
            }
        }

        void BeginsToBack(float speed, float angle, float metres)
        {
            if (StuckFor > 4f && (BlockedFor <= 0f || StuckFor > LongBlocked))
            {
                _backing = 1.8f;
                StuckFor = 0.6f;
                return;
            }

            // It does not come round in one go: back a little, and on.
            if (MathF.Abs(angle) > 65f && metres < 10f && speed < 2.5f && speed > -0.5f)
            {
                _backing = 1.5f;
            }
        }
    }

    /// <summary>A bus and the shelters: it stops at each once, and stands there a while.</summary>
    public static class BusStops
    {
        /// <summary>How long it stands, in seconds.</summary>
        public const float StandsFor = 8f;

        /// <summary>How hard it brakes for a stop: people stand in it.</summary>
        public const float Braking = 1.1f;

        /// <summary>It has left that shelter behind, and stops there again next time.</summary>
        public static bool LeftBehind(float metres) => metres > 90f;

        /// <summary>Whether a shelter so far ahead, to the side and above is one of this road that still lies before it.</summary>
        public static bool Serves(float ahead, float aside, float above)
        {
            return MathF.Abs(above) <= 6f && MathF.Abs(aside) <= 13f && ahead >= -4f && ahead <= 60f;
        }

        /// <summary>It stands at the shelter.</summary>
        public static bool IsThere(float ahead, float kmh) => ahead < 1.5f && kmh < 4f;

        /// <summary>It has gone past.</summary>
        public static bool Missed(float ahead) => ahead < -1f;

        /// <summary>How fast it may be for a stop so far off.</summary>
        public static float Speed(float metres) => metres >= 60f ? float.MaxValue : AtTheWheel.ToStandWithin(metres - 1f, Braking);
    }
}
