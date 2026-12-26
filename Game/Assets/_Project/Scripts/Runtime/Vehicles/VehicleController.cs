using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// Four-wheel-drive vehicle on WheelColliders, driven by the real vehicle's figures (VehicleSpec): engine torque curve, gear ratios,
    /// weight, tyre size and drag decide acceleration, hill climbing and top speed. The driver changes gear automatically. Exposes engine
    /// speed, gear and throttle for the sound and the HUD.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(VehicleInput))]
    public sealed class VehicleController : MonoBehaviour
    {
        [Header("Wheels (front-left, front-right, rear-left, rear-right)")]
        [SerializeField] WheelCollider[] _wheels = new WheelCollider[4];
        [SerializeField] Transform[] _wheelVisuals = new Transform[4];

        [Header("Handling")]
        [SerializeField] float _brakeTorque = 4500f;
        [SerializeField] float _maxSteerAngle = 34f;
        [SerializeField] float _steeringFadeKmh = 100f;       // steering lock shrinks towards this speed
        [SerializeField] float _steerRate = 2.6f, _steerReturnRate = 4.5f;   // how fast hands turn the wheel and let it run back, in full locks per second
        [SerializeField] float _shiftPause = 0.45f;           // seconds off the power during a gear change
        [SerializeField] Vector3 _centerOfMass = new Vector3(0f, -0.45f, 0.1f);

        Rigidbody _body; VehicleInput _input; float _shiftTimer;

        public VehicleSpec Spec { get; private set; } = VehicleSpec.MahindraMajor();
        public float SpeedKmh => _body ? _body.linearVelocity.magnitude * 3.6f : 0f;
        public float EngineRpm { get; private set; }
        /// <summary>1 = first gear; -1 = reverse.</summary>
        public int Gear { get; private set; } = 1;
        public float Throttle01 { get; private set; }
        public float Steer { get; private set; }
        /// <summary>Angle of the front wheels in degrees; positive steers right.</summary>
        public float SteerAngle { get; private set; }
        /// <summary>How much the tyres are sliding, 0 (gripping) to 1 (fully sliding): drives tyre squeal.</summary>
        public float Slip { get; private set; }

        public void Configure(WheelCollider[] wheels, Transform[] visuals) { _wheels = wheels; _wheelVisuals = visuals; }

        void Awake()
        {
            _body = GetComponent<Rigidbody>(); _input = GetComponent<VehicleInput>(); _body.centerOfMass = _centerOfMass; _body.mass = Spec.MassKg;
            EngineRpm = Spec.IdleRpm;
        }

        void FixedUpdate()
        {
            float throttle = _input.Throttle, kmh = SpeedKmh, dt = Time.fixedDeltaTime;
            // A key is either down or up, but hands take time: turn the wheel at a human rate, and let it run back faster than it was wound on.
            float wanted = _input.Steer; bool unwinding = Mathf.Abs(wanted) < Mathf.Abs(Steer) || wanted * Steer < 0f;
            Steer = Mathf.MoveTowards(Steer, wanted, (unwinding ? _steerReturnRate : _steerRate) * dt);
            float angle = _maxSteerAngle * Mathf.Lerp(1f, 0.35f, kmh / _steeringFadeKmh) * Steer;
            _wheels[0].steerAngle = angle; _wheels[1].steerAngle = angle; SteerAngle = angle;

            float forward = Vector3.Dot(_body.linearVelocity, transform.forward);
            bool reverse = throttle < -0.05f && forward < 1f;
            bool againstMotion = (throttle > 0.05f && forward < -1f) || (throttle < -0.05f && forward > 1f);

            // Gearbox: reverse, or the forward gear a driver would pick for this speed.
            int index = Mathf.Clamp(Gear - 1, 0, Spec.GearRatios.Length - 1);
            if (reverse) Gear = -1;
            else
            {
                if (Gear < 1) { Gear = 1; index = 0; }
                int next = Spec.NextGear(Mathf.Max(0f, forward), index);
                if (next != index) { index = next; Gear = index + 1; _shiftTimer = _shiftPause; }
            }
            float ratio = (Gear == -1 ? Spec.ReverseRatio : Spec.GearRatios[index]) * Spec.FinalDrive;

            // Engine: full-throttle torque from the curve, scaled by the pedal, through the gears to four wheels.
            _shiftTimer -= dt; float pedal = againstMotion || _shiftTimer > 0f ? 0f : Mathf.Abs(throttle); Throttle01 = pedal;
            // In first and reverse the clutch slips on the way off the line, so the revs rise with the pedal before the wheels catch up.
            float slipping = Gear == -1 || index == 0 ? Mathf.Lerp(Spec.IdleRpm, Spec.LaunchRpm, pedal) : Spec.IdleRpm;
            EngineRpm = Mathf.Lerp(EngineRpm, Mathf.Max(slipping, Mathf.Abs(forward) / Spec.TyreRadius * ratio * 60f / (2f * Mathf.PI)), 1f - Mathf.Exp(-12f * dt));
            float wheelTorque = Spec.TorqueAt(EngineRpm) * pedal * ratio * Spec.DrivelineEfficiency / _wheels.Length * (Gear == -1 ? -1f : 1f);
            // With the pedal up the engine holds the vehicle back, more in the low gears: this is what makes hill descents safe.
            float engineBrake = pedal > 0.02f ? 0f : Spec.EngineBrakingNm * Mathf.InverseLerp(Spec.IdleRpm, Spec.GovernedRpm, EngineRpm) * ratio / _wheels.Length;
            float brake = _input.Handbrake ? _brakeTorque : againstMotion ? _brakeTorque * 0.7f : engineBrake + (Mathf.Abs(throttle) < 0.05f ? 60f : 0f);
            foreach (var w in _wheels) { w.motorTorque = wheelTorque; w.brakeTorque = brake; }

            float slide = 0f;
            foreach (var w in _wheels) if (w.GetGroundHit(out WheelHit hit)) slide = Mathf.Max(slide, Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip)));
            Slip = Mathf.InverseLerp(0.3f, 0.95f, slide);

            // Air and rolling resistance, which WheelColliders do not model. These, not a speed limit, set the top speed.
            Vector3 v = _body.linearVelocity; float speed = v.magnitude;
            if (speed > 0.2f) _body.AddForce(-v / speed * (0.5f * 1.2f * Spec.DragArea * speed * speed + Spec.RollingResistance * Spec.MassKg * 9.81f * (IsGrounded() ? 1f : 0f)));
        }

        bool IsGrounded() { foreach (var w in _wheels) if (w.isGrounded) return true; return false; }

        public bool AllWheelsGrounded { get { foreach (var w in _wheels) if (!w.isGrounded) return false; return true; } }
        /// <summary>Raised when the vehicle is picked up and put down (recover, teleport): not a movement anything should react to as physics.</summary>
        public event System.Action Repositioned;

        /// <summary>Puts the vehicle somewhere, at rest.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation); _body.position = position; _body.rotation = rotation;
            _body.linearVelocity = Vector3.zero; _body.angularVelocity = Vector3.zero; Repositioned?.Invoke();
        }

        void Update()
        {
            for (int i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].GetWorldPose(out Vector3 p, out Quaternion q);
                _wheelVisuals[i].SetPositionAndRotation(p, q);
            }
            if (_input.ResetPressedThisFrame) Recover();
        }

        /// <summary>Puts the vehicle upright where it is, for when it rolls over or gets stuck.</summary>
        public void Recover()
        {
            Teleport(transform.position + Vector3.up * 1.5f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }
    }
}
