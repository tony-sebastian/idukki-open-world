using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Animals
{
    /// <summary>
    /// Schools of fish in the deeper water near the player: reservoirs and the pools of rivers (<see cref="FishSchool"/>). They exist only near him; none is
    /// a game object, all are drawn in one call.
    /// </summary>
    public sealed partial class FishSchools : MonoBehaviour
    {
        /// <summary>Things fish flee from this frame: a swimmer, crocodiles.</summary>
        [AutoStaticsCleanup]
        public static readonly List<Vector3> Feared = new List<Vector3>();

        const int Schools = 5;
        const int Largest = 18;
        const float Near = 9f;
        const float Far = 42f;
        const float GoneBeyond = Far * 1.7f;
        const float LooksEvery = 0.35f;

        static readonly int FishId = Shader.PropertyToID("_Fish");

        [SerializeField]
        Mesh _fish;

        [SerializeField]
        Material _skin;

        readonly List<FishSchool> _schools = new List<FishSchool>();
        readonly Matrix4x4[] _where = new Matrix4x4[Schools * Largest];
        readonly Vector4[] _look = new Vector4[Schools * Largest];
        MaterialPropertyBlock _block;
        float _wait;

        [AutoStaticsCleanup]
        public static FishSchools Instance { get; private set; }

        public int Count
        {
            get
            {
                int n = 0;
                foreach (FishSchool s in _schools)
                {
                    n += s.All.Count;
                }

                return n;
            }
        }

        public void Configure(Mesh fish, Material skin)
        {
            _fish = fish;
            _skin = skin;
        }

        /// <summary>For tests: every fish, with how far it is under the surface and over the bed.</summary>
        public IEnumerable<(Vector3 at, float under, float over, float speed)> Everyone()
        {
            foreach (FishSchool s in _schools)
            {
                foreach (FishSchool.Fish f in s.All)
                {
                    yield return (f.At, s.Surface - f.At.y, s.Over(f), f.Velocity.magnitude);
                }
            }
        }

        void Awake()
        {
            Instance = this;
            _block = new MaterialPropertyBlock();
        }

        void Update()
        {
            Camera eye = Camera.main;
            if (!eye || !_fish)
            {
                return;
            }

            if (Time.deltaTime > 0f)
            {
                Live(eye.transform.position, Time.deltaTime);
            }

            Draw();
        }

        void Live(Vector3 here, float dt)
        {
            for (int i = _schools.Count - 1; i >= 0; i--)
            {
                Vector3 away = _schools[i].Middle - here;
                if (new Vector2(away.x, away.z).magnitude > GoneBeyond)
                {
                    _schools.RemoveAt(i);
                }
            }

            _wait -= dt;
            if (_wait <= 0f)
            {
                _wait = LooksEvery;
                if (_schools.Count < Schools)
                {
                    Look(here);
                }
            }

            foreach (FishSchool s in _schools)
            {
                s.Swim(Feared, dt);
            }
        }

        void Look(Vector3 here)
        {
            float a = Random.value * Mathf.PI * 2f;
            FishSchool found = FishSchool.At(here + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * Random.Range(Near, Far), Largest);
            if (found != null)
            {
                _schools.Add(found);
            }
        }

        void Draw()
        {
            int n = 0;
            foreach (FishSchool s in _schools)
            {
                for (int i = 0; i < s.All.Count; i++)
                {
                    Place(s.All[i], s.Kind, n++);
                }
            }

            if (n == 0)
            {
                return;
            }

            _block.SetVectorArray(FishId, _look);
            var how = new RenderParams(_skin)
            {
                matProps = _block,
                shadowCastingMode = ShadowCastingMode.Off,
                receiveShadows = false,
                worldBounds = new Bounds(transform.position, Vector3.one * 1e5f),
            };
            Graphics.RenderMeshInstanced(how, _fish, 0, _where, n);
        }

        void Place(FishSchool.Fish f, int kind, int n)
        {
            Vector3 way = f.Velocity;
            way.y *= 0.6f;
            Quaternion turn = way.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(way) : Quaternion.identity;
            _where[n] = Matrix4x4.TRS(f.At, turn, Vector3.one * f.Size);
            _look[n] = new Vector4(kind, f.Stroke, Mathf.Clamp(0.45f + way.magnitude * 0.6f, 0.4f, 1.4f), f.Bright);
        }
    }
}
