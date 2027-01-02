using System;
using System.Collections.Generic;
using OpenWorld.Rules.Vehicles;
using OpenWorld.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// A vehicle on WheelColliders (the four-wheel-drive jeep, the three-wheeled auto rickshaw, the bus), driven by the real vehicle's figures
    /// (VehicleSpec): engine torque curve, gear ratios, weight, tyre size and drag decide acceleration, hill climbing and top speed. The driver changes
    /// gear by himself. Exposes engine speed, gear and throttle for the sound and the HUD. What the engine, the hands and the ground do are rules
    /// (Rules/Vehicles: Drivetrain, Steering, UnderTheWheels, TankAndHeat, Shaking); here they are asked at every step and Unity's wheels obey.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(VehicleInput))]
    public sealed partial class VehicleController : MonoBehaviour, IMovesAbout
    {
        [AutoStaticsCleanup]
        static readonly List<VehicleController> Vehicles = new List<VehicleController>();

        [Header("Wheels (a jeep: front-left, front-right, rear-left, rear-right; an auto: front, rear-left, rear-right)")]
        /// <summary>Where the jeep's weight sits, from its origin.</summary>
        public static readonly Vector3 JeepIsHeavyAt = new Vector3(0f, -0.45f, 0.1f);

        [SerializeField]
        WheelCollider[] _wheels = new WheelCollider[4];

        [SerializeField]
        Transform[] _wheelVisuals = new Transform[4];

        [SerializeField]
        int[] _steered = { 0, 1 };

        [SerializeField]
        int[] _driven = { 0, 1, 2, 3 };

        [SerializeField]
        string _model = "MahindraMajor"; // which VehicleSpec this is

        [Header("Handling")]
        [SerializeField]
        float _brakeTorque = 4500f;

        [SerializeField]
        float _maxSteerAngle = 34f;

        [SerializeField]
        float _steeringFadeKmh = 100f;

        [SerializeField]
        float _steerRate = 2.6f;

        [SerializeField]
        float _steerReturnRate = 4.5f;

        [SerializeField]
        Vector3 _centerOfMass = JeepIsHeavyAt;

        [SerializeField]
        float _steerWithinG = 0f;

        [SerializeField]
        float _wheelbase = 2.1f;

        // Wheel physics steps per physics step. Small light wheels need more: with Unity's default (fewer steps above 5 m/s) an auto
        // rickshaw's wheels lock up and spin at random from 20 km/h and the vehicle brakes itself to a stop. Zero keeps the default.
        [SerializeField]
        int _wheelSubsteps = 0;

        Steering _hands = new Steering();
        Drivetrain _drive = new Drivetrain(VehicleSpec.MahindraMajor(), 4, 0f);
        UnderTheWheels _under = new UnderTheWheels(0);
        readonly TankAndHeat _tank = new TankAndHeat();
        readonly Shaking _shaking = new Shaking();
        WheelsOnTheGround _ground;
        Rigidbody _body;
        VehicleInput _input;

        /// <summary>Raised when the vehicle is picked up and put down (recover, teleport): not a movement anything should react to as physics.</summary>
        public event Action Repositioned;

        /// <summary>Every vehicle in the world that is switched on.</summary>
        public static IReadOnlyList<VehicleController> All => Vehicles;

        public VehicleSpec Spec => _drive.Spec;

        public Vector3 Velocity => _body ? _body.linearVelocity : Vector3.zero;

        public float SpeedKmh => Velocity.magnitude * 3.6f;

        public float EngineRpm => _drive.Rpm;

        /// <summary>1 = first gear; -1 = reverse.</summary>
        public int Gear => _drive.Gear;

        /// <summary>A gear is being changed this moment, up (1) or down (-1); 0 otherwise.</summary>
        public int Changing => _drive.Changing;

        /// <summary>How far the driver has taken low range against something that holds him: 0 not at all, 1 fully.</summary>
        public float LowRangeTaken => _drive.LowRange;

        public float Throttle01 => _drive.Pedal;

        /// <summary>0 on the level, 1 on a steep climb, where every vehicle pulls harder and goes faster (VehicleSpec.ClimbTorque).</summary>
        public float ClimbHelp => _drive.ClimbHelp;

        /// <summary>The foot or the hand is on the brake: the brake lamps burn.</summary>
        public bool Braking => _drive.Braking;

        /// <summary>How full the tank is, 0 to 1.</summary>
        public float Fuel => _tank.Fuel;

        /// <summary>The engine's warmth, 0 cold to 1 boiling.</summary>
        public float Heat => _tank.Heat;

        public float Steer => _hands.Taken;

        /// <summary>Angle of the front wheels in degrees; positive steers right.</summary>
        public float SteerAngle => _hands.Angle;

        /// <summary>The furthest the front wheels may turn at the present speed, in degrees.</summary>
        public float LockNow => _hands.LockNow;

        /// <summary>The distance between the axles, in metres.</summary>
        public float Wheelbase => _wheelbase;

        /// <summary>How much the tyres are sliding, 0 (gripping) to 1 (fully sliding): drives tyre squeal.</summary>
        public float Slip => _under.Slip;

        /// <summary>The share of its wheels that run on bare ground, 0 to 1.</summary>
        public float OffTheTarmac => _under.OffTheTarmac;

        /// <summary>How soft and wet the earth under the wheels is, 0 (stones, tar) to 1 (mud).</summary>
        public float SoftGround => _under.SoftGround;

        /// <summary>The grip under the wheels now, as a share of dry tarmac.</summary>
        public float Grip => _under.Grip;

        /// <summary>How hard the road is throwing the body about, 0 (smooth) to 1 (a heavy bump), fading over a moment: drives the rattling.</summary>
        public float Shake => _shaking.Now;

        /// <summary>True once the engine has been cranked and has fired. Getting in starts it; there is nothing for the player to do.</summary>
        public bool EngineRunning => _drive.Cranked && PowerLeft > 0f && !Drowned;

        /// <summary>The engine has swallowed water (VehicleInWater): dead until it has stood dry a while, then it is cranked again.</summary>
        public bool Drowned { get; set; }

        /// <summary>The share of its power the engine still has after damage (VehicleDamage); 0 is a dead engine.</summary>
        public float PowerLeft { get; set; } = 1f;

        /// <summary>True while somebody is at the controls. An empty vehicle stands with its engine off and its brakes on.</summary>
        public bool Occupied => _input && _input.enabled;

        public bool AllWheelsGrounded => _ground.All;

        public bool AnyWheelGrounded => _ground.Any;

        public void Wheels(float wheelbase) => _wheelbase = wheelbase;

        public void Refuel() => _tank.Fill();

        public void Configure(WheelCollider[] wheels, Transform[] visuals)
        {
            _wheels = wheels;
            _wheelVisuals = visuals;
        }

        public void Configure(
            WheelCollider[] wheels,
            Transform[] visuals,
            string model,
            int[] steered,
            int[] driven,
            float brakeTorque,
            float maxSteerAngle,
            Vector3 centreOfMass,
            float steerWithinG,
            float wheelbase,
            int wheelSubsteps
        )
        {
            Configure(wheels, visuals);
            _model = model;
            _steered = steered;
            _driven = driven;
            _brakeTorque = brakeTorque;
            _maxSteerAngle = maxSteerAngle;
            _centerOfMass = centreOfMass;
            _steerWithinG = steerWithinG;
            _wheelbase = wheelbase;
            _wheelSubsteps = wheelSubsteps;
            _drive = new Drivetrain(VehicleSpec.ByModel(model), driven.Length, brakeTorque);
        }

        /// <summary>Puts the vehicle somewhere, at rest.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            transform.SetPositionAndRotation(position, rotation);
            _body.position = position;
            _body.rotation = rotation;
            if (!_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            _shaking.Still();
            Repositioned?.Invoke();
        }

        /// <summary>Puts the vehicle upright where it is, for when it rolls over or gets stuck.</summary>
        public void Recover()
        {
            Teleport(transform.position + Vector3.up * 1.5f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
        }

        void OnEnable()
        {
            Vehicles.Add(this);
            MovesAbout.Came(this);
        }

        void OnDisable()
        {
            Vehicles.Remove(this);
            MovesAbout.Went(this);
        }

        const float PushedApart = 4f; // metres a second: two set down in one place slide apart; the engine's own ten and more threw one 60 metres (P-0133)

        void Awake()
        {
            _drive = new Drivetrain(VehicleSpec.ByModel(_model), _driven.Length, _brakeTorque);
            _hands = new Steering
            {
                MostDegrees = _maxSteerAngle,
                FadesByKmh = _steeringFadeKmh,
                WindsOn = _steerRate,
                RunsBack = _steerReturnRate,
                WithinG = _steerWithinG,
                Wheelbase = _wheelbase,
            };
            _ground = new WheelsOnTheGround(_wheels, _wheelVisuals, _steered, _driven);
            _under = _ground.Under;
            if (_wheelSubsteps > 0)
            {
                _wheels[0].ConfigureVehicleSubsteps(5f, _wheelSubsteps, _wheelSubsteps); // one call covers the whole vehicle
            }

            _input = GetComponent<VehicleInput>();
            _body = GetComponent<Rigidbody>();
            _body.centerOfMass = _centerOfMass;
            _body.mass = Spec.MassKg;
            _body.maxDepenetrationVelocity = PushedApart;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector3 velocity = _body.linearVelocity;
            float kmh = velocity.magnitude * 3.6f;

            // A parked vehicle's body goes to sleep, and torque at a wheel does not wake it: without this a vehicle that has stood
            // for a while sits still for seconds after the driver puts a foot down.
            if (Occupied && _body.IsSleeping())
            {
                _body.WakeUp();
            }

            _drive.Crank(Occupied && !Drowned, dt);
            _hands.Step(_input.Steer, kmh, dt);
            _ground.Turn(_hands.Angle);
            _ground.Give(_drive.Step(OnTheRoad(velocity), dt), _drive.Braking, kmh / 3.6f);
            _tank.Step(EngineRunning, _drive.Load, kmh, dt);
            _ground.Feel(dt);
            _shaking.Step(Vector3.Dot(velocity, transform.up), dt);
            HoldBack(velocity);
        }

        void Update()
        {
            _ground.Draw();
            if (_input.ResetPressedThisFrame)
            {
                Recover();
            }
        }

        OnTheRoad OnTheRoad(Vector3 velocity)
        {
            Vector3 ahead = transform.forward;
            return new OnTheRoad
            {
                Throttle = _input.Throttle,
                Handbrake = _input.Handbrake,
                EngineRuns = EngineRunning,
                PowerLeft = PowerLeft,
                Forward = Vector3.Dot(velocity, ahead),
                Uphill = ahead.y,
                Grounded = _ground.Any,
                Slip = Slip,
            };
        }

        // Air, rolling and soft ground, which WheelColliders do not model.
        void HoldBack(Vector3 velocity)
        {
            float speed = velocity.magnitude;
            if (speed > 0.2f)
            {
                _body.AddForce(-velocity / speed * Spec.HeldBack(speed, _ground.Any, _under.HoldsBack));
            }
        }
    }
}
