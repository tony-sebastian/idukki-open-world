using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class RoadNetwork
    {
        sealed class PaintedStripe
        {
            readonly Run _r;
            readonly int _start;
            readonly int _end;
            readonly float _offset;
            readonly float _width;
            readonly float _dash;
            readonly float _gap;
            readonly float _lift;
            readonly System.Func<Vector2, bool> _skip;
            readonly System.Func<Vector2, bool> _mine;
            List<Vector3> _v;
            List<Vector2> _uv;
            List<int> _tri;
            float _period;
            float _travelled;
            float _half;

            public PaintedStripe(
                Run r,
                int start,
                int end,
                float offset,
                float width,
                float dash,
                float gap,
                float lift,
                System.Func<Vector2, bool> skip,
                System.Func<Vector2, bool> mine
            )
            {
                _r = r;
                _start = start;
                _end = end;
                _offset = offset;
                _width = width;
                _dash = dash;
                _gap = gap;
                _lift = lift;
                _skip = skip;
                _mine = mine;
            }

            public Mesh Run()
            {
                GetReady();
                PaintAlong();
                return MakeMesh();
            }

            void GetReady()
            {
                _v = new List<Vector3>();
                _uv = new List<Vector2>();
                _tri = new List<int>();
                _period = _dash + _gap;
                _travelled = _r.Gone;
                _half = _r.Way.width * 0.5f;
            }

            void PaintAlong()
            {
                for (int s = _start; s < _end; s++)
                {
                    float length = Vector2.Distance(_r.P[s], _r.P[s + 1]);
                    if (length < 1e-4f)
                    {
                        continue;
                    }

                    if (_mine != null && !_mine(_r.P[s]))
                    {
                        _travelled += length;
                        continue;
                    } // painted by the next tile
                    float fold = Fold(s, 0f);
                    // The part of this segment that is paint: from where the current dash starts to where it ends, clipped to the segment.
                    float from = 0f;
                    while (from < length - 1e-4f)
                    {
                        float inPeriod = (_travelled + from) % _period;
                        if (inPeriod >= _dash)
                        {
                            from += _period - inPeriod;
                            continue;
                        } // in a gap: jump to the next dash
                        float to = Mathf.Min(length, from + (_dash - inPeriod));
                        Vector2 middle = Vector2.Lerp(_r.P[s], _r.P[s + 1], (from + to) * 0.5f / length);
                        if (_skip == null || !_skip(middle))
                        {
                            float t0 = from / length;
                            float t1 = to / length;
                            // One piece, or two that meet on the fold.
                            LayPaint(s, fold, t0, t1);
                        }
                        from = to + (_gap <= 0f ? 0f : 1e-3f);
                    }
                    _travelled += length;
                }
            }

            void LayPaint(int s, float fold, float t0, float t1)
            {
                for (int piece = 0; piece < 2; piece++)
                {
                    bool split = fold > t0 + 0.02f && fold < t1 - 0.02f;
                    if (piece == 1 && !split)
                    {
                        break;
                    }

                    float a = piece == 0 ? t0 : fold;
                    float b = piece == 0 && split ? fold : t1;
                    int at = _v.Count;
                    _v.Add(On(s, Flat(s, a, _width * 0.5f)));
                    _v.Add(On(s, Flat(s, a, -_width * 0.5f)));
                    _v.Add(On(s, Flat(s, b, _width * 0.5f)));
                    _v.Add(On(s, Flat(s, b, -_width * 0.5f)));
                    _uv.Add(new Vector2(0, 0));
                    _uv.Add(new Vector2(1, 0));
                    _uv.Add(new Vector2(0, 1));
                    _uv.Add(new Vector2(1, 1));
                    _tri.Add(at);
                    _tri.Add(at + 2);
                    _tri.Add(at + 1);
                    _tri.Add(at + 1);
                    _tri.Add(at + 2);
                    _tri.Add(at + 3);
                }
            }

            Mesh MakeMesh()
            {
                if (_v.Count == 0)
                {
                    return null;
                }

                var m = new Mesh { indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(_v);
                m.SetUVs(0, _uv);
                m.SetTriangles(_tri, 0);
                m.RecalculateNormals();
                m.RecalculateBounds();
                return m;
            }

            // Across the road exactly as the tarmac strip is built (Ribbon): square to the road at each sample, straight between samples.
            Vector2 Left(int i)
            {
                Vector2 dir = (_r.P[Mathf.Min(_end, i + 1)] - _r.P[Mathf.Max(_start, i - 1)]).normalized;
                return new Vector2(-dir.y, dir.x);
            }

            Vector2 Flat(int s, float t, float side) =>
                Vector2.Lerp(_r.P[s] + Left(s) * (_offset + side), _r.P[s + 1] + Left(s + 1) * (_offset + side), t);

            static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

            // The strip between two samples is two flat triangles, folded along the diagonal from this sample's right edge to the next
            // sample's left edge. On a bend the fold is not where a straight blend of the two heights would put it (by up to 6 cm on a
            // steep hairpin), so the paint takes its height from the triangle it lies on.
            Vector3 On(int s, Vector2 p)
            {
                Vector2 l0 = _r.P[s] + Left(s) * _half;
                Vector2 r0 = _r.P[s] - Left(s) * _half;
                Vector2 l1 = _r.P[s + 1] + Left(s + 1) * _half;
                Vector2 r1 = _r.P[s + 1] - Left(s + 1) * _half;
                bool first = Cross(l1 - r0, p - r0) * Cross(l1 - r0, l0 - r0) >= 0f; // on the same side of the fold as this sample's left edge
                Vector2 a = first ? l0 : r1;
                Vector2 b = r0;
                Vector2 c = l1;
                float area = Cross(b - a, c - a);
                float w; // a is the corner off the fold; b is at this sample's height, c at the next one's
                if (Mathf.Abs(area) < 1e-6f)
                {
                    w = 0.5f;
                }
                else
                {
                    float wb = Cross(c - p, a - p) / area;
                    float wc = Cross(a - p, b - p) / area;
                    float wa = 1f - wb - wc;
                    w = first ? wc : wc + wa;
                }
                return new Vector3(p.x, Mathf.LerpUnclamped(_r.H[s], _r.H[s + 1], Mathf.Clamp01(w)) + _lift, p.y);
            }

            // Where along the segment the line at this lateral offset crosses the fold (-1 if it does not).
            float Fold(int s, float side)
            {
                Vector2 r0 = _r.P[s] - Left(s) * _half;
                Vector2 l1 = _r.P[s + 1] + Left(s + 1) * _half;
                float f0 = Cross(l1 - r0, Flat(s, 0f, side) - r0);
                float f1 = Cross(l1 - r0, Flat(s, 1f, side) - r0);
                return f0 * f1 < 0f ? f0 / (f0 - f1) : -1f;
            }
        }
    }
}
