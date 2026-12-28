using System.Collections.Generic;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// Where the water is: a point on the middle of every river and stream every two metres, with the height of its surface and how wide it
    /// is. Anything that can get wet asks here (a person wading or swimming, a vehicle in a ford).
    /// </summary>
    public sealed class WaterMap : MonoBehaviour
    {
        const float Cell = 16f;

        /// <summary>x, surface height, z, half the width of the water.</summary>
        [SerializeField] Vector4[] _points = new Vector4[0]; [SerializeField] bool _lake;

        static readonly List<WaterMap> Loaded = new List<WaterMap>();
        /// <summary>The water that is loaded: the streams of each square near the player, and the lakes.</summary>
        public static IReadOnlyList<WaterMap> All => Loaded;
        /// <summary>In the scene.</summary>
        public Vector4[] Points { get { Place(); return _points; } }
        bool _placed;
        Dictionary<(int, int), List<int>> _grid;

        public void Configure(Vector4[] points, bool lake = false) { _points = points; _lake = lake; _grid = null; _placed = false; }

        void OnEnable() { Loaded.Add(this); Place(); }
        void OnDisable() => Loaded.Remove(this);

        // The points were written in the metres of the square; from here on they are where the square is.
        void Place() { if (_placed) return; _placed = true; Vector3 at = transform.position; for (int i = 0; i < _points.Length; i++) _points[i] += new Vector4(at.x, at.y, at.z, 0f); _grid = null; }

        /// <summary>The surface of the water at a place, whichever square it is in.</summary>
        public static bool Find(Vector3 at, out float height) { bool found = Find(at, out Water water); height = water.Surface; return found; }

        static (int, int) Key(float x, float z) => (Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));

        /// <summary>Every known point of the water within so many metres, with how steeply it falls there (metres per metre).</summary>
        public void Around(Vector3 at, float within, System.Action<Vector4, float> found)
        {
            Index(); int r = Mathf.CeilToInt(within / Cell); (int cx, int cz) = Key(at.x, at.z);
            for (int dx = -r; dx <= r; dx++)
                for (int dz = -r; dz <= r; dz++)
                    if (_grid.TryGetValue((cx + dx, cz + dz), out var near))
                        foreach (int i in near)
                        {
                            Vector4 p = _points[i]; float slope = 0f; int a = Mathf.Max(0, i - 2), b = Mathf.Min(_points.Length - 1, i + 2);
                            float run = new Vector2(_points[b].x - _points[a].x, _points[b].z - _points[a].z).magnitude; if (run is > 1f and < 14f) slope = Mathf.Abs(_points[b].y - _points[a].y) / run; found(p, slope);
                        }
        }

        void Index()
        {
            if (_grid != null) return; _grid = new Dictionary<(int, int), List<int>>();
            for (int i = 0; i < _points.Length; i++) { var k = Key(_points[i].x, _points[i].z); if (!_grid.TryGetValue(k, out var l)) _grid[k] = l = new List<int>(); l.Add(i); }
        }

        /// <summary>The height of the water's surface at a point on the map, if there is water there. The bed may still be above it: compare with the ground.</summary>
        public bool SurfaceAt(Vector3 at, out float height) { bool found = At(at, out Water water); height = water.Surface; return found; }

        /// <summary>The water at a place, whichever square it is in.</summary>
        public static bool Find(Vector3 at, out Water water) { foreach (WaterMap m in Loaded) if (m.At(at, out water)) return true; water = default; return false; }

        bool At(Vector3 at, out Water water)
        {
            Index(); water = default; float best = float.MaxValue; int nearest = -1; (int cx, int cz) = Key(at.x, at.z);
            for (int dx = -2; dx <= 2; dx++)
                for (int dz = -2; dz <= 2; dz++)
                    if (_grid.TryGetValue((cx + dx, cz + dz), out var near))
                        foreach (int i in near) { Vector4 p = _points[i]; float d = (p.x - at.x) * (p.x - at.x) + (p.z - at.z) * (p.z - at.z); if (d < p.w * p.w && d < best) { best = d; nearest = i; } }
            if (nearest < 0) return false;
            // Between two points the surface is the line that joins them, and the water runs along it, downhill.
            Vector4 a = _points[nearest]; float height = a.y; Vector3 run = Vector3.zero; float fall = 0f;
            foreach (int k in new[] { nearest - 1, nearest + 1 })
            {
                if (k < 0 || k >= _points.Length) continue; Vector4 b = _points[k]; var ab = new Vector2(b.x - a.x, b.z - a.z); float length = ab.magnitude; if (length < 0.05f || length > 5f) continue; float t = Vector2.Dot(new Vector2(at.x - a.x, at.z - a.z), ab) / (length * length); if (t > 0f) height = Mathf.Lerp(a.y, b.y, Mathf.Clamp01(t));
                run += (k > nearest ? 1f : -1f) * new Vector3(ab.x, 0f, ab.y) / length; fall = Mathf.Max(fall, Mathf.Abs(b.y - a.y) / length);
            }
            if (run.sqrMagnitude > 0.01f) { int from = Mathf.Max(0, nearest - 4), to = Mathf.Min(_points.Length - 1, nearest + 4); float far = new Vector2(_points[to].x - _points[from].x, _points[to].z - _points[from].z).magnitude; if (far is > 4f and < 22f) fall = Mathf.Abs(_points[from].y - _points[to].y) / far; run = run.normalized * Water.Speed(fall, a.w); run *= 1f - 0.75f * Mathf.Sqrt(best) / a.w; }        // slower towards the banks
            water = new Water(height, run, a.w, _lake); return true;
        }
    }
}
