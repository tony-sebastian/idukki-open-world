using System;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player's health. A crash or a hard landing is felt as a sudden change of speed, and that is what hurts: no change of speed,
    /// no damage, however it happened. Health comes back slowly to half; at zero the player is knocked out and put back where they
    /// were last driving safely. Lives on the player's vehicle until the player can walk.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PlayerHealth : MonoBehaviour
    {
        public const float Max = 100f;
        const float HarmlessDeltaV = 3f;          // m/s lost within a tenth of a second that a belted driver shrugs off (about 3 g)
        const float DamagePerMetrePerSecond = 4.2f;   // above that: 50 km/h into a wall costs about 45, 100 km/h is fatal
        const int Window = 5;                     // fixed steps compared (0.1 s at 50 Hz)

        [SerializeField] float _regenDelay = 6f, _regenPerSecond = 2.5f, _regenCeiling = 50f, _downSeconds = 3.5f;

        public float Current { get; private set; } = Max;
        public float Fraction => Current / Max;
        public bool IsDown { get; private set; }
        /// <summary>Raised with the amount lost.</summary>
        public event Action<float> Damaged;
        public event Action Recovered;

        Rigidbody _body; VehicleController _vehicle; VehicleInput _input;
        readonly Vector3[] _history = new Vector3[Window]; int _at, _filled; float _sinceDamage = 999f, _downTimer, _cooldown, _safeTimer;
        Vector3 _safePosition; Quaternion _safeRotation; bool _hasSafe;

        /// <summary>Health lost for a sudden change of speed, in metres per second.</summary>
        public static float DamageForImpact(float deltaV) => deltaV <= HarmlessDeltaV ? 0f : (deltaV - HarmlessDeltaV) * DamagePerMetrePerSecond;

        void Awake()
        {
            _body = GetComponent<Rigidbody>(); _vehicle = GetComponent<VehicleController>(); _input = GetComponent<VehicleInput>();
            if (_vehicle) _vehicle.Repositioned += ForgetMotion;
        }

        void OnDestroy() { if (_vehicle) _vehicle.Repositioned -= ForgetMotion; }

        /// <summary>Being picked up and put down (recover, god mode) is not an impact.</summary>
        void ForgetMotion() { _filled = 0; _cooldown = 0.5f; }

        void FixedUpdate()
        {
            Vector3 v = _body.linearVelocity; float dt = Time.fixedDeltaTime; _cooldown -= dt;
            if (_filled == Window && _cooldown <= 0f && !IsDown)
            {
                float deltaV = (v - _history[_at]).magnitude;                 // _history[_at] is the oldest sample
                float damage = DamageForImpact(deltaV); if (damage > 0f) { Damage(damage); _cooldown = 0.4f; }
            }
            _history[_at] = v; _at = (_at + 1) % Window; if (_filled < Window) _filled++;

            // Remember where the player was last driving normally, for coming round after a knock-out.
            _safeTimer -= dt;
            if (_safeTimer <= 0f && !IsDown && _vehicle && _vehicle.AllWheelsGrounded && transform.up.y > 0.9f && Current > 0f)
            {
                _safeTimer = 1f; _safePosition = transform.position; _safeRotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f); _hasSafe = true;
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (IsDown) { _downTimer -= dt; if (_downTimer <= 0f) ComeRound(); return; }
            _sinceDamage += dt;
            if (_sinceDamage > _regenDelay && Current < _regenCeiling) Current = Mathf.Min(_regenCeiling, Current + _regenPerSecond * dt);
        }

        public void Damage(float amount)
        {
            if (IsDown || amount <= 0f) return;
            Current = Mathf.Max(0f, Current - amount); _sinceDamage = 0f; Damaged?.Invoke(amount);
            if (Current <= 0f) { IsDown = true; _downTimer = _downSeconds; if (_input) _input.enabled = false; }
        }

        /// <summary>Full health, on the road, driving again.</summary>
        public void ComeRound()
        {
            IsDown = false; Current = Max; _sinceDamage = 999f; if (_input) _input.enabled = true;
            if (_vehicle && _hasSafe) _vehicle.Teleport(_safePosition + Vector3.up * 0.4f, _safeRotation);
            Recovered?.Invoke();
        }
    }
}
