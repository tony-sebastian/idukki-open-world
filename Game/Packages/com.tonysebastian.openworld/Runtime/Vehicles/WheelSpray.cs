using OpenWorld.World;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>What flies off the wheels on bare ground: clods from mud, dust from dry earth, more the faster and the more they spin.</summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class WheelSpray : MonoBehaviour
    {
        [SerializeField]
        ParticleSystem _mud;

        [SerializeField]
        ParticleSystem _dust;
        VehicleController _vehicle;
        WheelCollider[] _wheels;
        Rigidbody _body;
        float[] _owed;

        public void Configure(ParticleSystem mud, ParticleSystem dust)
        {
            _mud = mud;
            _dust = dust;
        }

        void Awake()
        {
            _vehicle = GetComponent<VehicleController>();
            _wheels = GetComponentsInChildren<WheelCollider>();
            _body = GetComponent<Rigidbody>();
            _owed = new float[_wheels.Length];
            if (_mud)
            {
                _mud = Instantiate(_mud, transform);
                _dust = Instantiate(_dust, transform);
            }
        }

        void Update()
        {
            if (!_mud || !_vehicle.Occupied || Time.deltaTime <= 0f)
            {
                return;
            }

            float speed = _body.linearVelocity.magnitude;
            for (int i = 0; i < _wheels.Length; i++)
            {
                if (!_wheels[i].GetGroundHit(out WheelHit hit))
                {
                    continue;
                }

                float wet;
                float spin = Mathf.Abs(hit.forwardSlip);
                if (hit.collider.TryGetComponent(out TrailSurface trail))
                {
                    trail.At(hit.point, out _, out _, out wet);
                }
                else if (hit.collider is TerrainCollider)
                {
                    wet = 0.25f;
                }
                else
                {
                    continue;
                }

                float rate = (speed * 1.6f + spin * 40f) * (speed > 1.5f || spin > 0.25f ? 1f : 0f);
                _owed[i] += rate * Time.deltaTime;
                Vector3 back = -transform.forward * Mathf.Sign(Vector3.Dot(_body.linearVelocity, transform.forward) + 0.1f);
                while (_owed[i] > 1f)
                {
                    _owed[i] -= 1f;
                    bool mud = Random.value < wet;
                    var p = new ParticleSystem.EmitParams { position = hit.point + Random.insideUnitSphere * 0.10f + Vector3.up * 0.05f };
                    if (mud)
                    {
                        p.velocity =
                            back * Random.Range(0.3f, 0.9f) * (1f + speed * 0.4f + spin * 4f)
                            + Vector3.up * Random.Range(0.8f, 2.6f) * (0.6f + spin + speed * 0.12f)
                            + transform.right * Random.Range(-0.8f, 0.8f);
                        p.startSize = Random.Range(0.05f, 0.20f);
                        p.startLifetime = Random.Range(0.5f, 1.1f);
                        _mud.Emit(p, 1);
                    }
                    else if (Random.value < 0.35f)
                    {
                        p.velocity = back * 0.5f + Vector3.up * Random.Range(0.2f, 0.7f) + Random.insideUnitSphere * 0.4f;
                        p.startSize = Random.Range(0.5f, 1.3f);
                        p.startLifetime = Random.Range(1f, 2.4f);
                        _dust.Emit(p, 1);
                    }
                }
            }
        }
    }
}
