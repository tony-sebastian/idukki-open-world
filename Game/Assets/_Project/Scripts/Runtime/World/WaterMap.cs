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
        [SerializeField] Vector4[] _points = new Vector4[0];

        public static WaterMap Instance { get; private set; }
        public Vector4[] Points => _points;
        Dictionary<(int, int), List<int>> _grid;

        public void Configure(Vector4[] points) { _points = points; _grid = null; }

        void Awake() => Instance = this;
        void OnDestroy() { if (Instance == this) Instance = null; }

        static (int, int) Key(float x, float z) => (Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell));

        /// <summary>The height of the water's surface at a point on the map, if there is water there. The bed may still be above it: compare with the ground.</summary>
        public bool SurfaceAt(Vector3 at, out float height)
        {
            if (_grid == null)
            {
                _grid = new Dictionary<(int, int), List<int>>();
                for (int i = 0; i < _points.Length; i++) { var k = Key(_points[i].x, _points[i].z); if (!_grid.TryGetValue(k, out var l)) _grid[k] = l = new List<int>(); l.Add(i); }
            }
            height = 0f; float best = float.MaxValue; (int cx, int cz) = Key(at.x, at.z);
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                    if (_grid.TryGetValue((cx + dx, cz + dz), out var near))
                        foreach (int i in near)
                        {
                            Vector4 p = _points[i]; float d = (p.x - at.x) * (p.x - at.x) + (p.z - at.z) * (p.z - at.z);
                            if (d < p.w * p.w && d < best) { best = d; height = p.y; }
                        }
            return best < float.MaxValue;
        }
    }
}
