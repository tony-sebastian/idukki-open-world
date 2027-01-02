using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>
    /// What keeps a motorcycle from falling: its rider. He leans it into the bend as far as the bend needs at the speed he goes, holds it up with his feet when
    /// it stands, and when nobody sits on it, it rests on its stand, to the left.
    /// </summary>
    public sealed class Balance
    {
        /// <summary>How far it rests over on its stand, in degrees; less than nothing is to the left.</summary>
        public const float OnItsStand = -9f;

        /// <summary>The footrests scrape here.</summary>
        public const float MostLean = 42f;

        /// <summary>Slower than this his feet are down, in metres a second.</summary>
        public const float FeetDownBelow = 1.4f;

        /// <summary>Further over than this no rider holds it, in degrees: it goes down, and he comes off it (<see cref="ComesOff"/>).</summary>
        public const float PastHolding = 55f;

        const float LeansOnIt = 4f; // degrees short of its rest at which the stand has taken it over
        const float Fallen = 24f;
        const float Gravity = 9.81f;
        const float Topples = -0.6f; // to the left, as it would lean on its stand
        const float Radians = MathF.PI / 180f;
        const float LeansASecond = 95f; // degrees
        const float Stiff = 70f;
        const float Damped = 15f;

        // Nobody sits on it and it rolls: faster than this it keeps itself up, in metres a second; slower it goes down.
        const float KeepsItselfUp = 5f;

        bool _leftRolling;

        /// <summary>How far he means it to lean now, in degrees; to the right is more than nothing.</summary>
        public float Meant { get; private set; } = OnItsStand;

        /// <summary>He holds it up with his feet: 1 standing, 0 under way.</summary>
        public float FeetDown { get; private set; } = 1f;

        /// <summary>The stand is down.</summary>
        public bool StandDown { get; private set; } = true;

        // Further over than any stand lets it lean: it has fallen, and nobody picks it up.
        static bool Lies(float lean) => MathF.Abs(lean) > Fallen;

        /// <summary>The lean at which a bend needs no strength: the pull outwards and the weight go through the wheels.</summary>
        /// <param name="speed">Forwards, metres a second.</param>
        /// <param name="steered">The angle of the front wheel, in degrees; right is more than nothing.</param>
        public static float ForTheBend(float speed, float steered, float wheelbase)
        {
            if (speed < FeetDownBelow)
            {
                return 0f;
            }

            float outwards = speed * speed * MathF.Tan(steered * Radians) / wheelbase;
            return Maths.Clamp(MathF.Atan(outwards / Gravity) / Radians, -MostLean, MostLean);
        }

        /// <summary>A moment more. Returns how hard it is turned about its length, in radians a second a second; to the right is more than nothing.</summary>
        /// <param name="ridden">Somebody sits on it.</param>
        /// <param name="bend">What the bend asks for (<see cref="ForTheBend"/>).</param>
        /// <param name="lean">How far it leans, in degrees.</param>
        /// <param name="turning">How fast it leans further, in radians a second.</param>
        /// <param name="standing">A wheel is on the ground.</param>
        /// <param name="onItsStand">The stand is all the way down and bears it. Then nobody else holds it; and without a stand it falls.</param>
        public float Step(bool ridden, float speed, float bend, float lean, float turning, bool standing, bool onItsStand, float dt)
        {
            StandDown = !ridden && MathF.Abs(speed) < FeetDownBelow;
            Meant = Maths.Towards(Meant, StandDown ? OnItsStand : bend, LeansASecond * dt);
            FeetDown = Maths.Towards(FeetDown, ridden && MathF.Abs(speed) < FeetDownBelow ? 1f : 0f, dt * 3f);
            _leftRolling = !ridden && !Lies(lean) && (_leftRolling || MathF.Abs(speed) >= FeetDownBelow);
            if (_leftRolling && MathF.Abs(speed) < KeepsItselfUp)
            {
                StandDown = false;
                return Topples; // he leapt off it
            }

            if (MathF.Abs(lean) > PastHolding || (!ridden && (Lies(lean) || (onItsStand && lean < OnItsStand + LeansOnIt))))
            {
                return 0f;
            }

            float held = standing ? 1f : 0.25f; // in the air he has only his own weight to move
            return (Stiff * (Meant - lean) * Radians - Damped * turning) * held;
        }
    }
}
