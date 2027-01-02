using System;
using System.Numerics;

namespace OpenWorld.Rules.Body
{
    /// <summary>
    /// A person's health. In a vehicle, a crash or a hard landing is felt as a sudden change of speed, and that is what hurts: no sudden
    /// change, no harm, however it happened. On foot it is the speed of landing after a fall. Health comes back slowly, to half. At zero
    /// he is knocked out for a few seconds and then comes round whole.
    /// </summary>
    public sealed class Health
    {
        /// <summary>Full health.</summary>
        public const float Max = 100f;

        /// <summary>Speed lost within a tenth of a second that a belted driver shrugs off, in metres a second (about 3 g).</summary>
        public const float HarmlessDeltaV = 3f;

        /// <summary>A landing speed a person takes without injury, in metres a second: a drop of about 1.8 m.</summary>
        public const float HarmlessLanding = 6f;

        // Above the harmless change of speed: 50 km/h into a wall costs about 45, 100 km/h is fatal.
        const float DamagePerMetrePerSecond = 4.2f;

        // Above the harmless landing: 3 m costs about 15, 8 m about 60, 15 m is fatal.
        const float DamagePerLandingMetrePerSecond = 9f;

        // Steps of the vehicle's motion that are compared: a tenth of a second at fifty steps a second.
        const int Window = 5;
        const float OneCrashIsFeltOnceFor = 0.4f;
        const float QuietAfterBeingPutDown = 0.5f;
        const float LongAgo = 999f;

        readonly HealthSpec _spec;
        readonly Vector3[] _history = new Vector3[Window];
        int _oldest;
        int _filled;
        float _sinceHarm = LongAgo;
        float _downFor;
        float _quietFor;

        public Health(HealthSpec spec)
        {
            _spec = spec;
        }

        /// <summary>Raised with the amount lost.</summary>
        public event Action<float> Damaged;

        /// <summary>Raised when his health reaches zero.</summary>
        public event Action KnockedOut;

        /// <summary>Raised when he comes round with full health.</summary>
        public event Action Restored;

        /// <summary>The health he has, 0 to <see cref="Max"/>.</summary>
        public float Current { get; private set; } = Max;

        /// <summary>The share of full health he has, 0 to 1.</summary>
        public float Fraction => Current / Max;

        /// <summary>He is knocked out.</summary>
        public bool IsDown { get; private set; }

        /// <summary>Health lost in a vehicle for a sudden change of speed, in metres a second.</summary>
        public static float DamageForImpact(float deltaV)
        {
            if (deltaV <= HarmlessDeltaV)
            {
                return 0f;
            }

            return (deltaV - HarmlessDeltaV) * DamagePerMetrePerSecond;
        }

        /// <summary>Health lost on foot for landing at a downward speed, in metres a second.</summary>
        public static float DamageForFall(float landingSpeed)
        {
            if (landingSpeed <= HarmlessLanding)
            {
                return 0f;
            }

            return (landingSpeed - HarmlessLanding) * DamagePerLandingMetrePerSecond;
        }

        /// <summary>Called once every step of the physics while he is in a vehicle, with the vehicle's speed.</summary>
        public void FeelVehicle(Vector3 velocity, float dt)
        {
            _quietFor -= dt;
            bool canFeel = _filled == Window && _quietFor <= 0f && !IsDown;
            if (canFeel)
            {
                Vector3 change = velocity - _history[_oldest];
                float damage = DamageForImpact(change.Length());
                if (damage > 0f)
                {
                    Damage(damage);
                    _quietFor = OneCrashIsFeltOnceFor;
                }
            }

            _history[_oldest] = velocity;
            _oldest = (_oldest + 1) % Window;
            if (_filled < Window)
            {
                _filled++;
            }
        }

        /// <summary>Being picked up and put down (set upright, getting in, flying about) is not an impact.</summary>
        public void ForgetMotion()
        {
            _filled = 0;
            _quietFor = QuietAfterBeingPutDown;
        }

        /// <summary>One step of time: he comes round when he has been down long enough; left alone, his health comes back to half.</summary>
        public void Step(float dt)
        {
            if (IsDown)
            {
                _downFor -= dt;
                if (_downFor <= 0f)
                {
                    Restore();
                }

                return;
            }

            _sinceHarm += dt;
            bool rested = _sinceHarm > _spec.RestsFor;
            if (rested && Current < _spec.ComesBackTo)
            {
                Current = MathF.Min(_spec.ComesBackTo, Current + _spec.ComesBackPerSecond * dt);
            }
        }

        /// <summary>Takes health away. Knocked out, he cannot be hurt further.</summary>
        public void Damage(float amount)
        {
            if (IsDown || amount <= 0f)
            {
                return;
            }

            Current = MathF.Max(0f, Current - amount);
            _sinceHarm = 0f;
            Damaged?.Invoke(amount);
            if (Current > 0f)
            {
                return;
            }

            IsDown = true;
            _downFor = _spec.DownFor;
            KnockedOut?.Invoke();
        }

        /// <summary>Sets the health outright (a loaded game). Never to nothing: a game is not loaded into being knocked out.</summary>
        public void Set(float health)
        {
            Current = Maths.Clamp(health, 1f, Max);
        }

        /// <summary>Full health again, and no longer knocked out.</summary>
        public void Restore()
        {
            IsDown = false;
            Current = Max;
            _sinceHarm = LongAgo;
            ForgetMotion();
            Restored?.Invoke();
        }
    }
}
