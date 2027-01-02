using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class FestivalGround
    {
        sealed class PaperStrings
        {
            const int Parts = 22;
            readonly WorldBuild _build;
            readonly Transform _parent;
            readonly Run _road;
            readonly int _middle;
            readonly float _found;
            readonly float _half;
            Color[] _papers;
            string[] _names;
            List<Vector3> _v;
            List<Vector2> _uv;
            List<int>[] _t;
            List<(Vector3, float)> _colliders;
            int _strings;

            public PaperStrings(WorldBuild build, Transform parent, Run road, int middle, float found, float half)
            {
                _build = build;
                _parent = parent;
                _road = road;
                _middle = middle;
                _found = found;
                _half = half;
            }

            public void Run()
            {
                HangAll();
                MakeMesh();
            }

            void HangAll()
            {
                _papers = new Color[]
                {
                    new Color(0.78f, 0.06f, 0.07f),
                    new Color(0.95f, 0.70f, 0.04f),
                    new Color(0.04f, 0.42f, 0.16f),
                    new Color(0.05f, 0.20f, 0.62f),
                    new Color(0.90f, 0.88f, 0.84f),
                    new Color(0.80f, 0.12f, 0.46f),
                };
                _names = new string[] { "Red", "Yellow", "Green", "Blue", "White", "Pink" };
                _v = new List<Vector3>();
                _uv = new List<Vector2>();
                _t = new List<int>[8];
                for (int i = 0; i < 8; i++)
                {
                    _t[i] = new List<int>();
                }
                _colliders = new List<(Vector3, float)>();
                _strings = 0;
                for (int k = -3; k <= 3; k++)
                {
                    HangString(k);
                }
            }

            void HangString(int k)
            {
                float off = _found + (k + 0.5f) * StringEvery + (k >= 0 ? 1.3f : -1.3f);
                if (!Along(_road, _middle, off, out Vector2 p, out float h, out Vector2 way))
                {
                    return;
                }

                Vector2 o = new Vector2(way.y, -way.x);
                var tops = new Vector3[2];
                bool ok = true;
                for (int s = 0; s < 2; s++)
                {
                    Vector2 q = p + o * ((s == 0 ? 1f : -1f) * (_half + 0.95f));
                    if (
                        !Floor(q, h, out Vector3 foot)
                        || Mathf.Abs(foot.y - h) > 1.2f
                        || !Clear(foot, 0.22f, 3.5f)
                        || Roadside.Beside(_build, _build.Roads.IndexOf(_road), q, 0.5f)
                    )
                    {
                        ok = false;
                        break;
                    }
                    tops[s] = new Vector3(q.x, h + Pole, q.y);
                }
                if (!ok)
                {
                    return;
                }

                _strings++;
                foreach (Vector3 top in tops)
                {
                    Vector3 foot = new Vector3(top.x, h - 0.8f, top.z);
                    Tube(6, foot, top, 0.062f, 0.045f, 9);
                    Tube(0, top, top + Vector3.up * 0.28f, 0.05f, 0.012f, 6);
                    _colliders.Add((foot, Pole + 0.8f));
                }
                var rnd = new System.Random(k + 91);
                for (int i = 0; i < Parts; i++)
                {
                    HangPaper(i, tops, k, way, rnd);
                }
            }

            void HangPaper(int i, Vector3[] tops, int k, Vector2 way, System.Random rnd)
            {
                Vector3 a = On(i / (float)Parts, tops);
                Vector3 b = On((i + 1f) / Parts, tops);
                Tube(7, a, b, 0.006f, 0.006f, 3);
                int m = (i + k + 6) % 6;
                Vector3 blow = new Vector3(way.x, 0f, way.y) * (0.03f + 0.10f * (float)rnd.NextDouble());
                Vector3 a1 = Vector3.Lerp(a, b, 0.08f);
                Vector3 b1 = Vector3.Lerp(a, b, 0.92f);
                Vector3 c = (a + b) * 0.5f + Vector3.down * 0.34f + blow;
                Vector3 mid = (a1 + b1) * 0.5f + Vector3.down * 0.13f + blow * 0.9f;
                foreach (bool back in new[] { false, true })
                {
                    if (back)
                    {
                        Quad(m, a1, mid, b1, b1);
                        Quad(m, a1, c, mid, mid);
                        Quad(m, mid, c, b1, b1);
                    }
                    else
                    {
                        Quad(m, a1, b1, mid, mid);
                        Quad(m, a1, mid, c, c);
                        Quad(m, mid, b1, c, c);
                    }
                }
            }

            static Vector3 On(float x, Vector3[] tops) =>
                Vector3.Lerp(tops[0], tops[1], x) + Vector3.down * (0.12f + Sag * 4f * x * (1f - x));

            void MakeMesh()
            {
                if (_strings == 0)
                {
                    return;
                }

                var mesh = new Mesh { indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(_v);
                mesh.SetUVs(0, _uv);
                mesh.subMeshCount = 8;
                for (int i = 0; i < 8; i++)
                {
                    mesh.SetTriangles(_t[i], i);
                }

                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                _build.Meshes.Add(mesh, "Festival Flags");
                var go = new GameObject("Flags");
                go.transform.SetParent(_parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = go.AddComponent<MeshRenderer>();
                draw.sharedMaterials = _papers
                    .Select((c, i) => MaterialLibrary.Plain("M_Paper_" + _names[i], c, 0.25f))
                    .Append(MaterialLibrary.Plain("M_Arecanut_Pole", new Color(0.50f, 0.47f, 0.40f), 0.2f))
                    .Append(MaterialLibrary.Plain("M_Festival_Cord", new Color(0.55f, 0.52f, 0.46f), 0.15f))
                    .ToArray();
                draw.shadowCastingMode = ShadowCastingMode.On;
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.05f, new Renderer[] { draw }) });
                lod.RecalculateBounds();
                foreach ((Vector3 foot, float high) in _colliders)
                {
                    var c = go.AddComponent<CapsuleCollider>();
                    c.center = foot + Vector3.up * high * 0.5f;
                    c.height = high;
                    c.radius = 0.07f;
                }
            }

            void Quad(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int o = _v.Count;
                _v.AddRange(new[] { a, b, c, d });
                _uv.AddRange(new[] { Vector2.zero, Vector2.up, Vector2.one, Vector2.right });
                _t[m].AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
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
                    Quad(m, a + u * ra, b + u * rb, b + w * rb, a + w * ra);
                }
            }
        }
    }
}
