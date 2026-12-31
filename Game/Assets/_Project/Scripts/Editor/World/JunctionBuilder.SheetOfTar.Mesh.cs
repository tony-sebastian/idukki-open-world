using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class JunctionBuilder
    {
        sealed partial class SheetOfTar
        {
            void LaySquares()
            {
                for (int z = 0; z + 1 < _nz; z++)
                {
                    for (int x = 0; x + 1 < _nx; x++)
                    {
                        int i = z * _nx + x;
                        int[] q = { i, i + _nx, i + _nx + 1, i + 1 };
                        int count = 0;
                        foreach (int k in q)
                        {
                            if (_f[k] < 0f)
                            {
                                count++;
                            }
                        }

                        _polygon.Clear();
                        _kind.Clear();
                        if (count == 0)
                        {
                            continue;
                        }

                        GoRoundTheSquare(q);
                        KeepTheOutline(i, count);
                        FillThePiece(count);
                    }
                }
            }

            void FillThePiece(int count)
            {
                int start = 0;
                if (count < 4)
                {
                    for (int k = 0; k < _polygon.Count; k++)
                    {
                        if (_kind[k] == 0)
                        {
                            start = k;
                            break;
                        } // from a point inside, so that an inserted corner stays a corner
                    }
                }

                for (int k = 1; k + 1 < _polygon.Count; k++)
                {
                    Lay(_polygon[start], _polygon[(start + k) % _polygon.Count], _polygon[(start + k + 1) % _polygon.Count]);
                }
            }

            void KeepTheOutline(int i, int count)
            {
                if (count < 4)
                {
                    for (int k = 0; k < _polygon.Count; k++)
                    {
                        int m = (k + 1) % _polygon.Count;
                        if (_kind[k] != 1 || _kind[m] != 1)
                        {
                            continue;
                        }

                        Vector3 a = _v[_polygon[k]];
                        Vector3 b = _v[_polygon[m]];
                        Leg one = OnCut(new Vector2(a.x, a.z));
                        Leg two = OnCut(new Vector2(b.x, b.z));
                        if (one != null && one == two)
                        {
                            continue;
                        }

                        _outline.Add((_polygon[k], _polygon[m], _wet[i]));
                    }
                }
            }

            void GoRoundTheSquare(int[] q)
            {
                for (int e = 0; e < 4; e++)
                {
                    int a = q[e];
                    int b = q[(e + 1) % 4];
                    if (_f[a] < 0f)
                    {
                        _polygon.Add(Node(a));
                        _kind.Add(0);
                    }
                    if (_f[a] < 0f != _f[b] < 0f)
                    {
                        _polygon.Add(Cross(a, b));
                        _kind.Add(1);
                    }
                }
            }

            void Finish()
            {
                Vector2 centre;
                Mesh mesh;
                MakeTheMesh(out centre, out mesh);
                _patch.Surface = mesh;
                _patch.Centre = centre;
                foreach (Vector3 p in _v)
                {
                    _patch.Reach = Mathf.Max(_patch.Reach, (new Vector2(p.x, p.z) - centre).magnitude);
                }

                // Beaten earth sloping down from the outline to the ground beside it, so that a wheel rolls on and off, and under its foot a curtain, so that
                // no daylight shows where the ground falls away.
                MakeTheSkirt();
                LeaveSamplesForTheGround();
            }

            void LeaveSamplesForTheGround()
            {
                for (int z = 0; z < _nz; z += 2)
                {
                    for (int x = 0; x < _nx; x += 2)
                    {
                        int i = z * _nx + x;
                        if (_f[i] < 0f && !_wet[i])
                        {
                            _patch.Ground.Add((At(i), _h[i]));
                        }
                    }
                }

                foreach (int i in _crossAt.Values)
                {
                    if (i % 2 == 0 && !(_patch.Field.Wet(new Vector2(_v[i].x, _v[i].z))))
                    {
                        _patch.Ground.Add((new Vector2(_v[i].x, _v[i].z), _v[i].y));
                    }
                }
            }

            void MakeTheSkirt()
            {
                var sv = new List<Vector3>();
                var st = new List<int>();
                var suv = new List<Vector2>();
                var away = new Dictionary<int, Vector3>();
                float[] reach = { -0.05f, 0.30f, 0.80f, 1.35f, 1.35f };
                float[] down = { 0.015f, 0.03f, 0.08f, 0.15f, 2.5f };
                WhichWayIsOut(away);
                foreach (var (ia, ib, over) in _outline)
                {
                    if (over)
                    {
                        continue;
                    }

                    int s = sv.Count;
                    int rows = reach.Length;
                    foreach (int k in new[] { ia, ib })
                    {
                        for (int row = 0; row < rows; row++)
                        {
                            Vector3 at = _v[k] + away[k].normalized * reach[row] + Vector3.down * down[row];
                            sv.Add(at);
                            suv.Add(new Vector2(at.x, row == rows - 1 ? at.z + down[row] : at.z));
                        }
                    }

                    for (int row = 0; row + 1 < rows; row++)
                    {
                        int a = s + row;
                        int b = a + 1;
                        int c = a + rows;
                        int e = c + 1;
                        st.AddRange(new[] { a, b, c, c, b, e });
                        if (row == rows - 2)
                        {
                            st.AddRange(new[] { a, c, b, c, e, b });
                        }
                    } // the curtain is seen from either side
                }
                if (sv.Count > 0)
                {
                    _patch.Skirt = new Mesh { indexFormat = sv.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                    _patch.Skirt.SetVertices(sv);
                    _patch.Skirt.SetUVs(0, suv);
                    _patch.Skirt.SetTriangles(st, 0);
                    _patch.Skirt.RecalculateNormals();
                    _patch.Skirt.RecalculateBounds();
                }
            }

            void WhichWayIsOut(Dictionary<int, Vector3> away)
            {
                foreach (var (ia, ib, over) in _outline)
                {
                    if (over)
                    {
                        continue;
                    }

                    Vector3 d = _v[ib] - _v[ia];
                    Vector3 left = new Vector3(-d.z, 0f, d.x).normalized;
                    foreach (int k in new[] { ia, ib })
                    {
                        away[k] = away.TryGetValue(k, out Vector3 was) ? was + left : left;
                    }
                }
            }

            void MakeTheMesh(out Vector2 centre, out Mesh mesh)
            {
                var uv = new Vector2[_v.Count];
                centre = Vector2.zero;
                for (int i = 0; i < _v.Count; i++)
                {
                    uv[i] = new Vector2(_v[i].x, _v[i].z);
                    centre += uv[i];
                }
                centre /= Mathf.Max(1, _v.Count);
                mesh = new Mesh { indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(_v);
                mesh.SetUVs(0, uv);
                _patch.Earth = !_anyPaved || _anyBare && _earth.Count > 0;
                _patch.Tar = _anyPaved;
                mesh.subMeshCount = _patch.Tar && _earth.Count > 0 ? 2 : 1;
                mesh.SetTriangles(_tar, 0);
                if (mesh.subMeshCount == 2)
                {
                    mesh.SetTriangles(_earth, 1);
                }

                mesh.RecalculateNormals();
                Vector3[] n3 = mesh.normals;
                for (int i = 0; i < n3.Length; i++)
                {
                    if (_normals[i].HasValue)
                    {
                        n3[i] = _normals[i].Value;
                    }
                }

                mesh.normals = n3;
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
            }

            float Earthy(int k)
            {
                while (_earthy.Count < _v.Count)
                {
                    var p = new Vector2(_v[_earthy.Count].x, _v[_earthy.Count].z);
                    float paved = float.MaxValue;
                    foreach (Leg l in _legs)
                    {
                        if (l.Paved)
                        {
                            l.Nearest(p, out float d, out _, out _, out _);
                            paved = Mathf.Min(paved, d - l.Half);
                        }
                    }

                    float e = paved - Bare - 0.35f * Mathf.PerlinNoise(p.x * 0.6f + 31f, p.y * 0.6f + 17f);
                    _earthy.Add(Mathf.Abs(e) < 0.02f ? 0.02f : e);
                }
                return _earthy[k];
            }

            void Triangle(List<int> into, int a, int b, int c)
            {
                Vector3 ab = _v[b] - _v[a];
                Vector3 ac = _v[c] - _v[a];
                if (Mathf.Abs(ab.x * ac.z - ab.z * ac.x) < 1e-5f)
                {
                    return;
                }

                into.Add(a);
                into.Add(b);
                into.Add(c);
            }

            void Lay(int a, int b, int c)
            {
                if (!_mixed)
                {
                    Triangle(_tar, a, b, c);
                    return;
                }
                int[] t = { a, b, c };
                float ea = Earthy(a);
                float eb = Earthy(b);
                float ec = Earthy(c);
                float[] e = { ea, eb, ec };
                if (ea < 0f == eb < 0f && eb < 0f == ec < 0f)
                {
                    Triangle(ea < 0f ? _tar : _earth, a, b, c);
                    return;
                }
                foreach (bool wantTar in new[] { true, false })
                {
                    _piece.Clear();
                    for (int k = 0; k < 3; k++)
                    {
                        int m = (k + 1) % 3;
                        if (e[k] < 0f == wantTar)
                        {
                            _piece.Add(t[k]);
                        }

                        if (e[k] < 0f != e[m] < 0f)
                        {
                            _piece.Add(Between(t[k], t[m], e[k], e[m]));
                        }
                    }
                    for (int k = 1; k + 1 < _piece.Count; k++)
                    {
                        Triangle(wantTar ? _tar : _earth, _piece[0], _piece[k], _piece[k + 1]);
                    }
                }
            }

            int Between(int a, int b, float ea, float eb)
            {
                var key = a < b ? (a, b) : (b, a);
                if (_cutAt.TryGetValue(key, out int k))
                {
                    return k;
                }

                Vector3 p = Vector3.Lerp(_v[a], _v[b], ea / (ea - eb));
                _v.Add(p);
                _normals.Add(null);
                return _cutAt[key] = _v.Count - 1;
            }
        }
    }
}
