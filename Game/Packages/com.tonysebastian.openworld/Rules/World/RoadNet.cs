using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace OpenWorld.Rules.World
{
    /// <summary>
    /// The roads as something that can be driven: a point every two metres on every road wide enough for a vehicle, and which points lead on
    /// to which, junctions included.
    /// </summary>
    public sealed class RoadNet
    {
        const float Cell = 64f;
        const float SharpBack = 80f;
        const float SamePlace = 0.25f;

        readonly Vector3[] _points;
        readonly float[] _half;
        readonly int[] _road;
        readonly Dictionary<(int, int), List<int>> _grid = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<int, List<int>> _across = new Dictionary<int, List<int>>();

        /// <param name="half">Half the road's width at each point.</param>
        /// <param name="road">Which road each point belongs to.</param>
        /// <param name="links">Pairs of points of different roads that meet.</param>
        public RoadNet(Vector3[] points, float[] half, int[] road, int[] links)
        {
            _points = points;
            _half = half;
            _road = road;
            for (int i = 0; i < points.Length; i++)
            {
                ListAt(_grid, SquareOf(points[i].X, points[i].Z)).Add(i);
            }

            for (int k = 0; k + 1 < links.Length; k += 2)
            {
                ListAt(_across, links[k]).Add(links[k + 1]);
                ListAt(_across, links[k + 1]).Add(links[k]);
            }
        }

        public int Count => _points.Length;

        public Vector3 Point(int i) => _points[i];

        public float HalfWidth(int i) => _half[i];

        /// <summary>Whether two points lie on one road.</summary>
        public bool SameRoad(int a, int b) => _road[a] == _road[b];

        /// <summary>The roads as bytes: hundreds of thousands of points are far smaller and quicker to load so than in a scene.</summary>
        public static byte[] Pack(Vector3[] points, float[] half, int[] road, int[] links)
        {
            var stream = new MemoryStream();
            using var bytes = new BinaryWriter(stream);
            bytes.Write(points.Length);
            bytes.Write(links.Length);
            for (int i = 0; i < points.Length; i++)
            {
                bytes.Write(points[i].X);
                bytes.Write(points[i].Y);
                bytes.Write(points[i].Z);
                bytes.Write(half[i]);
                bytes.Write(road[i]);
            }

            foreach (int link in links)
            {
                bytes.Write(link);
            }

            bytes.Flush();
            return stream.ToArray();
        }

        public static RoadNet Unpack(byte[] packed)
        {
            using var bytes = new BinaryReader(new MemoryStream(packed));
            int count = bytes.ReadInt32();
            var links = new int[bytes.ReadInt32()];
            var points = new Vector3[count];
            var half = new float[count];
            var road = new int[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = new Vector3(bytes.ReadSingle(), bytes.ReadSingle(), bytes.ReadSingle());
                half[i] = bytes.ReadSingle();
                road[i] = bytes.ReadInt32();
            }

            for (int i = 0; i < links.Length; i++)
            {
                links[i] = bytes.ReadInt32();
            }

            return new RoadNet(points, half, road, links);
        }

        /// <summary>All points of roads within so many metres of a place, on the map.</summary>
        public void Around(Vector3 at, float within, List<int> into)
        {
            into.Clear();
            (int x0, int z0) = SquareOf(at.X - within, at.Z - within);
            (int x1, int z1) = SquareOf(at.X + within, at.Z + within);
            for (int x = x0; x <= x1; x++)
            {
                for (int z = z0; z <= z1; z++)
                {
                    if (_grid.TryGetValue((x, z), out List<int> here))
                    {
                        Near(here, at, within, into);
                    }
                }
            }
        }

        /// <summary>The points one can go on to from a point.</summary>
        public void Next(int i, List<int> into)
        {
            into.Clear();
            if (i > 0 && SameRoad(i - 1, i))
            {
                into.Add(i - 1);
            }

            if (i + 1 < _points.Length && SameRoad(i + 1, i))
            {
                into.Add(i + 1);
            }

            if (_across.TryGetValue(i, out List<int> others))
            {
                into.AddRange(others);
            }
        }

        /// <summary>
        /// Where somebody driving in a direction through a point goes on to: usually straight ahead, sometimes another way at a junction, never
        /// sharply back. -1 where the road ends.
        /// </summary>
        public int GoOn(Vector3 way, int from, int at, Random chance, List<int> scratch)
        {
            Next(at, scratch);
            var ahead = new Vector2(way.X, way.Z);
            int chosen = -1;
            int ways = 0;
            foreach (int to in scratch)
            {
                if (to == from)
                {
                    continue;
                }

                var on = new Vector2(_points[to].X - _points[at].X, _points[to].Z - _points[at].Z);
                bool hasADirection = on.LengthSquared() > SamePlace; // a point of another road on the same spot has none of its own
                if (hasADirection && Between(ahead, on) > SharpBack)
                {
                    continue;
                }

                if (chance.Next(++ways) == 0)
                {
                    chosen = to;
                }
            }

            return chosen;
        }

        void Near(List<int> here, Vector3 at, float within, List<int> into)
        {
            foreach (int i in here)
            {
                float dx = _points[i].X - at.X;
                float dz = _points[i].Z - at.Z;
                if (dx * dx + dz * dz <= within * within)
                {
                    into.Add(i);
                }
            }
        }

        // The angle between two directions, in degrees; none at all when one of them has no length.
        static float Between(Vector2 a, Vector2 b)
        {
            float lengths = MathF.Sqrt(a.LengthSquared() * b.LengthSquared());
            if (lengths < 1e-15f)
            {
                return 0f;
            }

            return MathF.Acos(Maths.Clamp(Vector2.Dot(a, b) / lengths, -1f, 1f)) * 180f / MathF.PI;
        }

        static (int, int) SquareOf(float x, float z) => ((int)MathF.Floor(x / Cell), (int)MathF.Floor(z / Cell));

        static List<int> ListAt<TKey>(Dictionary<TKey, List<int>> lists, TKey key)
        {
            if (!lists.TryGetValue(key, out List<int> list))
            {
                lists[key] = list = new List<int>();
            }

            return list;
        }
    }
}
