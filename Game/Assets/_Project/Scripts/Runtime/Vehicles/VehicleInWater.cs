using System;
using Idukki.Audio;
using Idukki.World;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// What water does to a vehicle. It is lifted by the water its body pushes aside (Archimedes), eight points of its hull each for themselves, so it tips and
    /// settles as it should; it is slowed by the square of its speed against the water, so a current carries it off; it fills through its doors and floor and
    /// sinks; and once water reaches the engine's air intake the engine drowns and will not start again until it has stood dry for a while.
    /// </summary>
    [RequireComponent(typeof(VehicleController), typeof(Rigidbody))]
    public sealed class VehicleInWater : MonoBehaviour
    {
        const float Density = 1000f, DrownsAfter = 0.35f, DriesFor = 4f, Solid = 0.24f;        // Solid: steel, tyres and tank push aside this many cubic metres even when it is full of water
        static readonly Vector2[] Corners = { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) };

        [SerializeField] Vector3 _size = new Vector3(1.5f, 0.85f, 3.5f);           // the tub that holds air: width, height, length
        [SerializeField] Vector3 _middle = new Vector3(0f, -0.05f, 0f);            // its middle, from the vehicle's own
        [SerializeField] Vector3 _intake = new Vector3(0f, 0.45f, 1.3f);           // where the engine breathes
        [SerializeField] float _fillsIn = 14f;                                     // seconds to fill, wholly under

        Rigidbody _body; VehicleController _vehicle; float _look, _wetFor, _dryFor, _splashed; bool _near;

        /// <summary>The share of the hull that is under water, 0 to 1.</summary>
        public float Submerged { get; private set; }
        /// <summary>How full of water it is, 0 to 1.</summary>
        public float Flooded { get; private set; }
        /// <summary>Raised when it hits the water, with the speed in metres a second.</summary>
        public event Action<float> Splashed;

        public void Configure(Vector3 size, Vector3 middle, Vector3 intake, float fillsIn) { _size = size; _middle = middle; _intake = intake; _fillsIn = fillsIn; }

        void Awake() { _body = GetComponent<Rigidbody>(); _vehicle = GetComponent<VehicleController>(); }
        void OnEnable() { if (_vehicle) _vehicle.Repositioned += PickedUp; }
        void OnDisable() { if (_vehicle) _vehicle.Repositioned -= PickedUp; }
        void PickedUp() { _look = 0f; }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; _splashed -= dt;
            // Dry vehicles only look for water now and then.
            if (!_near) { if ((_look -= dt) > 0f) return; _look = 0.12f; }
            if (_body.isKinematic || !WaterMap.Find(transform.position, out Water water)) { _near = false; Dry(dt + 0.1f, 0f); return; }
            Vector3 keel = transform.TransformPoint(_middle - Vector3.up * _size.y * 0.5f); if (water.Surface < keel.y - 1.2f) { _near = false; Dry(dt + 0.1f, 0f); return; } _near = true;

            float before = Submerged, all = 0f, layer = _size.y * 0.5f, air = _size.x * _size.y * _size.z * (1f - Flooded) + Solid; float g = -Physics.gravity.y;
            for (int level = 0; level < 2; level++) foreach (Vector2 c in Corners)
            {
                Vector3 at = transform.TransformPoint(_middle + new Vector3(c.x * _size.x * 0.34f, (level - 0.5f) * layer, c.y * _size.z * 0.34f)); float under = Mathf.Clamp01((water.Surface - at.y) / layer + 0.5f); if (under <= 0f) continue; all += under / 8f;
                _body.AddForceAtPosition(Vector3.up * (Density * g * air / 8f * under), at);
                // Drag: broadside on far more than nose on. Never more than would stop this part of it against the water within a step or two.
                Vector3 v = _body.GetPointVelocity(at) - water.Flow, own = transform.InverseTransformDirection(v); var area = new Vector3(_size.y * _size.z * 1.1f, _size.x * _size.z * 1.2f, _size.x * _size.y * 0.75f);
                var drag = new Vector3(own.x * Mathf.Abs(own.x) * area.x, own.y * Mathf.Abs(own.y) * area.y, own.z * Mathf.Abs(own.z) * area.z) * (0.5f * Density) + own * (_body.mass * 0.35f); drag = Vector3.ClampMagnitude(drag * (under / 8f), _body.mass / 8f * v.magnitude / dt * 0.22f); _body.AddForceAtPosition(-transform.TransformDirection(drag), at);
            }
            Submerged = all; if (all > 0f) Flooded = Mathf.Min(1f, Flooded + dt / _fillsIn * Mathf.Clamp01((all - 0.15f) * 1.4f));
            if (before < 0.03f && all >= 0.03f || all > before + 0.10f) { float speed = (_body.linearVelocity - water.Flow).magnitude; if (_splashed <= 0f && speed > 1.2f) { _splashed = 0.7f; Vector3 front = transform.TransformPoint(new Vector3(0f, 0f, _size.z * 0.4f * Mathf.Sign(transform.InverseTransformDirection(_body.linearVelocity).z))); front.y = water.Surface; WaterEffects.Splash(front, Mathf.Clamp01(speed / 9f)); EffectSounds.Play(speed > 4f ? "Splash_Big" : "Splash_Small", front, Mathf.Clamp01(0.3f + speed / 10f), 9f); Splashed?.Invoke(speed); } }
            else if (all > 0.02f && all < 0.9f) WaterEffects.Wake(new Vector3(transform.position.x, water.Surface, transform.position.z), _body.linearVelocity - water.Flow, transform.right * _size.x * 0.5f, dt);

            bool gulps = transform.TransformPoint(_intake).y < water.Surface; if (gulps) { _wetFor += dt; _dryFor = 0f; if (_wetFor > DrownsAfter) _vehicle.Drowned = true; } else { _wetFor = 0f; Dry(dt, all); }
        }

        // Out of the water it runs dry again: first the tub, then the engine.
        void Dry(float dt, float submerged) { Submerged = submerged; if (submerged < 0.05f) Flooded = Mathf.Max(0f, Flooded - dt / 5f); if (!_vehicle.Drowned) return; _dryFor += dt; if (_dryFor > DriesFor) { _vehicle.Drowned = false; _dryFor = 0f; } }
    }
}
