using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class JunctionBuilder
    {
        sealed partial class SheetOfTar
        {
            const float Bin = 3f;
            readonly JunctionPatch _patch;
            readonly List<Leg> _legs;
            readonly float _radius;
            Vector2 _min;
            Vector2 _max;
            int _nx;
            int _nz;
            Dictionary<(int, int), List<(Vector2 a, Vector2 b)>> _path;
            float[] _f;
            float[] _h;
            float[] _hold;
            bool[] _wet;
            bool _anyPaved;
            bool _anyBare;
            Dictionary<int, Vector2> _moved;
            List<Vector3> _v;
            List<Vector3?> _normals;
            List<int> _tar;
            List<int> _earth;
            Dictionary<int, int> _nodeAt;
            Dictionary<(int, int), int> _crossAt;
            List<(int a, int b, bool wet)> _outline;
            List<int> _polygon;
            List<int> _kind;
            bool _mixed;
            List<float> _earthy;
            Dictionary<(int, int), int> _cutAt;
            List<int> _piece;

            public SheetOfTar(JunctionPatch patch, List<Leg> legs, float radius)
            {
                _patch = patch;
                _legs = legs;
                _radius = radius;
            }

            public System.Action Run()
            {
                MeasureGround();
                RollAWheelRound();
                ShapeAndHeights();
                SoftenOutline();
                FillIslands();
                RollFlat();
                TieToTheRoads();
                GetReady();
                LaySquares();
                return Finish;
            }

            void MeasureGround()
            {
                _min = Vector2.one * float.MaxValue;
                _max = Vector2.one * float.MinValue;
                float widest = 0f;
                foreach (Leg l in _legs)
                {
                    _min = Vector2.Min(_min, l.Min);
                    _max = Vector2.Max(_max, l.Max);
                    widest = Mathf.Max(widest, l.Half);
                }
                float rim = widest + 2.5f;
                _min -= Vector2.one * rim;
                _max += Vector2.one * rim;
                _nx = Mathf.CeilToInt((_max.x - _min.x) / Cell) + 1;
                _nz = Mathf.CeilToInt((_max.y - _min.y) / Cell) + 1;
            }

            void TieToTheRoads()
            {
                // Each corner of a road's end becomes a point of the grid: the nearest one is moved onto it.
                _patch.Field = new SheetField(_min, Cell, _nx, _nz, (float[])_f.Clone(), (float[])_h.Clone(), _wet);
                _moved = new Dictionary<int, Vector2>();
                foreach (Leg l in _legs)
                {
                    if (l.Out)
                    {
                        foreach (float side in new[] { l.Half, -l.Half })
                        {
                            Vector2 p = l.Cut + new Vector2(-l.Along.y, l.Along.x) * side;
                            int i =
                                Mathf.Clamp(Mathf.RoundToInt((p.y - _min.y) / Cell), 0, _nz - 1) * _nx
                                + Mathf.Clamp(Mathf.RoundToInt((p.x - _min.x) / Cell), 0, _nx - 1);
                            _moved[i] = p;
                            _f[i] = -1e-5f;
                            _h[i] = l.CutH;
                        }
                    }
                }
            }

            void GetReady()
            {
                // The sheet: the squares inside, and where the outline crosses a square, the part of it that is inside.
                _v = new List<Vector3>();
                _normals = new List<Vector3?>();
                _tar = new List<int>();
                _earth = new List<int>();
                _nodeAt = new Dictionary<int, int>();
                _crossAt = new Dictionary<(int, int), int>();
                _outline = new List<(int a, int b, bool wet)>();
                _polygon = new List<int>(8);
                _kind = new List<int>(8);
                // Where tar gives way to earth: negative on tar. The line is cut through the triangles, not along the squares of the grid.
                _mixed = _anyPaved && _anyBare;
                _earthy = new List<float>();
                _cutAt = new Dictionary<(int, int), int>();
                _piece = new List<int>(8);
            }

            Vector2 At(int i) => _min + new Vector2(i % _nx, i / _nx) * Cell;

            Vector2 Where(int i) => _moved.TryGetValue(i, out Vector2 p) ? p : At(i);

            Leg OnCut(Vector2 p)
            {
                foreach (Leg l in _legs)
                {
                    if (
                        l.Out
                        && Mathf.Abs(l.Past(p)) < 0.03f
                        && Mathf.Abs(Vector2.Dot(p - l.Cut, new Vector2(-l.Along.y, l.Along.x))) < l.Half + 0.03f
                    )
                    {
                        return l;
                    }
                }

                return null;
            }

            int Put(Vector2 p, float height)
            {
                Leg cut = OnCut(p);
                if (cut != null)
                {
                    p -= cut.Along * cut.Past(p);
                }

                _v.Add(new Vector3(p.x, cut?.CutH ?? height, p.y));
                _normals.Add(cut?.Normal);
                return _v.Count - 1;
            }

            int Node(int i)
            {
                if (!_nodeAt.TryGetValue(i, out int k))
                {
                    _nodeAt[i] = k = Put(Where(i), _h[i]);
                }

                return k;
            }

            int Cross(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (_crossAt.TryGetValue(key, out int k))
                {
                    return k;
                }

                int inside = _f[a] < 0f ? a : b;
                int outside = inside == a ? b : a;
                Vector2 pi = Where(inside);
                Vector2 po = Where(outside);
                float lo = 0f;
                float hi = 1f;
                float straight = Mathf.Clamp(_f[inside] / (_f[inside] - _f[outside]), 0.02f, 0.98f);
                float at = straight;
                float end = Mathf.Max(_hold[inside], _hold[outside]);
                if (end > 0.02f || _moved.ContainsKey(inside) || _moved.ContainsKey(outside))
                {
                    for (int n = 0; n < 12; n++)
                    {
                        float m = (lo + hi) * 0.5f;
                        if (Shape(Vector2.Lerp(pi, po, m)) < 0f)
                        {
                            lo = m;
                        }
                        else
                        {
                            hi = m;
                        }
                    }
                    at =
                        _moved.ContainsKey(inside) || _moved.ContainsKey(outside)
                            ? (lo + hi) * 0.5f
                            : Mathf.Lerp(straight, (lo + hi) * 0.5f, end);
                } // at a cut exactly as the road's strip has it
                return _crossAt[key] = Put(
                    Vector2.Lerp(pi, po, at),
                    float.IsNaN(_h[outside]) ? _h[inside] : Mathf.Lerp(_h[inside], _h[outside], at)
                );
            }
        }
    }
}
