using System.Collections.Generic;
using Idukki.Planning;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class RoadMeshes
    {
        sealed class BridgeShape
        {
            const float SlabThickness = 0.5f;
            const float DeckOverhang = 0.45f;
            const float ParapetThickness = 0.24f;
            const float PierSpacing = 9f;
            const float PierThickness = 0.9f;
            const float AbutmentLength = 1.4f;
            const float AbutmentDepth = 2.8f;
            readonly Run _r;
            readonly Crossing _c;
            readonly HeightField _hf;
            readonly bool _solid;
            float _parapet;
            float _halfRoad;
            List<Vector3> _v;
            List<Vector2> _uv;
            List<int> _tri;
            List<Vector3> _path;
            List<Vector3> _sides;

            public BridgeShape(Run r, Crossing c, HeightField hf, bool solid)
            {
                _r = r;
                _c = c;
                _hf = hf;
                _solid = solid;
            }

            public Mesh Run()
            {
                LayDeck();
                SetRailings();
                SetSupports();
                return MakeMesh();
            }

            void LayDeck()
            {
                _parapet = _c.River ? 1.0f : 0.9f;
                _halfRoad = _r.Way.width * 0.5f;
                _v = new List<Vector3>();
                _uv = new List<Vector2>();
                _tri = new List<int>();

                _path = new List<Vector3>();
                _sides = new List<Vector3>();
                for (int i = _c.Start; i <= _c.End; i++)
                {
                    _path.Add(At(i));
                    _sides.Add(Side(i));
                }
                Bar(_path, _sides, 0f, _halfRoad + DeckOverhang, i => _path[i].y - 0.02f, i => _path[i].y - SlabThickness);
            }

            void SetRailings()
            {
                foreach (float sign in new[] { 1f, -1f })
                {
                    float off = sign * (_halfRoad + DeckOverhang - ParapetThickness * 0.5f);
                    if (!_c.River || _solid)
                    {
                        Bar(_path, _sides, off, ParapetThickness * 0.5f, i => _path[i].y + _parapet, i => _path[i].y - SlabThickness);
                        continue;
                    }
                    // The handrail of the public works: a kerb, posts of concrete every two metres or so, and three rails cast between them.
                    Bar(_path, _sides, off, ParapetThickness * 0.5f, i => _path[i].y + 0.24f, i => _path[i].y - SlabThickness);
                    foreach (float rail in new[] { 0.45f, 0.68f, 0.91f })
                    {
                        Bar(_path, _sides, off, 0.05f, i => _path[i].y + rail + 0.055f, i => _path[i].y + rail - 0.055f);
                    }

                    float total = 0f;
                    float run = 0f;
                    for (int i = 1; i < _path.Count; i++)
                    {
                        total += Vector3.Distance(_path[i], _path[i - 1]);
                    }

                    int posts = Mathf.Max(2, Mathf.RoundToInt(total / 2f));
                    int at = 0;
                    for (int k = 0; k <= posts; k++)
                    {
                        float want = total * k / posts;
                        while (at + 2 < _path.Count && run + Vector3.Distance(_path[at], _path[at + 1]) < want)
                        {
                            run += Vector3.Distance(_path[at], _path[at + 1]);
                            at++;
                        }
                        float t = Mathf.Clamp01((want - run) / Mathf.Max(0.01f, Vector3.Distance(_path[at], _path[at + 1])));
                        Vector3 p = Vector3.Lerp(_path[at], _path[at + 1], t);
                        Vector3 along = (_path[at + 1] - _path[at]).normalized;
                        Vector3 side = Vector3.Slerp(_sides[at], _sides[at + 1], t);
                        bool last = k == 0 || k == posts;
                        float thick = last ? 0.17f : 0.10f;
                        float high = last ? 1.12f : 1.02f;
                        Vector3 set = last ? along * (k == 0 ? thick : -thick) : Vector3.zero;
                        Bar(
                            new List<Vector3> { p + set - along * thick, p + set + along * thick },
                            new List<Vector3> { side, side },
                            off,
                            last ? 0.15f : 0.10f,
                            _ => p.y + high,
                            _ => p.y + 0.2f
                        );
                    }
                }
            }

            void SetSupports()
            {
                foreach (int end in new[] { _c.Start, _c.End }) // abutments: blocks under each end of the deck, set back into the bank
                {
                    Vector3 p = At(end);
                    Vector3 outwards = Along(end) * (end == _c.Start ? -1f : 1f);
                    var two = new List<Vector3> { p, p + outwards * AbutmentLength };
                    var twoSides = new List<Vector3> { Side(end), Side(end) };
                    Bar(two, twoSides, 0f, _halfRoad + DeckOverhang + 0.15f, _ => p.y - SlabThickness, _ => p.y - AbutmentDepth);
                }
                if (_c.River) // piers: one every PierSpacing metres, from the slab down into the river bed
                {
                    float since = 0f;
                    for (int i = _c.Start + 1; i < _c.End; i++)
                    {
                        since += Vector2.Distance(_r.P[i], _r.P[i - 1]);
                        if (since < PierSpacing || i >= _c.End - 2)
                        {
                            continue;
                        }

                        since = 0f;
                        Vector3 p = At(i);
                        Vector3 along = Along(i);
                        float bed = _hf.Sample(_r.P[i]) - 0.6f;
                        var two = new List<Vector3> { p - along * (PierThickness * 0.5f), p + along * (PierThickness * 0.5f) };
                        var twoSides = new List<Vector3> { Side(i), Side(i) };
                        Bar(two, twoSides, 0f, _halfRoad * 0.8f, _ => p.y - SlabThickness, _ => bed);
                    }
                }
            }

            Mesh MakeMesh()
            {
                var m = new Mesh { indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                m.SetVertices(_v);
                m.SetUVs(0, _uv);
                m.SetTriangles(_tri, 0);
                m.RecalculateNormals();
                m.RecalculateTangents();
                m.RecalculateBounds();
                return m;
            }

            void Quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 outward)
            {
                int n = _v.Count;
                _v.Add(a);
                _v.Add(b);
                _v.Add(cc);
                _v.Add(d);
                bool flat = Mathf.Abs(outward.y) > 0.7f;
                foreach (Vector3 p in new[] { a, b, cc, d })
                {
                    _uv.Add(flat ? new Vector2(p.x, p.z) : new Vector2(p.x + p.z, p.y));
                }

                if (Vector3.Dot(Vector3.Cross(b - a, cc - a), outward) >= 0f)
                {
                    _tri.Add(n);
                    _tri.Add(n + 1);
                    _tri.Add(n + 2);
                    _tri.Add(n);
                    _tri.Add(n + 2);
                    _tri.Add(n + 3);
                }
                else
                {
                    _tri.Add(n);
                    _tri.Add(n + 2);
                    _tri.Add(n + 1);
                    _tri.Add(n);
                    _tri.Add(n + 3);
                    _tri.Add(n + 2);
                }
            }

            // A bar that follows a path: rectangular in section, offset sideways from the centre line, between two heights.
            void Bar(
                List<Vector3> centre,
                List<Vector3> side,
                float lateral,
                float half,
                System.Func<int, float> top,
                System.Func<int, float> bottom
            )
            {
                Vector3 Corner(int i, float sideSign, bool up)
                {
                    Vector3 p = centre[i] + side[i] * (lateral + sideSign * half);
                    p.y = up ? top(i) : bottom(i);
                    return p;
                }
                for (int i = 0; i + 1 < centre.Count; i++)
                {
                    int j = i + 1;
                    Quad(Corner(i, 1, true), Corner(j, 1, true), Corner(j, -1, true), Corner(i, -1, true), Vector3.up);
                    Quad(Corner(i, 1, false), Corner(j, 1, false), Corner(j, -1, false), Corner(i, -1, false), Vector3.down);
                    Quad(Corner(i, 1, true), Corner(j, 1, true), Corner(j, 1, false), Corner(i, 1, false), side[i]);
                    Quad(Corner(i, -1, true), Corner(j, -1, true), Corner(j, -1, false), Corner(i, -1, false), -side[i]);
                }
                int e = centre.Count - 1;
                Vector3 along = (centre[e] - centre[0]).normalized;
                Quad(Corner(0, 1, true), Corner(0, -1, true), Corner(0, -1, false), Corner(0, 1, false), -along);
                Quad(Corner(e, 1, true), Corner(e, -1, true), Corner(e, -1, false), Corner(e, 1, false), along);
            }

            Vector3 At(int i) => new Vector3(_r.P[i].x, _r.H[i], _r.P[i].y);

            Vector3 Side(int i)
            {
                Vector2 d = (_r.P[Mathf.Min(_r.Count - 1, i + 1)] - _r.P[Mathf.Max(0, i - 1)]).normalized;
                return new Vector3(-d.y, 0f, d.x);
            }

            Vector3 Along(int i)
            {
                Vector2 d = (_r.P[Mathf.Min(_r.Count - 1, i + 1)] - _r.P[Mathf.Max(0, i - 1)]).normalized;
                return new Vector3(d.x, 0f, d.y);
            }
        }
    }
}
