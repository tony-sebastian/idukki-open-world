using System.Collections.Generic;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>
    /// The roads as something that can be driven: a point every two metres on every road wide enough for a vehicle, and which points lead
    /// on to which, junctions included. Made by the importer from the same roads the tarmac is made from.
    /// </summary>
    public sealed class RoadGraph : MonoBehaviour
    {
        const float Cell = 64f;
        [SerializeField] TextAsset _file;                   // see Pack

        Vector3[] _points = new Vector3[0]; float[] _half = new float[0]; int[] _road = new int[0], _links = new int[0];        // half the road's width at each point; which road it belongs to; pairs of points of different roads that meet
        readonly Dictionary<(int, int), List<int>> _grid = new Dictionary<(int, int), List<int>>();

        Dictionary<int, List<int>> _across;

        public static RoadGraph Instance { get; private set; }
        public int Count => _points.Length;
        public Vector3 Point(int i) => _points[i];
        public float HalfWidth(int i) => _half[i];

        public void Configure(TextAsset file) => _file = file;

        /// <summary>The roads as bytes: hundreds of thousands of points are far smaller and quicker to load so than in a scene.</summary>
        public static byte[] Pack(Vector3[] points, float[] half, int[] road, int[] links)
        {
            var stream = new System.IO.MemoryStream(); using var w = new System.IO.BinaryWriter(stream); w.Write(points.Length); w.Write(links.Length);
            for (int i = 0; i < points.Length; i++) { w.Write(points[i].x); w.Write(points[i].y); w.Write(points[i].z); w.Write(half[i]); w.Write(road[i]); }
            foreach (int l in links) w.Write(l); w.Flush(); return stream.ToArray();
        }

        void Awake() { Instance = this; Read(); }

        /// <summary>Reads the roads if they have not been yet (the game does it when the scene starts).</summary>
        public void Read()
        {
            if (!_file || _points.Length > 0) return; using var r = new System.IO.BinaryReader(new System.IO.MemoryStream(_file.bytes)); int n = r.ReadInt32(), l = r.ReadInt32(); _points = new Vector3[n]; _half = new float[n]; _road = new int[n]; _links = new int[l];
            for (int i = 0; i < n; i++) { _points[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); _half[i] = r.ReadSingle(); _road[i] = r.ReadInt32(); var k = Key(_points[i]); if (!_grid.TryGetValue(k, out var list)) _grid[k] = list = new List<int>(); list.Add(i); }
            for (int i = 0; i < l; i++) _links[i] = r.ReadInt32();
        }

        static (int, int) Key(Vector3 p) => (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));

        /// <summary>All points of roads within so many metres of a place, on the map.</summary>
        public void Around(Vector3 at, float within, List<int> into)
        {
            into.Clear(); (int x0, int z0) = Key(at - new Vector3(within, 0f, within)); (int x1, int z1) = Key(at + new Vector3(within, 0f, within));
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (_grid.TryGetValue((x, z), out var here)) foreach (int i in here) { Vector3 d = _points[i] - at; if (d.x * d.x + d.z * d.z <= within * within) into.Add(i); }
        }

        void OnDestroy() { if (Instance == this) Instance = null; }

        /// <summary>The points one can go on to from a point.</summary>
        public void Next(int i, List<int> into)
        {
            into.Clear(); if (i > 0 && _road[i - 1] == _road[i]) into.Add(i - 1); if (i + 1 < _points.Length && _road[i + 1] == _road[i]) into.Add(i + 1);
            if (_across == null)
            {
                _across = new Dictionary<int, List<int>>();
                void Add(int a, int b) { if (!_across.TryGetValue(a, out List<int> list)) _across[a] = list = new List<int>(); list.Add(b); }
                for (int k = 0; k + 1 < _links.Length; k += 2) { Add(_links[k], _links[k + 1]); Add(_links[k + 1], _links[k]); }
            }
            if (_across.TryGetValue(i, out List<int> others)) into.AddRange(others);
        }

        /// <summary>
        /// Where somebody driving in a direction through a point goes on to: usually straight ahead, sometimes another way at a junction, never
        /// sharply back. -1 where the road ends.
        /// </summary>
        public int GoOn(Vector3 way, int from, int at, System.Random chance, List<int> scratch)
        {
            Next(at, scratch); way.y = 0f; int chosen = -1, ways = 0;
            foreach (int to in scratch)
            {
                if (to == from) continue; Vector3 on = _points[to] - _points[at]; on.y = 0f;
                if (on.sqrMagnitude > 0.25f && Vector3.Angle(way, on) > 80f) continue;                  // a point of another road on the same spot has no direction of its own
                if (chance.Next(++ways) == 0) chosen = to;
            }
            return chosen;
        }

        /// <summary>Whether two points are the same junction seen from two roads.</summary>
        public bool SameRoad(int a, int b) => _road[a] == _road[b];
    }
}
