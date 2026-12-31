using System.Collections.Generic;
using Idukki.Rules.Water;
using Idukki.World;
using UnityEngine;

namespace Idukki.Animals
{
    /// <summary>
    /// Schools of fish in the deeper water near the player: reservoirs and the pools of rivers. Each fish keeps its place in the school, loosely, stays off the bed and
    /// under the surface, and flees from a swimmer or a crocodile. They exist only near him; none is a game object, all are drawn in one call.
    /// </summary>
    public sealed class FishSchools : MonoBehaviour
    {
        const int Schools = 5, Largest = 18; const float Near = 9f, Far = 42f, Shallowest = 1.1f;

        [SerializeField] Mesh _fish; [SerializeField] Material _skin;

        struct Fish { public Vector3 At, Velocity, Place; public float Size, Stroke, Bright, Bed; public Vector2 Asked; }
        sealed class School { public Fish[] All; public Vector3 Middle, Goal; public float Surface, Bed, Pace, Until, Fright; public int Kind; }

        readonly List<School> _schools = new List<School>(); readonly Matrix4x4[] _where = new Matrix4x4[Schools * Largest]; readonly Vector4[] _look = new Vector4[Schools * Largest]; MaterialPropertyBlock _block; float _wait; int _turn; static readonly int FishId = Shader.PropertyToID("_Fish");

        public static FishSchools Instance { get; private set; }
        /// <summary>Things fish flee from this frame: a swimmer, crocodiles.</summary>
        public static readonly List<Vector3> Feared = new List<Vector3>();
        public int Count { get { int n = 0; foreach (School s in _schools) n += s.All.Length; return n; } }

        public void Configure(Mesh fish, Material skin) { _fish = fish; _skin = skin; }
        void Awake() { Instance = this; _block = new MaterialPropertyBlock(); }

        /// <summary>For tests: every fish, with how far it is under the surface and over the bed.</summary>
        public IEnumerable<(Vector3 at, float under, float over, float speed)> Everyone() { foreach (School s in _schools) foreach (Fish f in s.All) yield return (f.At, s.Surface - f.At.y, f.At.y - Ground.Height(f.At, s.Bed), f.Velocity.magnitude); }

        static bool Deep(Vector3 at, out Water water, out float bed) { bed = 0f; if (!WaterMap.Find(at, out water)) return false; at.y = water.Surface; bed = Ground.Height(at, water.Surface); return water.Surface - bed > Shallowest && water.Flow.magnitude < 1.6f; }

        void Update()
        {
            Camera eye = Camera.main; if (!eye || !_fish) return; Vector3 here = eye.transform.position; float dt = Time.deltaTime; if (dt <= 0f) { Draw(); return; }
            for (int i = _schools.Count - 1; i >= 0; i--) if (Flat(_schools[i].Middle - here).magnitude > Far * 1.7f) _schools.RemoveAt(i);
            if ((_wait -= dt) <= 0f) { _wait = 0.35f; if (_schools.Count < Schools) Look(here); }
            foreach (School s in _schools) Swim(s, dt); Draw();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        void Look(Vector3 here)
        {
            float a = Random.value * Mathf.PI * 2f, r = Random.Range(Near, Far); Vector3 at = here + new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r); if (!Deep(at, out Water water, out float bed)) return;
            var s = new School { Middle = new Vector3(at.x, Mathf.Lerp(bed, water.Surface, Random.Range(0.35f, 0.75f)), at.z), Surface = water.Surface, Bed = bed, Kind = Random.value < 0.6f ? 0 : 1, Pace = Random.Range(0.25f, 0.8f), All = new Fish[Random.Range(8, Largest + 1)] }; s.Goal = s.Middle; float size = s.Kind == 0 ? Random.Range(0.26f, 0.75f) : Random.Range(0.16f, 0.32f);
            for (int i = 0; i < s.All.Length; i++) { Vector3 place = Random.insideUnitSphere * (0.6f + size * 2.4f); place.y *= 0.4f; s.All[i] = new Fish { Place = place, At = Under(s, s.Middle, bed), Asked = new Vector2(at.x, at.z), Velocity = Random.insideUnitSphere * 0.2f, Size = size * Random.Range(0.8f, 1.2f), Stroke = Random.value * 6f, Bright = Random.Range(0.75f, 1.1f), Bed = bed }; } _schools.Add(s);
        }

        static Vector3 Under(School s, Vector3 p, float bed) { p.y = FishDepth.Kept(p.y, bed, s.Surface); return p; }

        void Swim(School s, float dt)
        {
            s.Until -= dt; s.Fright = Mathf.Max(0f, s.Fright - dt * 0.5f);
            if (s.Until <= 0f || (s.Goal - s.Middle).sqrMagnitude < 1f)
            {
                s.Until = Random.Range(4f, 10f); for (int k = 0; k < 5; k++) { Vector3 to = s.Middle + new Vector3(Random.Range(-9f, 9f), 0f, Random.Range(-9f, 9f)); if (!Deep(to, out Water w, out float bed)) continue; to.y = Mathf.Lerp(bed + 0.3f, w.Surface - 0.4f, Random.Range(0.3f, 0.8f)); s.Goal = to; break; }
            }
            Vector3 step = Vector3.MoveTowards(s.Middle, s.Goal, s.Pace * (1f + 3f * s.Fright) * dt); if (Deep(step, out Water water, out float under)) { s.Middle = step; s.Surface = water.Surface; s.Bed = under; } else s.Goal = s.Middle; Vector3 way = (s.Goal - s.Middle).normalized;
            _turn++;
            for (int i = 0; i < s.All.Length; i++)
            {
                ref Fish f = ref s.All[i]; Vector3 place = s.Middle + Quaternion.LookRotation(way == Vector3.zero ? Vector3.forward : way) * f.Place + new Vector3(Mathf.Sin(Time.time * 0.37f + i), 0.4f * Mathf.Sin(Time.time * 0.53f + i * 2f), Mathf.Cos(Time.time * 0.41f + i * 1.7f)) * 0.35f;
                Vector3 want = Vector3.ClampMagnitude(place - f.At, 1f) * (0.45f + s.Pace); float most = 1.1f;
                foreach (Vector3 danger in Feared) { Vector3 off = f.At - danger; float d = off.magnitude; if (d > 3.6f) continue; off.y *= 0.3f; want += off.normalized * (Mathf.InverseLerp(3.6f, 0.8f, d) * 5f); most = 3.4f; s.Fright = 1f; }
                f.Velocity = Vector3.MoveTowards(f.Velocity, Vector3.ClampMagnitude(want, most), (most > 2f ? 14f : 1.6f) * dt); Vector3 next = f.At + f.Velocity * dt; float bed = f.Bed; if (FishDepth.LooksAgain(next.x - f.Asked.x, next.z - f.Asked.y)) { bed = Ground.Height(next, s.Bed); f.Asked = new Vector2(next.x, next.z); } if (FishDepth.TooShallow(bed, s.Surface)) { next = f.At; f.Asked = new Vector2(float.MaxValue, 0f); } else f.Bed = bed; if (FishDepth.Turns(next.y, bed, s.Surface)) { f.Velocity = Vector3.Lerp(f.Velocity, (s.Middle - f.At).normalized, 0.2f); } f.At = Under(s, next, f.Bed); f.Stroke += dt * (4f + 13f * Mathf.Min(1.6f, f.Velocity.magnitude / Mathf.Max(0.2f, f.Size * 2f)));
            }
        }

        void Draw()
        {
            int n = 0; foreach (School s in _schools) foreach (Fish f in s.All) { Vector3 v = f.Velocity; v.y *= 0.6f; Quaternion turn = v.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(v) : Quaternion.identity; _where[n] = Matrix4x4.TRS(f.At, turn, Vector3.one * f.Size); _look[n++] = new Vector4(s.Kind, f.Stroke, Mathf.Clamp(0.45f + v.magnitude * 0.6f, 0.4f, 1.4f), f.Bright); }
            if (n == 0) return; _block.SetVectorArray(FishId, _look); Graphics.RenderMeshInstanced(new RenderParams(_skin) { matProps = _block, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows = false, worldBounds = new Bounds(transform.position, Vector3.one * 1e5f) }, _fish, 0, _where, n);
        }
    }
}
