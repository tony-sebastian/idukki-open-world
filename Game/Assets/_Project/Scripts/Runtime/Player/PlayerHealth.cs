using System;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player's health. In a vehicle, a crash or a hard landing is felt as a sudden change of speed, and that is what hurts: no
    /// sudden change, no damage, however it happened. On foot it is the speed of landing after a fall. Health comes back slowly to
    /// half. At zero the player is knocked out for a few seconds and then restored (PlayerSession puts them back somewhere safe).
    /// </summary>
    public sealed class PlayerHealth : MonoBehaviour
    {
        public const float Max = 100f;
        const float HarmlessDeltaV = 3f;              // m/s lost within a tenth of a second that a belted driver shrugs off (about 3 g)
        const float DamagePerMetrePerSecond = 4.2f;   // above that: 50 km/h into a wall costs about 45, 100 km/h is fatal
        const float HarmlessLanding = 6f;             // m/s: a drop of about 1.8 m, which a person lands without injury
        const float DamagePerLandingMetrePerSecond = 9f;   // above that: 3 m costs about 15, 8 m about 60, 15 m is fatal
        const int Window = 5;                         // fixed steps compared (0.1 s at 50 Hz)

        [SerializeField] float _regenDelay = 6f, _regenPerSecond = 2.5f, _regenCeiling = 50f, _downSeconds = 3.5f;

        public float Current { get; private set; } = Max;
        public float Fraction => Current / Max;
        public bool IsDown { get; private set; }
        /// <summary>Raised with the amount lost.</summary>
        public event Action<float> Damaged;
        public event Action KnockedOut;
        /// <summary>Raised when the player comes round with full health.</summary>
        public event Action Restored;

        readonly Vector3[] _history = new Vector3[Window]; int _at, _filled; float _sinceDamage = 999f, _downTimer, _cooldown;

        /// <summary>Health lost in a vehicle for a sudden change of speed, in metres per second.</summary>
        public static float DamageForImpact(float deltaV) => deltaV <= HarmlessDeltaV ? 0f : (deltaV - HarmlessDeltaV) * DamagePerMetrePerSecond;

        /// <summary>Health lost on foot for landing at a downward speed, in metres per second.</summary>
        public static float DamageForFall(float landingSpeed) => landingSpeed <= HarmlessLanding ? 0f : (landingSpeed - HarmlessLanding) * DamagePerLandingMetrePerSecond;

        /// <summary>Call once every physics step while the player is in a vehicle, with the vehicle's velocity.</summary>
        public void FeelVehicle(Vector3 velocity, float dt)
        {
            _cooldown -= dt;
            if (_filled == Window && _cooldown <= 0f && !IsDown)
            {
                float damage = DamageForImpact((velocity - _history[_at]).magnitude);       // _history[_at] is the oldest sample
                if (damage > 0f) { Damage(damage); _cooldown = 0.4f; }
            }
            _history[_at] = velocity; _at = (_at + 1) % Window; if (_filled < Window) _filled++;
        }

        /// <summary>Being picked up and put down (recover, god mode, getting in) is not an impact.</summary>
        public void ForgetMotion() { _filled = 0; _cooldown = 0.5f; }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsDown) { _downTimer -= dt; if (_downTimer <= 0f) Restore(); return; }
            _sinceDamage += dt;
            if (_sinceDamage > _regenDelay && Current < _regenCeiling) Current = Mathf.Min(_regenCeiling, Current + _regenPerSecond * dt);
        }

        public void Damage(float amount)
        {
            if (IsDown || amount <= 0f) return;
            Current = Mathf.Max(0f, Current - amount); _sinceDamage = 0f; Damaged?.Invoke(amount);
            if (Current <= 0f) { IsDown = true; _downTimer = _downSeconds; KnockedOut?.Invoke(); }
        }

        /// <summary>Full health again, and no longer knocked out.</summary>
        /// <summary>Sets the health outright (a loaded game).</summary>
        public void Set(float health) => Current = Mathf.Clamp(health, 1f, Max);
        public void Restore() { IsDown = false; Current = Max; _sinceDamage = 999f; ForgetMotion(); Restored?.Invoke(); }
    }
}
