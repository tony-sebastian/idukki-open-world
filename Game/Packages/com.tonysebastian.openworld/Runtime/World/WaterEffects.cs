using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>Spray and foam: a splash where something hits the water, the wake of something that moves in it, bubbles under it.</summary>
    public sealed partial class WaterEffects : MonoBehaviour
    {
        [SerializeField]
        ParticleSystem _spray;

        [SerializeField]
        ParticleSystem _foam;

        [SerializeField]
        ParticleSystem _bubbles;

        [AutoStaticsCleanup]
        static WaterEffects _one;
        float _wake;

        /// <summary>Something presses on the water there, this hard (0 to 1): the rings on it are drawn by Rendering.</summary>
        [AutoStaticsCleanup]
        public static event System.Action<Vector3, float> Stirred;

        public void Configure(ParticleSystem spray, ParticleSystem foam, ParticleSystem bubbles)
        {
            _spray = spray;
            _foam = foam;
            _bubbles = bubbles;
        }

        void Awake() => _one = this;

        /// <summary>For tests: how many drops and patches of foam are out.</summary>
        public static int Alive => _one ? _one._spray.particleCount + _one._foam.particleCount : 0;

        /// <summary>Something hits the water. Strength 0 (a step) to 1 (a jeep at speed).</summary>
        public static void Drop(Vector3 at)
        {
            if (!_one)
            {
                return;
            }

            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < 3; i++)
            {
                p.position = at + Vector3.up * 0.01f;
                p.velocity = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(0.7f, 1.4f), Random.Range(-0.5f, 0.5f));
                p.startSize = Random.Range(0.012f, 0.03f);
                p.startLifetime = 0.22f;
                _one._spray.Emit(p, 1);
            }
        }

        public static void Splash(Vector3 at, float strength)
        {
            if (!_one)
            {
                return;
            }

            var p = new ParticleSystem.EmitParams();
            Stirred?.Invoke(at, strength);
            int drops = Mathf.RoundToInt(Mathf.Lerp(8f, 90f, strength));
            for (int i = 0; i < drops; i++)
            {
                float a = Random.value * Mathf.PI * 2f;
                float r = Mathf.Sqrt(Random.value);
                var side = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                p.position = at + side * (r * Mathf.Lerp(0.15f, 1.1f, strength));
                p.velocity =
                    side * (r * Mathf.Lerp(0.8f, 3.2f, strength))
                    + Vector3.up * (Mathf.Lerp(1.2f, 6.5f, strength) * Random.Range(0.35f, 1f));
                p.startSize = Random.Range(0.10f, 0.34f) * Mathf.Lerp(0.8f, 2.4f, strength);
                p.startLifetime = Random.Range(0.5f, 1.2f);
                _one._spray.Emit(p, 1);
            }
            for (int i = 0; i < 3 + drops / 9; i++)
            {
                Foam(
                    at + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)) * Mathf.Lerp(0.2f, 1.4f, strength),
                    Vector3.zero,
                    Mathf.Lerp(0.6f, 2.6f, strength)
                );
            }
        }

        /// <summary>Something moves through the surface.</summary>
        public static void Wake(Vector3 at, Vector3 velocity, Vector3 side, float dt)
        {
            if (!_one)
            {
                return;
            }

            velocity.y = 0f;
            float speed = velocity.magnitude;
            if (speed > 0.15f)
            {
                Stirred?.Invoke(at, Mathf.Clamp01(speed / 14f));
            }

            if (speed < 0.5f)
            {
                return;
            }

            _one._wake += dt * Mathf.Min(speed, 6f) * 5f;
            while (_one._wake > 1f)
            {
                _one._wake -= 1f;
                float s = Random.value < 0.5f ? -1f : 1f;
                Foam(at + side * (s * Random.Range(0.7f, 1.05f)), side.normalized * (s * speed * 0.12f), 0.5f + speed * 0.12f);
                if (speed > 2.5f)
                {
                    var p = new ParticleSystem.EmitParams
                    {
                        position = at + side * s,
                        velocity = side.normalized * (s * speed * 0.35f) + Vector3.up * Random.Range(0.5f, 1f) * speed * 0.45f,
                        startSize = Random.Range(0.12f, 0.4f),
                        startLifetime = Random.Range(0.35f, 0.8f),
                    };
                    _one._spray.Emit(p, 1);
                }
            }
        }

        public static void Bubbles(Vector3 at, int count)
        {
            if (!_one)
            {
                return;
            }

            var p = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                p.position = at + Random.insideUnitSphere * 0.12f;
                p.velocity = Vector3.up * Random.Range(0.35f, 0.8f) + Random.insideUnitSphere * 0.15f;
                p.startSize = Random.Range(0.008f, 0.035f);
                p.startLifetime = Random.Range(0.8f, 2.2f);
                _one._bubbles.Emit(p, 1);
            }
        }

        static void Foam(Vector3 at, Vector3 drift, float size)
        {
            if (WaterMap.Find(at, out Water w))
            {
                at.y = w.Surface + 0.03f;
                drift += w.Flow;
            }
            var p = new ParticleSystem.EmitParams
            {
                position = at,
                velocity = drift,
                startSize = size * Random.Range(0.7f, 1.3f),
                startLifetime = Random.Range(1.4f, 3f),
                rotation3D = new Vector3(0f, 0f, Random.value * 360f),
            };
            _one._foam.Emit(p, 1);
        }
    }
}
