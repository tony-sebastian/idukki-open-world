using Idukki.Rules.Vehicles;
using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// A vehicle on WheelColliders (the four-wheel-drive jeep, the three-wheeled auto rickshaw), driven by the real vehicle's figures (VehicleSpec): engine torque curve, gear ratios,
    /// weight, tyre size and drag decide acceleration, hill climbing and top speed. The driver changes gear automatically. Exposes engine
    /// speed, gear and throttle for the sound and the HUD.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(VehicleInput))]
    public sealed class VehicleController : MonoBehaviour
    {
        [Header("Wheels (a jeep: front-left, front-right, rear-left, rear-right; an auto: front, rear-left, rear-right)")]
        [SerializeField] WheelCollider[] _wheels = new WheelCollider[4];
        [SerializeField] Transform[] _wheelVisuals = new Transform[4];
        [SerializeField] int[] _steered = { 0, 1 };
        [SerializeField] int[] _driven = { 0, 1, 2, 3 };
        [SerializeField] string _model = "MahindraMajor";      // which VehicleSpec this is

        [Header("Handling")]
        [SerializeField] float _brakeTorque = 4500f;
        [SerializeField] float _maxSteerAngle = 34f;
        [SerializeField] float _steeringFadeKmh = 100f;       // steering lock shrinks towards this speed
        [SerializeField] float _steerRate = 2.6f, _steerReturnRate = 4.5f;   // how fast hands turn the wheel and let it run back, in full locks per second
        [SerializeField] Vector3 _centerOfMass = new Vector3(0f, -0.45f, 0.1f);
        // A driver does not turn the bars further than the vehicle can take at the speed it is doing. Zero leaves the lock unlimited
        // (the jeep slides before it tips); a three-wheeler tips first, so its lock is held to this much sideways acceleration.
        [SerializeField] float _steerWithinG = 0f, _wheelbase = 2.1f;
        // Wheel physics steps per physics step. Small light wheels need more: with Unity's default (fewer steps above 5 m/s) an auto
        // rickshaw's wheels lock up and spin at random from 20 km/h and the vehicle brakes itself to a stop. Zero keeps the default.
        [SerializeField] int _wheelSubsteps = 0;

        static readonly List<VehicleController> Vehicles = new List<VehicleController>();
        /// <summary>Every vehicle in the world that is switched on.</summary>
        public static IReadOnlyList<VehicleController> All => Vehicles;

        const float StartSeconds = 0.6f;                        // key to running engine; Audio/VehicleSoundBank's start recording is cut to match
        Rigidbody _body; VehicleInput _input; float _shiftTimer, _runningFor, _rise, _hill;

        public VehicleSpec Spec { get; private set; } = VehicleSpec.MahindraMajor();
        public Vector3 Velocity => _body ? _body.linearVelocity : Vector3.zero;
        public float SpeedKmh => _body ? _body.linearVelocity.magnitude * 3.6f : 0f;
        public float EngineRpm { get; private set; }
        /// <summary>1 = first gear; -1 = reverse.</summary>
        public int Gear { get; private set; } = 1;
        /// <summary>How far the driver has taken low range against something that holds him: 0 not at all, 1 fully.</summary>
        public float LowRangeTaken => _lever.Taken;
        readonly LowRangeLever _lever = new LowRangeLever();
        public float Throttle01 { get; private set; }
        /// <summary>How full the tank is, 0 to 1: a full one lasts about 300 km on these hills. It is filled at home over night; the last twentieth is a reserve that does not run out.</summary>
        public float Fuel { get; private set; } = 0.8f;
        public void Refuel() => Fuel = 1f;
        /// <summary>The engine's warmth, 0 cold to 1 boiling: about half when warm, more on a long climb in a low gear.</summary>
        public float Heat { get; private set; }
        void Consume(float dt) { float load = Throttle01 * Mathf.InverseLerp(0f, Spec.GovernedRpm, EngineRpm), warm = EngineRunning ? 0.48f + 0.30f * load * Mathf.InverseLerp(45f, 8f, SpeedKmh) + 0.10f * load : 0f; Heat = Mathf.MoveTowards(Heat, warm, dt * (EngineRunning ? 0.012f : 0.002f)); if (EngineRunning) Fuel = Mathf.Max(0.05f, Fuel - dt * (0.06f + load) * 7.5e-5f); }
        public float Steer { get; private set; }
        /// <summary>Angle of the front wheels in degrees; positive steers right.</summary>
        public float SteerAngle { get; private set; }
        /// <summary>The furthest the front wheels may turn at the present speed, in degrees.</summary>
        public float LockNow { get; private set; } = 30f;
        public float Wheelbase => _wheelbase;
        /// <summary>The distance between the axles, in metres.</summary>
        public void Wheels(float wheelbase) => _wheelbase = wheelbase;

        /// <summary>0 on the level, 1 on a steep climb, where every vehicle pulls harder and goes faster (VehicleSpec.ClimbTorque).</summary>
        public float ClimbHelp { get; private set; }

        /// <summary>How much the tyres are sliding, 0 (gripping) to 1 (fully sliding): drives tyre squeal.</summary>
        public float Slip { get; private set; }
        /// <summary>The share of its wheels that run on bare ground, 0 to 1.</summary>
        public float OffTheTarmac { get; private set; }
        /// <summary>How soft and wet the earth under the wheels is, 0 (stones, tar) to 1 (mud).</summary>
        public float SoftGround { get; private set; }

        /// <summary>The grip under the wheels now, as a share of dry tarmac.</summary>
        public float Grip { get; private set; } = 1f;
        const float EarthGrip = 0.80f, EarthSoft = 0.030f; float[] _grip = new float[0], _along, _across;

        /// <summary>How hard the road is throwing the body about, 0 (smooth) to 1 (a heavy bump), fading over a moment: drives the rattling.</summary>
        public float Shake { get; private set; }
        /// <summary>True once the engine has been cranked and has fired. Getting in starts it; there is nothing for the player to do.</summary>
        public bool EngineRunning => _runningFor >= StartSeconds && PowerLeft > 0f && !Drowned;
        /// <summary>The engine has swallowed water (VehicleInWater): dead until it has stood dry a while, then it is cranked again.</summary>
        public bool Drowned { get; set; }
        /// <summary>The share of its power the engine still has after damage (VehicleDamage); 0 is a dead engine.</summary>
        public float PowerLeft { get; set; } = 1f;

        /// <summary>The foot or the hand is on the brake: the brake lamps burn.</summary>
        public bool Braking { get; private set; }
        /// <summary>True while somebody is at the controls. An empty vehicle stands with its engine off and its brakes on.</summary>
        /// <summary>A gear is being changed this moment, up (1) or down (-1); 0 otherwise.</summary>
        public int Changing => _shiftTimer > 0f ? _changeWay : 0; int _changeWay;
        public bool Occupied => _input && _input.enabled;

        public void Configure(WheelCollider[] wheels, Transform[] visuals) { _wheels = wheels; _wheelVisuals = visuals; }

        public void Configure(WheelCollider[] wheels, Transform[] visuals, string model, int[] steered, int[] driven, float brakeTorque, float maxSteerAngle, Vector3 centreOfMass, float steerWithinG, float wheelbase, int wheelSubsteps)
        {
            _wheels = wheels; _wheelVisuals = visuals; _model = model; _steered = steered; _driven = driven; _brakeTorque = brakeTorque; _maxSteerAngle = maxSteerAngle; _centerOfMass = centreOfMass;
            _steerWithinG = steerWithinG; _wheelbase = wheelbase; _wheelSubsteps = wheelSubsteps; Spec = VehicleSpec.ByModel(model);
        }

        void OnEnable() => Vehicles.Add(this);
        void OnDisable() => Vehicles.Remove(this);

        void Awake()
        {
            Spec = VehicleSpec.ByModel(_model);
            if (_wheelSubsteps > 0 && _wheels.Length > 0) _wheels[0].ConfigureVehicleSubsteps(5f, _wheelSubsteps, _wheelSubsteps);        // one call covers the whole vehicle
            _body = GetComponent<Rigidbody>(); _input = GetComponent<VehicleInput>(); _body.centerOfMass = _centerOfMass; _body.mass = Spec.MassKg;
            EngineRpm = Spec.IdleRpm;
        }

        void FixedUpdate()
        {
            // A parked vehicle's body goes to sleep, and torque at a wheel does not wake it: without this a vehicle that has stood
            // for a while sits still for seconds after the driver puts a foot down.
            if (Occupied && _body.IsSleeping()) _body.WakeUp();
            _runningFor = Occupied && !Drowned ? _runningFor + Time.fixedDeltaTime : 0f;
            float throttle = _input.Throttle, kmh = SpeedKmh, dt = Time.fixedDeltaTime;
            // A key is either down or up, but hands take time: turn the wheel at a human rate, and let it run back faster than it was wound on.
            float wanted = _input.Steer; bool unwinding = Mathf.Abs(wanted) < Mathf.Abs(Steer) || wanted * Steer < 0f;
            Steer = Mathf.MoveTowards(Steer, wanted, (unwinding ? _steerReturnRate : _steerRate) * dt);
            float lockNow = _maxSteerAngle * Mathf.Lerp(1f, 0.35f, kmh / _steeringFadeKmh), metresPerSecond = kmh / 3.6f;
            if (_steerWithinG > 0f && metresPerSecond > 1f) lockNow = Mathf.Min(lockNow, Mathf.Atan(_wheelbase * _steerWithinG * 9.81f / (metresPerSecond * metresPerSecond)) * Mathf.Rad2Deg);
            LockNow = lockNow; float angle = lockNow * Steer;
            foreach (int i in _steered) _wheels[i].steerAngle = angle;
            SteerAngle = angle;

            float forward = Vector3.Dot(_body.linearVelocity, transform.forward);
            bool reverse = throttle < -0.05f && forward < 1f;
            bool againstMotion = (throttle > 0.05f && forward < -1f) || (throttle < -0.05f && forward > 1f);

            // Gearbox: reverse, or the forward gear a driver would pick for this speed.
            int index = Mathf.Clamp(Gear - 1, 0, Spec.GearRatios.Length - 1);
            if (reverse) Gear = -1;
            else
            {
                if (Gear < 1) { Gear = 1; index = 0; }
                if (IsGrounded()) _hill = Mathf.Lerp(_hill, transform.forward.y * Spec.MassKg * 9.81f, 1f - Mathf.Exp(-3f * dt));        // the slope he feels, not every bump
                int next = Spec.NextGear(Mathf.Max(0f, forward), index, _hill);
                if (next != index) { _changeWay = next > index ? 1 : -1; index = next; Gear = index + 1; _shiftTimer = VehicleSpec.ShiftSeconds; }
            }
            // More pull and more speed up a steep road, for every vehicle: VehicleSpec.ClimbTorque.
            float pull = transform.forward.y * (Gear == -1 ? -1f : 1f) * Spec.MassKg * 9.81f; ClimbHelp = Spec.Steep(Gear == -1 ? pull : _hill); float longer = Mathf.Lerp(1f, VehicleSpec.ClimbSpeed, ClimbHelp), stronger = Mathf.Lerp(1f, VehicleSpec.ClimbTorque, ClimbHelp);
            float ratio = (Gear == -1 ? Spec.ReverseRatio : Spec.GearRatios[index]) * Spec.FinalDrive;
            float lever = _lever.Step(dt, Mathf.Abs(throttle), forward, Slip, _input.Handbrake);          // held by a ledge, he takes low range himself
            if (Gear == -1 || index == 0) ratio *= Spec.CrawlWith(forward / longer, pull, lever);        // the last, steepest metres

            // Engine: full-throttle torque from the curve, scaled by the pedal, through the gears to four wheels.
            _shiftTimer -= dt; float pedal = againstMotion || _shiftTimer > 0f || !EngineRunning ? 0f : Mathf.Abs(throttle); Throttle01 = pedal; Consume(dt);
            // In first and reverse the clutch slips on the way off the line, so the revs rise with the pedal before the wheels catch up.
            float slipping = Gear == -1 || index == 0 ? Mathf.Lerp(Spec.IdleRpm, Spec.LaunchRpm, pedal) : Spec.IdleRpm;
            EngineRpm = Mathf.Lerp(EngineRpm, Mathf.Max(slipping, Mathf.Abs(forward) / longer / Spec.TyreRadius * ratio * 60f / (2f * Mathf.PI)), 1f - Mathf.Exp(-12f * dt));
            float wheelTorque = Spec.TorqueAt(EngineRpm) * PowerLeft * pedal * ratio * stronger * Spec.DrivelineEfficiency / _driven.Length * (Gear == -1 ? -1f : 1f);
            if (ClimbHelp > 0f && pedal > 0f && EngineRunning) { float least = Spec.LeastPull(Mathf.Max(0f, Gear == -1 ? -forward : forward), Gear == -1 ? pull : _hill) * Spec.TyreRadius * PowerLeft * pedal / _driven.Length; if (Mathf.Abs(wheelTorque) < least) wheelTorque = least * (Gear == -1 ? -1f : 1f); }
            // With the pedal up the engine holds the vehicle back, more in the low gears: this is what makes hill descents safe.
            float engineBrake = pedal > 0.02f || _shiftTimer > 0f ? 0f : Spec.EngineBrakingNm * Mathf.InverseLerp(Spec.IdleRpm, Spec.GovernedRpm, EngineRpm) * ratio / _driven.Length;
            float brake = _input.Handbrake ? _brakeTorque : againstMotion ? _brakeTorque * 0.7f : engineBrake + (Mathf.Abs(throttle) < 0.05f ? 60f : 0f);
            Braking = _input.Handbrake || againstMotion; foreach (var w in _wheels) { w.motorTorque = 0f; w.brakeTorque = brake; }
            foreach (int i in _driven) _wheels[i].motorTorque = wheelTorque;

            // The ground under each wheel: how well it holds, and how hard it holds back.
            if (_grip.Length != _wheels.Length) { _grip = new float[_wheels.Length]; _along = System.Array.ConvertAll(_wheels, w => w.forwardFriction.stiffness); _across = System.Array.ConvertAll(_wheels, w => w.sidewaysFriction.stiffness); System.Array.Fill(_grip, 1f); }
            float softest = 0f, slide = 0f, held = 0f, holds = 0f; int bare = 0, down = 0;
            for (int i = 0; i < _wheels.Length; i++)
            {
                WheelCollider w = _wheels[i]; if (!w.GetGroundHit(out WheelHit hit)) continue; down++; float grip = 1f, soft = 0f;
                if (hit.collider is TerrainCollider) { bare++; grip = EarthGrip; soft = EarthSoft; } else if (hit.collider.TryGetComponent(out World.TrailSurface trail)) { bare++; trail.At(hit.point, out grip, out soft, out _); } softest = Mathf.Max(softest, soft);
                grip *= World.Weather.Hold; float was = _grip[i]; _grip[i] = Mathf.MoveTowards(was, grip, 4f * dt); if (_grip[i] != was) { WheelFrictionCurve f = w.forwardFriction, s = w.sidewaysFriction; f.stiffness = _along[i] * _grip[i]; s.stiffness = _across[i] * _grip[i]; w.forwardFriction = f; w.sidewaysFriction = s; } holds += _grip[i]; held += soft * hit.force;
                slide = Mathf.Max(slide, Mathf.Max(Mathf.Abs(hit.sidewaysSlip), Mathf.Abs(hit.forwardSlip)));
            }
            float wetEarth = World.Weather.Instance ? World.Weather.Instance.Wet : 0f; SoftGround = bare == 0 || down == 0 ? 0f : Mathf.Clamp01(Mathf.InverseLerp(0.03f, 0.10f, softest) + wetEarth * 0.7f);
            if (down > 0) { OffTheTarmac = bare / (float)down; Grip = holds / down; }
            Slip = Mathf.InverseLerp(0.3f, 0.95f, slide);

            float rise = Vector3.Dot(_body.linearVelocity, transform.up), jolt = Mathf.Abs(rise - _rise) / dt; _rise = rise;
            Shake = Mathf.Max(Shake - dt * 3f, Mathf.InverseLerp(1.5f, 9f, jolt));

            // Air and rolling resistance, which WheelColliders do not model. These, not a speed limit, set the top speed.
            Vector3 v = _body.linearVelocity; float speed = v.magnitude;
            if (speed > 0.2f) _body.AddForce(-v / speed * (0.5f * 1.2f * Spec.DragArea * speed * speed + Spec.RollingResistance * Spec.MassKg * 9.81f * (IsGrounded() ? 1f : 0f) + held * Mathf.Clamp01(speed)));
        }

        bool IsGrounded() { foreach (var w in _wheels) if (w.isGrounded) return true; return false; }

        public bool AllWheelsGrounded { get { foreach (var w in _wheels) if (!w.isGrounded) return false; return true; } }
        /// <summary>Raised when the vehicle is picked up and put down (recover, teleport): not a movement anything should react to as physics.</summary>
        public event System.Action Repositioned;

        /// <summary>Puts the vehicle somewhere, at rest.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation); _body.position = position; _body.rotation = rotation;
            if (!_body.isKinematic) { _body.linearVelocity = Vector3.zero; _body.angularVelocity = Vector3.zero; } _rise = 0f; Shake = 0f; Repositioned?.Invoke();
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
