using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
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
