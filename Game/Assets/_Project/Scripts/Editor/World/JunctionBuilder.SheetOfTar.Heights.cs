using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class JunctionBuilder
    {
        sealed partial class SheetOfTar
        {
            void RollAWheelRound()
            {
                // Closing: a corner is filled wherever a wheel of this radius, rolled along the roads' edges outside, cannot reach. Its path is the
                // line a radius away from every road.
                float wide = _radius + Cell;
                int border = Mathf.CeilToInt(wide / Cell) + 1;
                int bx = _nx + 2 * border;
                int bz = _nz + 2 * border;
                Vector2 bmin = _min - Vector2.one * (border * Cell);
                var far = new float[bx * bz];
                for (int i = 0; i < far.Length; i++)
                {
                    far[i] = Roads(bmin + new Vector2(i % bx, i / bx) * Cell);
                }

                _path = new Dictionary<(int, int), List<(Vector2 a, Vector2 b)>>();
                var hit = new List<Vector2>(4);
                for (int z = 0; z + 1 < bz; z++)
                {
                    for (int x = 0; x + 1 < bx; x++)
                    {
                        int i = z * bx + x;
                        hit.Clear();
                        Edge(i, i + 1);
                        Edge(i + 1, i + 1 + bx);
                        Edge(i + 1 + bx, i + bx);
                        Edge(i + bx, i);
                        void Edge(int u, int v)
                        {
                            float a = far[u] - _radius;
                            float b = far[v] - _radius;
                            if (a < 0f == b < 0f)
                            {
                                return;
                            }

                            Vector2 pu = bmin + new Vector2(u % bx, u / bx) * Cell;
                            Vector2 pv = bmin + new Vector2(v % bx, v / bx) * Cell;
                            hit.Add(Vector2.Lerp(pu, pv, a / (a - b)));
                        }
                        for (int k = 0; k + 1 < hit.Count; k += 2)
                        {
                            Vector2 mid = (hit[k] + hit[k + 1]) * 0.5f;
                            var key = (Mathf.FloorToInt(mid.x / Bin), Mathf.FloorToInt(mid.y / Bin));
                            if (!_path.TryGetValue(key, out var list))
                            {
                                _path[key] = list = new List<(Vector2, Vector2)>();
                            }

                            list.Add((hit[k], hit[k + 1]));
                        }
                    }
                }
            }

            void ShapeAndHeights()
            {
                _f = new float[_nx * _nz];
                _h = new float[_nx * _nz];
                _hold = new float[_nx * _nz];
                _wet = new bool[_nx * _nz];
                _anyPaved = _legs.Exists(l => l.Paved);
                _anyBare = _legs.Exists(l => !l.Paved);
                for (int i = 0; i < _f.Length; i++)
                {
                    Vector2 p = At(i);
                    _f[i] = Shape(p);
                    if (_f[i] > 2.4f)
                    {
                        _h[i] = float.NaN;
                        continue;
                    }
                    HeightAt(i, p);
                }
            }

            void HeightAt(int i, Vector2 p)
            {
                float sum = 0f;
                float weight = 0f;
                float nearest = float.MaxValue;
                float nearestH = 0f;
                foreach (Leg l in _legs)
                {
                    l.Nearest(p, out float d, out float height, out _, out _);
                    if (d - l.Half < nearest)
                    {
                        nearest = d - l.Half;
                        nearestH = height;
                    }
                }
                float own = nearestH;
                nearest = float.MaxValue;
                PulledByTheRoads(i, p, ref sum, ref weight, ref nearest, ref nearestH, own);
                _h[i] = weight > 1e-4f ? sum / weight : nearestH;
                _hold[i] = AtEnd(p, -1);
            }

            void PulledByTheRoads(int i, Vector2 p, ref float sum, ref float weight, ref float nearest, ref float nearestH, float own)
            {
                foreach (Leg l in _legs)
                {
                    l.Nearest(p, out float d, out float height, out int seg, out float t);
                    float off = Mathf.Max(0f, d - l.Half);
                    bool behind = seg == 0 && t <= 0f;
                    if (behind && l.Out)
                    {
                        off = d * 2f; // behind its first point a road has nothing to say
                    }

                    if (d - l.Half < nearest)
                    {
                        nearest = d - l.Half;
                        nearestH = height;
                        _wet[i] = l.Wet[seg] && l.Wet[Mathf.Min(seg + 1, l.Wet.Length - 1)];
                    }
                    if (off >= Blend)
                    {
                        continue;
                    }

                    float u = off / Blend;
                    float w =
                        l.Weight
                        * (1f - u)
                        * (1f - u)
                        * (1f + 2f * u)
                        * (1f - AtEnd(p, l.Run))
                        * (1f - Smooth01((Mathf.Abs(height - own) - 0.25f) / 1.1f));
                    sum += w * height;
                    weight += w;
                }
            }

            void SoftenOutline()
            {
                // The outline is drawn with a soft hand: no notches where a corner's filling ends or two roads of unlike width run into each other.
                for (int pass = 0; pass < 6; pass++)
                {
                    var next = (float[])_f.Clone();
                    for (int z = 1; z + 1 < _nz; z++)
                    {
                        for (int x = 1; x + 1 < _nx; x++)
                        {
                            int i = z * _nx + x;
                            if (float.IsNaN(_h[i]) || Mathf.Abs(_f[i]) > 1.9f)
                            {
                                continue;
                            }

                            next[i] = Mathf.Lerp(
                                _f[i],
                                (_f[i - 1] + _f[i + 1] + _f[i - _nx] + _f[i + _nx]) * 0.25f,
                                0.6f * (1f - _hold[i])
                            );
                        }
                    }

                    _f = next;
                }
            }

            void FillIslands()
            {
                // A patch of earth left between lanes that part and meet again within a few metres is tarred over: nobody builds a kerb there.
                var seen = new bool[_f.Length];
                var island = new List<int>();
                int filled = 0;
                for (int i0 = 0; i0 < _f.Length; i0++)
                {
                    if (seen[i0] || _f[i0] < 0f)
                    {
                        continue;
                    }

                    island.Clear();
                    island.Add(i0);
                    seen[i0] = true;
                    bool open = false;
                    open = WalkTheIsland(seen, island, open);
                    if (open || island.Count * Cell * Cell > Island)
                    {
                        continue;
                    }

                    float lo = float.MaxValue;
                    float hi = float.MinValue;
                    LowestAndHighest(island, ref lo, ref hi);
                    if (hi - lo > 1f)
                    {
                        continue;
                    }

                    TarOver(island, lo, hi);
                    filled++;
                }
                if (filled > 0)
                {
                    Debug.Log($"IDUKKI_ISLAND {filled} filled near {(_min + _max) * 0.5f}");
                }
            }

            void TarOver(List<int> island, float lo, float hi)
            {
                foreach (int i in island)
                {
                    _f[i] = -0.5f;
                    _hold[i] = 0f;
                    if (float.IsNaN(_h[i]))
                    {
                        _h[i] = (lo + hi) * 0.5f;
                    }
                }
            }

            void LowestAndHighest(List<int> island, ref float lo, ref float hi)
            {
                foreach (int i in island)
                {
                    if (float.IsNaN(_h[i]))
                    {
                        continue;
                    }

                    lo = Mathf.Min(lo, _h[i]);
                    hi = Mathf.Max(hi, _h[i]);
                }
            }

            bool WalkTheIsland(bool[] seen, List<int> island, bool open)
            {
                for (int q = 0; q < island.Count; q++)
                {
                    int i = island[q];
                    int x = i % _nx;
                    int z = i / _nx;
                    if (x == 0 || z == 0 || x == _nx - 1 || z == _nz - 1)
                    {
                        open = true;
                        continue;
                    }
                    foreach (int k in new[] { i - 1, i + 1, i - _nx, i + _nx })
                    {
                        if (!seen[k] && _f[k] >= 0f)
                        {
                            seen[k] = true;
                            island.Add(k);
                        }
                    }
                }

                return open;
            }

            void RollFlat()
            {
                // Rolled: a few passes take out what creases the blend has left; the ends stay as their roads are.
                for (int pass = 0; pass < Rolls; pass++)
                {
                    var next = (float[])_h.Clone();
                    for (int z = 1; z + 1 < _nz; z++)
                    {
                        for (int x = 1; x + 1 < _nx; x++)
                        {
                            int i = z * _nx + x;
                            if (float.IsNaN(_h[i]) || _hold[i] > 0.98f)
                            {
                                continue;
                            }

                            if (_f[i] > Cell * 1.3f)
                            {
                                continue;
                            }

                            float s = 0f;
                            s += From(i - 1);
                            s += From(i + 1);
                            s += From(i - _nx);
                            s += From(i + _nx);
                            float From(int k) => float.IsNaN(_h[k]) || _f[k] > Cell * 1.3f ? _h[i] : _h[k];
                            next[i] = Mathf.Lerp(_h[i], s * 0.25f, 0.5f * (1f - _hold[i]));
                        } // only the sheet itself: what lies beyond its edge may be a bank metres higher
                    }

                    _h = next;
                }
            }

            // Distance to the edge of the nearest road, negative on a road; a road stops square at its cut.
            float Roads(Vector2 p)
            {
                float best = float.MaxValue;
                foreach (Leg l in _legs)
                {
                    l.Nearest(p, out float d, out _, out int seg, out _);
                    d -= l.Half;
                    if (l.Out && seg >= l.CutAt - 2)
                    {
                        d = Mathf.Max(d, l.Past(p));
                    }

                    best = Mathf.Min(best, d);
                }
                return best;
            }

            float ToPath(Vector2 p)
            {
                int cx = Mathf.FloorToInt(p.x / Bin);
                int cz = Mathf.FloorToInt(p.y / Bin);
                int reach = Mathf.CeilToInt((_radius + 1f) / Bin);
                float best = (_radius + 1f) * (_radius + 1f);
                for (int dx = -reach; dx <= reach; dx++)
                {
                    for (int dz = -reach; dz <= reach; dz++)
                    {
                        if (_path.TryGetValue((cx + dx, cz + dz), out var list))
                        {
                            foreach (var (a, b) in list)
                            {
                                Vector2 ab = b - a;
                                float l = ab.sqrMagnitude;
                                float t = l < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / l);
                                best = Mathf.Min(best, (a + ab * t - p).sqrMagnitude);
                            }
                        }
                    }
                }

                return Mathf.Sqrt(best);
            }

            // How near a cut a point is, 1 on it: there no corner is filled and no other road pulls.
            float AtEnd(Vector2 p, int except)
            {
                float most = 0f;
                foreach (Leg l in _legs)
                {
                    if (!l.Out || l.Run == except)
                    {
                        continue;
                    }

                    float past = Mathf.Abs(l.Past(p));
                    if (past > EndZone)
                    {
                        continue;
                    }

                    float side = Mathf.Abs(Vector2.Dot(p - l.Cut, new Vector2(-l.Along.y, l.Along.x)));
                    most = Mathf.Max(
                        most,
                        (1f - Smooth01((past - 0.8f) / (EndZone - 0.8f))) * (1f - Smooth01((side - l.Half - 0.5f) / 2f))
                    );
                }
                return most;
            }

            // How far apart in height the two roads on either side of a corner are: tar is not laid down a bank.
            float Apart(Vector2 p)
            {
                float lo = float.MaxValue;
                float hi = float.MinValue;
                foreach (Leg l in _legs)
                {
                    l.Nearest(p, out float d, out float height, out _, out _);
                    if (d - l.Half > _radius)
                    {
                        continue;
                    }

                    lo = Mathf.Min(lo, height);
                    hi = Mathf.Max(hi, height);
                }
                return hi > lo ? hi - lo : 0f;
            }

            float Shape(Vector2 p)
            {
                float d = Roads(p);
                if (d <= 0f || d >= _radius)
                {
                    return d;
                }

                return Mathf.Min(d, _radius - ToPath(p) + AtEnd(p, -1) * _radius + Mathf.Max(0f, Apart(p) - 0.35f) * 2f);
            }
        }
    }
}
