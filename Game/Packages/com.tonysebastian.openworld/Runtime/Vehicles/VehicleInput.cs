using OpenWorld.Controls;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// What the driver is asking for right now. The controls are sampled once per frame, in Update, and held: physics code runs in
    /// FixedUpdate, where the Input System's state is not reliably the game's own (in the editor it can be the editor's), so nothing
    /// reads devices from there. Disable this component to take the driver's hands off (god mode, knocked out).
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class VehicleInput : MonoBehaviour
    {
        const float StandsBelow = 0.6f; // metres a second

        GameControls _controls;
        float _throttle;
        float _steer;
        bool _handbrake;
        bool _horn;
        bool _leftRolling;
        Rigidbody _body;

        public float Throttle => enabled ? _throttle : 0f;
        public float Steer => enabled ? _steer : 0f;
        public bool Handbrake => enabled ? _handbrake : !(_leftRolling && _body.linearVelocity.sqrMagnitude > StandsBelow * StandsBelow);
        public bool HornHeld => enabled && _horn;

        /// <summary>He leapt off while it went: nobody brakes it. Once it stands, it stays.</summary>
        public void LeftRolling() => _leftRolling = true;

        /// <summary>True while somebody other than the player drives: the player's keys do nothing here, and <see cref="Drive"/> sets the pedals.</summary>
        public bool Autopilot { get; set; }

        public void Drive(float throttle, float steer, bool handbrake, bool horn)
        {
            _throttle = throttle;
            _steer = steer;
            _handbrake = handbrake;
            _horn = horn;
        }

        public bool ToggleViewPressedThisFrame => enabled && !Autopilot && _controls.ChangeView.WasPressedThisFrame();

        /// <summary>Mouse movement this frame, in pixels (x right, y up). Already a per-frame amount: never multiply by delta time.</summary>
        public Vector2 MouseLook => enabled && !Autopilot ? _controls.MouseLook.ReadValue<Vector2>() : Vector2.zero;

        /// <summary>Right stick, -1..1 per axis. A rate: multiply by delta time.</summary>
        public Vector2 StickLook => enabled && !Autopilot ? _controls.StickLook.ReadValue<Vector2>() : Vector2.zero;
        public bool ResetPressedThisFrame => enabled && !Autopilot && _controls.Recover.WasPressedThisFrame();

        void Awake()
        {
            _controls = GameControls.Instance;
            _body = GetComponent<Rigidbody>();
        }

        void OnEnable() => _leftRolling = false;

        void Update()
        {
            if (Autopilot)
            {
                return;
            }

            _throttle = _controls.Throttle.ReadValue<float>();
            _steer = _controls.Steer.ReadValue<float>();
            _handbrake = _controls.Handbrake.IsPressed();
            _horn = _controls.Horn.IsPressed();
        }

        void OnDisable()
        {
            _throttle = 0f;
            _steer = 0f;
            _handbrake = false;
            _horn = false;
        }
    }
}
