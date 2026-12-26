using System;
using Idukki.Controls;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// The player on foot: walks, runs, jumps and falls like a person, at a person's speeds (a walk of about 5 km/h, a run of about
    /// 16), and cannot climb what a person could not. Turning is done by whoever owns the view (OnFootCamera sets the heading).
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerWalker : MonoBehaviour
    {
        public const float EyeHeight = 1.62f;

        [SerializeField] float _walkSpeed = 1.45f, _runSpeed = 4.4f, _acceleration = 12f, _airControl = 2f;
        [SerializeField] float _jumpHeight = 0.42f, _gravity = 9.81f, _walkStride = 0.72f, _runStride = 1.15f;

        CharacterController _body; GameControls _controls; PlayerHealth _health; Vector3 _velocity; float _sinceStep; bool _wasGrounded = true;

        public Vector3 Velocity => _velocity;
        public bool Grounded => _body && _body.isGrounded;
        public bool Running { get; private set; }
        /// <summary>Metres walked since standing still; the camera's sway and the footsteps follow it.</summary>
        public float Distance { get; private set; }
        /// <summary>Raised at each footfall with its weight, 0 to 1 (a run or a landing is heavier).</summary>
        public event Action<float> Footstep;

        void Awake() { _body = GetComponent<CharacterController>(); _controls = GameControls.Instance; _health = GetComponent<PlayerHealth>(); }

        /// <summary>Puts the player somewhere, standing still.</summary>
        public void Teleport(Vector3 position, float heading)
        {
            bool was = _body.enabled; _body.enabled = false; transform.SetPositionAndRotation(position, Quaternion.Euler(0f, heading, 0f)); _body.enabled = was;
            _velocity = Vector3.zero; _wasGrounded = true; Distance = 0f;
        }

        void Update()
        {
            if (!_body.enabled) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            Vector2 stick = Vector2.ClampMagnitude(_controls.Walk.ReadValue<Vector2>(), 1f); bool grounded = _body.isGrounded;
            Running = _controls.Run.IsPressed() && stick.y > 0.1f;                       // nobody sprints backwards
            Vector3 wanted = (transform.forward * stick.y + transform.right * stick.x) * (Running ? _runSpeed : _walkSpeed * (stick.y < -0.1f ? 0.7f : 1f));

            Vector3 flat = new Vector3(_velocity.x, 0f, _velocity.z);
            flat = Vector3.MoveTowards(flat, wanted, (grounded ? _acceleration : _airControl) * dt);
            float vertical = _velocity.y;
            if (grounded)
            {
                vertical = -2f;                                                           // a little push keeps the feet on slopes and steps
                if (_controls.Jump.WasPressedThisFrame()) vertical = Mathf.Sqrt(2f * _gravity * _jumpHeight);
            }
            else vertical -= _gravity * dt;

            float fallSpeed = -_velocity.y; _velocity = new Vector3(flat.x, vertical, flat.z);
            _body.Move(_velocity * dt);

            bool nowGrounded = _body.isGrounded;
            if (nowGrounded && !_wasGrounded)                                              // landed
            {
                if (_health) _health.Damage(PlayerHealth.DamageForFall(fallSpeed));
                Footstep?.Invoke(Mathf.Clamp01(0.5f + fallSpeed / 8f)); _sinceStep = 0f;
            }
            _wasGrounded = nowGrounded;

            float moved = new Vector3(_body.velocity.x, 0f, _body.velocity.z).magnitude * dt;
            if (nowGrounded && moved > 0.0005f)
            {
                Distance += moved; _sinceStep += moved;
                if (_sinceStep >= (Running ? _runStride : _walkStride)) { _sinceStep = 0f; Footstep?.Invoke(Running ? 0.8f : 0.45f); }
            }
            else if (moved <= 0.0005f) _sinceStep = Mathf.Max(_sinceStep, _walkStride * 0.5f);       // the first step after standing comes quickly
        }
    }
}
