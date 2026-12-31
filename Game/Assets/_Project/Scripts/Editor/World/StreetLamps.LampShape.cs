using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class StreetLamps
    {
        sealed class LampShape
        {
            List<Vector3> _v;
            List<Vector2> _uv;
            List<int>[] _t;
            Vector3 _lo;
            Vector3 _hi;

            public Mesh Run()
            {
                BuildLamp();
                return MakeMesh();
            }

            void BuildLamp()
            {
                _v = new List<Vector3>();
                _uv = new List<Vector2>();
                _t = new[] { new List<int>(), new List<int>(), new List<int>() };
                Tube(0, Vector3.down * 0.7f, Vector3.up * (High + 0.35f), 0.125f, 0.080f, 8);
                Quad(
                    0,
                    new Vector3(-.057f, High + .35f, -.057f),
                    new Vector3(-.057f, High + .35f, .057f),
                    new Vector3(.057f, High + .35f, .057f),
                    new Vector3(.057f, High + .35f, -.057f),
                    Vector3.up
                );
                Tube(1, new Vector3(0f, High - 0.35f, 0.05f), new Vector3(0f, High + 0.02f, Arm * 0.75f), 0.022f, 0.022f, 6);
                Tube(1, new Vector3(0f, High + 0.02f, Arm * 0.75f), new Vector3(0f, High + 0.05f, Arm), 0.022f, 0.022f, 6);
                // The lamp: a flat housing with its glass underneath.
                _lo = new Vector3(-0.12f, High, Arm - 0.18f);
                _hi = new Vector3(0.12f, High + 0.07f, Arm + 0.38f);
                Quad(1, P(0, 1, 0), P(0, 1, 1), P(1, 1, 1), P(1, 1, 0), Vector3.up);
                Quad(1, P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), P(1, 0, 0), Vector3.back);
                Quad(1, P(0, 0, 1), P(0, 1, 1), P(1, 1, 1), P(1, 0, 1), Vector3.forward);
                Quad(1, P(0, 0, 0), P(0, 1, 0), P(0, 1, 1), P(0, 0, 1), Vector3.left);
                Quad(1, P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), P(1, 0, 1), Vector3.right);
                Quad(1, P(0, 0, 0), P(0, 0, 1), P(1, 0, 1), P(1, 0, 0), Vector3.down);
                float y = High - 0.012f;
                Quad(
                    2,
                    new Vector3(-0.10f, y, Arm - 0.13f),
                    new Vector3(-0.10f, y, Arm + 0.35f),
                    new Vector3(0.10f, y, Arm + 0.35f),
                    new Vector3(0.10f, y, Arm - 0.13f),
                    Vector3.down
                );
            }

            Mesh MakeMesh()
            {
                var m_ = new Mesh();
                m_.SetVertices(_v);
                m_.SetUVs(0, _uv);
                m_.subMeshCount = 3;
                for (int i = 0; i < 3; i++)
                {
                    m_.SetTriangles(_t[i], i);
                }

                m_.RecalculateNormals();
                m_.RecalculateTangents();
                m_.RecalculateBounds();
                return m_;
            }

            void Quad(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 out_)
            {
                int o = _v.Count;
                _v.AddRange(new[] { a, b, c, d });
                float w = Vector3.Distance(a, d);
                float h = Vector3.Distance(a, b);
                _uv.AddRange(new[] { Vector2.zero, new Vector2(0f, h), new Vector2(w, h), new Vector2(w, 0f) });
                _t[m]
                    .AddRange(
                        Vector3.Dot(Vector3.Cross(b - a, c - a), out_) > 0f
                            ? new[] { o, o + 1, o + 2, o, o + 2, o + 3 }
                            : new[] { o, o + 2, o + 1, o, o + 3, o + 2 }
                    );
            }

            void Tube(int m, Vector3 a, Vector3 b, float ra, float rb, int sides)
            {
                Vector3 d = (b - a).normalized;
                Vector3 x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 y = Vector3.Cross(d, x);
                for (int i = 0; i < sides; i++)
                {
                    float p = 2f * Mathf.PI * i / sides;
                    float q = 2f * Mathf.PI * (i + 1) / sides;
                    Vector3 u = x * Mathf.Cos(p) + y * Mathf.Sin(p);
                    Vector3 w = x * Mathf.Cos(q) + y * Mathf.Sin(q);
                    Quad(m, a + u * ra, b + u * rb, b + w * rb, a + w * ra, u + w);
                }
            }

            Vector3 P(int x, int y, int z) => new Vector3(x == 0 ? _lo.x : _hi.x, y == 0 ? _lo.y : _hi.y, z == 0 ? _lo.z : _hi.z);
        }
    }
}
