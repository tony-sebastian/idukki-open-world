using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>A square grid of heights over a rectangular area, with the "stamp then apply" carving used for roads, rivers and building pads.</summary>
    public sealed class HeightField
    {
        public float[,] H { get; }
        public int Res { get; }
        public float SizeX { get; }
        public float SizeZ { get; }
        public float Cx { get; }
        public float Cz { get; }
        float[,] _dist;
        float[,] _target;
        float[,] _flat;
        float[,] _fall;
        int[,] _group;

        public HeightField(float[,] h, float sizeX, float sizeZ)
        {
            H = h;
            Res = h.GetLength(0);
            SizeX = sizeX;
            SizeZ = sizeZ;
            Cx = sizeX / (Res - 1);
            Cz = sizeZ / (Res - 1);
        }

        /// <summary>Distance in metres from each cell to the nearest stamped point of the last carve (float.MaxValue where untouched), and that point's flat
        /// radius.</summary>
        public float[,] Dist
        {
            get
            {
                Settle();
                return _dist;
            }
        }
        public float[,] Flat
        {
            get
            {
                Settle();
                return _flat;
            }
        }

        public float Sample(Vector2 p)
        {
            float fx = Mathf.Clamp(p.x / Cx, 0, Res - 1.001f);
            float fz = Mathf.Clamp(p.y / Cz, 0, Res - 1.001f);
            int x = (int)fx;
            int z = (int)fz;
            float tx = fx - x;
            float tz = fz - z;
            return Mathf.Lerp(Mathf.Lerp(H[z, x], H[z, x + 1], tx), Mathf.Lerp(H[z + 1, x], H[z + 1, x + 1], tx), tz);
        }

        public float SlopeDegrees(int x, int z)
        {
            int x0 = Mathf.Max(0, x - 1);
            int x1 = Mathf.Min(Res - 1, x + 1);
            int z0 = Mathf.Max(0, z - 1);
            int z1 = Mathf.Min(Res - 1, z + 1);
            float dx = (H[z, x1] - H[z, x0]) / ((x1 - x0) * Cx);
            float dz = (H[z1, x] - H[z0, x]) / ((z1 - z0) * Cz);
            return Mathf.Atan(Mathf.Sqrt(dx * dx + dz * dz)) * Mathf.Rad2Deg;
        }

        public float SlopeDegrees(Vector2 p) =>
            SlopeDegrees(Mathf.Clamp(Mathf.RoundToInt(p.x / Cx), 0, Res - 1), Mathf.Clamp(Mathf.RoundToInt(p.y / Cz), 0, Res - 1));

        public void BeginCarve()
        {
            _waiting.Clear();
            _dist = new float[Res, Res];
            _target = new float[Res, Res];
            _flat = new float[Res, Res];
            _fall = new float[Res, Res];
            _group = new int[Res, Res];
            for (int z = 0; z < Res; z++)
            {
                for (int x = 0; x < Res; x++)
                {
                    _dist[z, x] = float.MaxValue;
                }
            }
        }

        /// <summary>
        /// Cells within flat metres of p take the target height; the change fades out over the next falloff metres. Normally the nearest
        /// stamp decides a cell. Stamps can carry a group (one per road, say): where the flat zones of two different groups overlap, the
        /// lower target wins, so ground shaped for one road never stands on another road beside it.
        /// </summary>
        public void Stamp(Vector2 p, float target, float flat, float falloff, int group = 0) =>
            _waiting.Add(
                new Mark
                {
                    P = p,
                    Target = target,
                    Flat = flat,
                    Fall = falloff,
                    Group = group,
                }
            );

        // Stamps are kept in the order they came and put on the ground together, strip by strip on all cores: each cell still sees them in that order.
        struct Mark
        {
            public Vector2 P;
            public float Target;
            public float Flat;
            public float Fall;
            public int Group;
            public int X;
            public int Z;
            public bool Cell;
        }

        readonly List<Mark> _waiting = new List<Mark>();

        void Settle()
        {
            if (_waiting.Count == 0)
            {
                return;
            }

            Strips.Bands(Res, (first, after) =>
            {
                foreach (Mark m in _waiting)
                {
                    if (m.Cell)
                    {
                        if (m.Z >= first && m.Z < after)
                        {
                            PutCell(m.X, m.Z, m.Target, m.Fall, m.Group);
                        }
                    }
                    else
                    {
                        Put(m.P, m.Target, m.Flat, m.Fall, m.Group, first, after);
                    }
                }
            });
            _waiting.Clear();
        }

        void Put(Vector2 p, float target, float flat, float falloff, int group, int first, int after)
        {
            float outer = flat + falloff;
            if ((p.y + outer) / Cz < first - 1 || (p.y - outer) / Cz > after + 1)
            {
                return;
            }

            int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - outer) / Cx));
            int x1 = Mathf.Min(Res - 1, Mathf.CeilToInt((p.x + outer) / Cx));
            int z0 = Mathf.Max(first, Mathf.FloorToInt((p.y - outer) / Cz));
            int z1 = Mathf.Min(after - 1, Mathf.CeilToInt((p.y + outer) / Cz));
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x * Cx - p.x;
                    float dz = z * Cz - p.y;
                    float d = Mathf.Sqrt(dx * dx + dz * dz);
                    if (d >= outer)
                    {
                        continue;
                    }

                    bool take = d < _dist[z, x];
                    if (_dist[z, x] != float.MaxValue && group != 0 && _group[z, x] != 0 && group != _group[z, x])
                    {
                        bool inFlat = d <= flat;
                        bool otherInFlat = _dist[z, x] <= _flat[z, x];
                        if (inFlat && otherInFlat)
                        {
                            take = target < _target[z, x];
                        }
                        else if (inFlat != otherInFlat)
                        {
                            take = inFlat;
                        }
                    }
                    if (take)
                    {
                        _dist[z, x] = d;
                        _target[z, x] = target;
                        _flat[z, x] = flat;
                        _fall[z, x] = falloff;
                        _group[z, x] = group;
                    }
                }
            }
        }

        /// <summary>
        /// Gives one cell its target outright, for ground under a surface whose height there is known exactly (a road strip, a
        /// junction). It replaces whatever the point stamps of its own group decided for the cell; against the flat zone of another
        /// group the lower target wins, as in <see cref="Stamp"/>.
        /// </summary>
        public void StampCell(int x, int z, float target, float falloff, int group)
        {
            if (x < 0 || z < 0 || x >= Res || z >= Res)
            {
                return;
            }

            _waiting.Add(
                new Mark
                {
                    Cell = true,
                    X = x,
                    Z = z,
                    Target = target,
                    Fall = falloff,
                    Group = group,
                }
            );
        }

        void PutCell(int x, int z, float target, float falloff, int group)
        {
            if (
                _dist[z, x] != float.MaxValue
                && _group[z, x] != 0
                && _group[z, x] != group
                && _dist[z, x] <= _flat[z, x]
                && _target[z, x] <= target
            )
            {
                return;
            }

            _dist[z, x] = 0f;
            _target[z, x] = target;
            _flat[z, x] = 0.01f;
            _fall[z, x] = falloff;
            _group[z, x] = group;
        }

        /// <summary>
        /// Makes sure the ground is under a triangle of tarmac, everywhere on it. The triangle is sampled every
        /// <paramref name="spacing"/> metres; where the ground comes within <paramref name="clearance"/> of it, the four cells round
        /// that point are lowered by what is too much. The ground at a point is taken as the highest of the three ways the terrain
        /// can join a cell's four corners (two triangles either way, or a smooth blend), because which one is drawn depends on the
        /// level of detail. Only ever lowers. Returns how many points needed it.
        /// </summary>
        public int KeepBelow(Vector3 a, Vector3 b, Vector3 c, float clearance, float spacing = 0.4f)
        {
            Vector3 ab = b - a;
            Vector3 ac = c - a;
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(ab.magnitude, ac.magnitude, (c - b).magnitude) / spacing));
            int lowered = 0;
            for (int i = 0; i <= n; i++)
            {
                for (int j = 0; j <= n - i; j++)
                {
                    Vector3 p = a + ab * (i / (float)n) + ac * (j / (float)n);
                    float fx = p.x / Cx;
                    float fz = p.z / Cz;
                    if (fx < 0f || fz < 0f || fx > Res - 1 || fz > Res - 1)
                    {
                        continue;
                    }

                    int x = Mathf.Min((int)fx, Res - 2);
                    int z = Mathf.Min((int)fz, Res - 2);
                    float u = fx - x;
                    float v = fz - z;
                    float h00 = H[z, x];
                    float h10 = H[z, x + 1];
                    float h01 = H[z + 1, x];
                    float h11 = H[z + 1, x + 1];
                    float blend = Mathf.Lerp(Mathf.Lerp(h00, h10, u), Mathf.Lerp(h01, h11, u), v);
                    float one = u >= v ? h00 + u * (h10 - h00) + v * (h11 - h10) : h00 + v * (h01 - h00) + u * (h11 - h01);
                    float other =
                        u + v <= 1f ? h00 + u * (h10 - h00) + v * (h01 - h00) : h11 + (1f - u) * (h01 - h11) + (1f - v) * (h10 - h11);
                    float excess = Mathf.Max(blend, one, other) - (p.y - clearance);
                    if (excess <= 1e-4f)
                    {
                        continue;
                    }

                    excess += 0.002f; // a hair more, so that rounding never leaves the same point to do again
                    H[z, x] -= excess;
                    H[z, x + 1] -= excess;
                    H[z + 1, x] -= excess;
                    H[z + 1, x + 1] -= excess;
                    lowered++;
                }
            }

            return lowered;
        }

        /// <summary>
        /// Shapes the ground beside roads the way road builders do: outside each point's flat width the ground may rise no faster than
        /// <paramref name="cutRise"/> (a cut face) and fall no faster than <paramref name="fillDrop"/> (an embankment), in metres per
        /// metre. Whatever stood steeper is cut back or filled to that line; ground already inside the limits is not touched. Where two
        /// roads at different levels disagree about the ground between them, the lower limit wins. Inside a point's own flat width the
        /// ground is simply at the height of the nearest point: a neighbouring road never undermines it, and a road on a
        /// gradient is not dragged down to its lower end.
        /// </summary>
        public void LimitSlopes(
            IEnumerable<(Vector2 p, float height, float flat)> points,
            float cutRise,
            float fillDrop,
            float reach,
            System.Func<int, int, bool> leaveAlone = null
        )
        {
            var ceiling = new float[Res, Res];
            var floor = new float[Res, Res];
            var bed = new float[Res, Res];
            var nearest = new float[Res, Res];
            for (int z = 0; z < Res; z++)
            {
                for (int x = 0; x < Res; x++)
                {
                    ceiling[z, x] = float.MaxValue;
                    floor[z, x] = float.MinValue;
                    nearest[z, x] = float.MaxValue;
                }
            }

            var all = new List<(Vector2 p, float height, float flat)>(points);
            Strips.Bands(Res, (first, after) =>
            {
                foreach ((Vector2 p, float height, float flat) in all)
                {
                    float outer = flat + reach;
                    if ((p.y + outer) / Cz < first - 1 || (p.y - outer) / Cz > after + 1)
                    {
                        continue;
                    }

                    int x0 = Mathf.Max(0, Mathf.FloorToInt((p.x - outer) / Cx));
                    int x1 = Mathf.Min(Res - 1, Mathf.CeilToInt((p.x + outer) / Cx));
                    int z0 = Mathf.Max(first, Mathf.FloorToInt((p.y - outer) / Cz));
                    int z1 = Mathf.Min(after - 1, Mathf.CeilToInt((p.y + outer) / Cz));
                    for (int z = z0; z <= z1; z++)
                    {
                        for (int x = x0; x <= x1; x++)
                        {
                            float dx = x * Cx - p.x;
                            float dz = z * Cz - p.y;
                            float d = Mathf.Sqrt(dx * dx + dz * dz);
                            if (d >= outer)
                            {
                                continue;
                            }

                            if (d <= flat)
                            {
                                if (d < nearest[z, x])
                                {
                                    nearest[z, x] = d;
                                    bed[z, x] = height;
                                }
                                continue;
                            }
                            float beyond = d - flat;
                            ceiling[z, x] = Mathf.Min(ceiling[z, x], height + beyond * cutRise);
                            floor[z, x] = Mathf.Max(floor[z, x], height - beyond * fillDrop);
                        }
                    }
                }
            });
            Strips.Rows(Res, z =>
            {
                for (int x = 0; x < Res; x++)
                {
                    if (leaveAlone != null && leaveAlone(x, z))
                    {
                        continue;
                    }

                    if (nearest[z, x] != float.MaxValue)
                    {
                        H[z, x] = bed[z, x];
                        continue;
                    }
                    if (ceiling[z, x] == float.MaxValue)
                    {
                        continue;
                    }

                    H[z, x] = Mathf.Min(Mathf.Max(H[z, x], floor[z, x]), ceiling[z, x]); // the ceiling is applied last: lower wins
                }
            });
        }

        /// <summary>Applies the stamps. lowerOnly never raises ground (channels); raiseOnly never lowers it (banks and levees).</summary>
        public void EndCarve(bool lowerOnly, bool raiseOnly = false)
        {
            Settle();
            Strips.Rows(Res, z =>
            {
                for (int x = 0; x < Res; x++)
                {
                    if (_dist[z, x] == float.MaxValue)
                    {
                        continue;
                    }

                    float w = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(_flat[z, x], _flat[z, x] + _fall[z, x], _dist[z, x]));
                    float v = Mathf.Lerp(H[z, x], _target[z, x], w);
                    H[z, x] =
                        lowerOnly ? Mathf.Min(H[z, x], v)
                        : raiseOnly ? Mathf.Max(H[z, x], v)
                        : v;
                }
            });
        }
    }

    /// <summary>Coarse "how far is the nearest road / river / house" grid used when placing vegetation and buildings.</summary>
    public sealed class ProximityGrid
    {
        readonly float[,] _d;
        readonly int _n;
        readonly float _cx;
        readonly float _cz;

        public ProximityGrid(float sizeX, float sizeZ, int n = 640)
        {
            _n = n;
            _cx = sizeX / n;
            _cz = sizeZ / n;
            _d = new float[n, n];
            for (int z = 0; z < n; z++)
            {
                for (int x = 0; x < n; x++)
                {
                    _d[z, x] = float.MaxValue;
                }
            }
        }

        /// <param name="nearer">What is stamped is this much bigger than a point: distances are counted from nearer to it.</param>
        public void Stamp(Vector2 p, float radius, float nearer = 0f) => _waiting.Add((p, radius, nearer));

        // put in together, on all cores, when the first distance is asked for
        readonly List<(Vector2 p, float radius, float nearer)> _waiting = new List<(Vector2, float, float)>();

        void Settle()
        {
            Strips.Bands(_n, (first, after) =>
            {
                foreach (var (p, radius, nearer) in _waiting)
                {
                    Put(p, radius, nearer, first, after);
                }
            });
            _waiting.Clear();
        }

        void Put(Vector2 p, float radius, float nearer, int first, int after)
        {
            int z0 = Mathf.Max(first, (int)((p.y - radius) / _cz));
            int z1 = Mathf.Min(after - 1, (int)((p.y + radius) / _cz));
            if (z0 > z1)
            {
                return;
            }

            int x0 = Mathf.Max(0, (int)((p.x - radius) / _cx));
            int x1 = Mathf.Min(_n - 1, (int)((p.x + radius) / _cx));
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    float dx = (x + 0.5f) * _cx - p.x;
                    float dz = (z + 0.5f) * _cz - p.y;
                    float d = Mathf.Max(0f, Mathf.Sqrt(dx * dx + dz * dz) - nearer);
                    if (d < _d[z, x])
                    {
                        _d[z, x] = d;
                    }
                }
            }
        }

        public float Distance(Vector2 p)
        {
            if (_waiting.Count > 0)
            {
                Settle();
            }

            return _d[Mathf.Clamp((int)(p.y / _cz), 0, _n - 1), Mathf.Clamp((int)(p.x / _cx), 0, _n - 1)];
        }
    }
}
