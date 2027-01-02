using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>Sparks where the vehicle slides along another one (<see cref="Scrape"/>).</summary>
    public sealed class Sparks : MonoBehaviour
    {
        [SerializeField]
        ParticleSystem _spray;
        ParticleSystem _mine;
        Rigidbody _body;
        float _owed;

        public void Configure(ParticleSystem spray) => _spray = spray;

        void Awake() => _body = GetComponent<Rigidbody>();

        void OnCollisionStay(Collision hit)
        {
            if (!hit.rigidbody || hit.contactCount == 0)
            {
                return;
            }

            ContactPoint at = hit.GetContact(0);
            Vector3 along = Vector3.ProjectOnPlane(_body.GetPointVelocity(at.point) - hit.rigidbody.GetPointVelocity(at.point), at.normal);
            float press = hit.impulse.magnitude / (Time.fixedDeltaTime * _body.mass);
            _owed += Scrape.SparksASecond(along.magnitude, press) * Time.fixedDeltaTime;
            for (; _owed >= 1f; _owed -= 1f)
            {
                Fly(at.point, along, at.normal);
            }
        }

        void Fly(Vector3 from, Vector3 along, Vector3 off)
        {
            if (!_mine)
            {
                _mine = Instantiate(_spray, transform);
            }

            _mine.Emit(
                new ParticleSystem.EmitParams
                {
                    position = from,
                    velocity = along * Random.Range(0.3f, 0.8f) + (off + Random.insideUnitSphere) * Random.Range(0.5f, 1.8f),
                    startLifetime = Random.Range(0.15f, 0.45f),
                    startSize = Random.Range(0.012f, 0.03f),
                },
                1
            );
        }
    }
}
