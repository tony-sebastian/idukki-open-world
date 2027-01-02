using System;
using Idukki.Audio;
using Idukki.Core;
using Idukki.Rules.Water;
using Idukki.World;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// What water does to a vehicle: it floats, a current carries it off, it fills and sinks, and its engine drowns. How, are rules (Rules/Water: Hull,
    /// DrownedEngine, IntoTheWater); here the water is looked for, the forces are given to the body, and the splash is made.
    /// </summary>
    [RequireComponent(typeof(VehicleController), typeof(Rigidbody))]
    public sealed class VehicleInWater : MonoBehaviour
    {
        const float LooksEvery = 0.12f; // a dry vehicle only looks for water now and then
        const float NearFrom = 1.2f;

        [SerializeField]
        Vector3 _size = new Vector3(1.5f, 0.85f, 3.5f); // the tub that holds air: width, height, length

        [SerializeField]
        Vector3 _middle = new Vector3(0f, -0.05f, 0f); // its middle, from the vehicle's own

        [SerializeField]
        Vector3 _intake = new Vector3(0f, 0.45f, 1.3f); // where the engine breathes

        [SerializeField]
        float _fillsIn = 2.2f; // seconds to fill, once it is in deep

        readonly DrownedEngine _engine = new DrownedEngine();
        readonly IntoTheWater _entry = new IntoTheWater();
        Hull _hull;
        Rigidbody _body;
        VehicleController _vehicle;
        float _look;
        bool _near;

        /// <summary>Raised when it hits the water, with the speed in metres a second.</summary>
        public event Action<float> Splashed;

        /// <summary>The share of the hull that is under water, 0 to 1.</summary>
        public float Submerged { get; private set; }

        /// <summary>How full of water it is, 0 to 1.</summary>
        public float Flooded => _hull.Flooded;

        public void Configure(Vector3 size, Vector3 middle, Vector3 intake, float fillsIn)
        {
            _size = size;
            _middle = middle;
            _intake = intake;
            _fillsIn = fillsIn;
        }

        void Awake()
        {
            _hull = new Hull(_size.ToRule(), _middle.ToRule(), _fillsIn);
            _body = GetComponent<Rigidbody>();
            _vehicle = GetComponent<VehicleController>();
        }

        void OnEnable() => _vehicle.Repositioned += LookAtOnce;

        void OnDisable() => _vehicle.Repositioned -= LookAtOnce;

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            _look -= dt;
            if (!_near && _look > 0f)
            {
                return;
            }

            _look = LooksEvery;
            _near = IsNear(out Water water);
            if (_near)
            {
                Float(water, dt);
                return;
            }

            Pass(0f, false, LooksEvery);
            _entry.IsOut(LooksEvery);
        }

        void LookAtOnce() => _look = 0f;

        bool IsNear(out Water water)
        {
            return WaterMap.Find(transform.position, out water)
                && !_body.isKinematic
                && water.Surface > transform.TransformPoint(_hull.Keel.ToEngine()).y - NearFrom;
        }

        void Float(Water water, float dt)
        {
            float under = 0f;
            for (int part = 0; part < Hull.Parts; part++)
            {
                under += Push(part, water, dt) / Hull.Parts;
            }

            Pass(under, transform.TransformPoint(_intake).y < water.Surface, dt);
            Show(water, dt);
        }

        // Time passes, in the water or out of it: it fills or runs dry, the engine drowns or recovers.
        void Pass(float submerged, bool gulps, float dt)
        {
            Submerged = submerged;
            _hull.Fill(submerged, dt);
            _engine.Step(gulps, dt);
            _vehicle.Drowned = _engine.Drowned;
        }

        // Returns how much of the part is under.
        float Push(int part, Water water, float dt)
        {
            Vector3 at = transform.TransformPoint(_hull.Part(part).ToEngine());
            float under = _hull.Under(water.Surface - at.y);
            if (under <= 0f)
            {
                return 0f;
            }

            _body.AddForceAtPosition(Vector3.up * _hull.Lift(under, -Physics.gravity.y), at);
            Vector3 speed = transform.InverseTransformDirection(_body.GetPointVelocity(at) - water.Flow);
            _body.AddForceAtPosition(transform.TransformDirection(_hull.Drag(speed.ToRule(), under, _body.mass, dt).ToEngine()), at);
            return under;
        }

        void Show(Water water, float dt)
        {
            Vector3 against = _body.linearVelocity - water.Flow;
            if (_entry.GoesIn(Submerged, against.magnitude, dt, out bool splashes))
            {
                if (splashes)
                {
                    Splash(water, against.magnitude);
                }

                return;
            }

            if (Submerged is <= 0.02f or >= 0.9f)
            {
                return;
            }

            var middle = new Vector3(transform.position.x, water.Surface, transform.position.z);
            WaterEffects.Wake(middle, against, transform.right * (_size.x * 0.5f), dt);
        }

        // Where it goes in: at its nose, or at its tail if it rolls in backwards.
        void Splash(Water water, float speed)
        {
            float ahead = Mathf.Sign(transform.InverseTransformDirection(_body.linearVelocity).z);
            Vector3 front = transform.TransformPoint(new Vector3(0f, 0f, _size.z * 0.4f * ahead));
            front.y = water.Surface;
            WaterEffects.Splash(front, Mathf.Clamp01(speed / 9f));
            EffectSounds.Play(IntoTheWater.IsBig(speed) ? "Splash_Big" : "Splash_Small", front, IntoTheWater.Loudness(speed), 9f);
            Splashed?.Invoke(speed);
        }
    }
}
