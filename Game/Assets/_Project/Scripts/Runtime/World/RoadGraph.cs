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
        [SerializeField] Vector3[] _points = new Vector3[0];
        [SerializeField] float[] _half = new float[0];      // half the road's width at each point
        [SerializeField] int[] _road = new int[0];          // which road each point belongs to: neighbours in the list on the same road lead on to each other
        [SerializeField] int[] _links = new int[0];         // pairs of points of different roads that meet at a junction

        Dictionary<int, List<int>> _across;

        public static RoadGraph Instance { get; private set; }
        public int Count => _points.Length;
        public Vector3 Point(int i) => _points[i];
        public float HalfWidth(int i) => _half[i];

        public void Configure(Vector3[] points, float[] half, int[] road, int[] links) { _points = points; _half = half; _road = road; _links = links; }

        void Awake() => Instance = this;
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
