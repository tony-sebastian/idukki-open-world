using System;
using System.Collections.Generic;
using OpenWorld.Core;
using OpenWorld.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The roads of the world as they are driven (Rules/World/RoadNet), read from the file the importer made from the same roads the tarmac is made
    /// from.</summary>
    public sealed partial class RoadGraph : MonoBehaviour
    {
        [SerializeField]
        TextAsset _file; // see Pack

        RoadNet _net;

        [AutoStaticsCleanup]
        public static RoadGraph Instance { get; private set; }

        public int Count => _net?.Count ?? 0;

        public Vector3 Point(int i) => _net.Point(i).ToEngine();

        public float HalfWidth(int i) => _net.HalfWidth(i);

        public void Configure(TextAsset file) => _file = file;

        public static byte[] Pack(Vector3[] points, float[] half, int[] road, int[] links) =>
            RoadNet.Pack(Array.ConvertAll(points, p => p.ToRule()), half, road, links);

        /// <summary>Reads the roads if they have not been yet (the game does it when the scene starts).</summary>
        public void Read()
        {
            if (_file)
            {
                _net ??= RoadNet.Unpack(_file.bytes);
            }
        }

        /// <summary>All points of roads within so many metres of a place, on the map.</summary>
        public void Around(Vector3 at, float within, List<int> into)
        {
            into.Clear();
            _net?.Around(at.ToRule(), within, into);
        }

        /// <summary>The points one can go on to from a point.</summary>
        public void Next(int i, List<int> into) => _net.Next(i, into);

        /// <summary>Where somebody driving in a direction through a point goes on to; -1 where the road ends.</summary>
        public int GoOn(Vector3 way, int from, int at, System.Random chance, List<int> scratch) =>
            _net.GoOn(way.ToRule(), from, at, chance, scratch);

        /// <summary>Whether two points lie on one road.</summary>
        public bool SameRoad(int a, int b) => _net.SameRoad(a, b);

        void Awake()
        {
            Instance = this;
            Read();
        }

        void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
