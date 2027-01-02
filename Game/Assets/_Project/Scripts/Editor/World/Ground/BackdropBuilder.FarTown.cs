using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    public static partial class BackdropBuilder
    {
        sealed class FarTown
        {
            readonly WorldPlan _plan;
            readonly int _tx;
            readonly int _tz;
            readonly GameObject _standIn;
            List<Vector3> _v;
            List<Vector3> _n;
            List<Color> _c;
            List<int> _t;

            public FarTown(WorldPlan plan, int tx, int tz, GameObject standIn)
            {
                _plan = plan;
                _tx = tx;
                _tz = tz;
                _standIn = standIn;
            }

            public void Run()
            {
                if (!BuildHouses())
                {
                    return;
                }
                MakeMesh();
            }

            bool BuildHouses()
            {
                if (!_standIn || !_plan.Houses.TryGetValue((_tx, _tz), out var houses) || houses.Count == 0)
                {
                    return false;
                }

                _v = new List<Vector3>();
                _n = new List<Vector3>();
                _c = new List<Color>();
                _t = new List<int>();
                Color[] walls =
                {
                    new Color(0.80f, 0.74f, 0.60f),
                    new Color(0.72f, 0.60f, 0.40f),
                    new Color(0.62f, 0.72f, 0.66f),
                    new Color(0.82f, 0.80f, 0.76f),
                    new Color(0.70f, 0.50f, 0.42f),
                    new Color(0.60f, 0.68f, 0.76f),
                };
                Color[] roofs = { new Color(0.42f, 0.16f, 0.09f), new Color(0.36f, 0.15f, 0.10f), new Color(0.48f, 0.21f, 0.12f) };
                Color slab = new Color(0.45f, 0.44f, 0.42f);
                foreach (Site s in houses)
                {
                    BuildHouse(s, walls, roofs, slab);
                }

                return true;
            }

            void BuildHouse(Site s, Color[] walls, Color[] roofs, Color slab)
            {
                Vector3 at = _plan.ToScene(s.P, s.PadHeight) - _standIn.transform.position;
                Quaternion turn = Quaternion.Euler(0f, s.Yaw, 0f);
                float w = s.Width * 0.5f;
                float d = s.Depth * 0.5f;
                float h = Mathf.Max(1, s.Storeys) * 3.1f;
                float top = s.Shop || s.Storeys > 1 ? h + 0.5f : h;
                float ridge = top + s.Depth * 0.24f;
                int pick = s.Seed & 0xffff;
                Color wall = walls[pick % walls.Length];
                Color roof = roofs[pick % roofs.Length];
                Vector3 P(float x, float y, float z) => at + turn * new Vector3(x, y, z);
                Vector3 a = P(-w, -4f, -d);
                Vector3 b = P(w, -4f, -d);
                Vector3 e = P(w, -4f, d);
                Vector3 f = P(-w, -4f, d);
                Vector3 a1 = P(-w, top, -d);
                Vector3 b1 = P(w, top, -d);
                Vector3 e1 = P(w, top, d);
                Vector3 f1 = P(-w, top, d);
                Face(wall, a, a1, b1, b);
                Face(wall, b, b1, e1, e);
                Face(wall, e, e1, f1, f);
                Face(wall, f, f1, a1, a);
                if (s.Shop || s.Storeys > 1)
                {
                    Face(slab, a1, f1, e1, b1);
                }
                else
                {
                    float o = 0.6f;
                    Vector3 r0 = P(-w - o, ridge, 0f);
                    Vector3 r1 = P(w + o, ridge, 0f);
                    Vector3 a2 = P(-w - o, top - 0.2f, -d - o);
                    Vector3 b2 = P(w + o, top - 0.2f, -d - o);
                    Vector3 e2 = P(w + o, top - 0.2f, d + o);
                    Vector3 f2 = P(-w - o, top - 0.2f, d + o);
                    Face(roof, a2, r0, r1, b2);
                    Face(roof, e2, r1, r0, f2);
                    Face(wall, a1, f1, r0);
                    Face(wall, e1, b1, r1);
                }
            }

            void MakeMesh()
            {
                var mesh = new Mesh
                {
                    name = $"SM_FarTown_{_tx}_{_tz}",
                    indexFormat = _v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16,
                };
                mesh.SetVertices(_v);
                mesh.SetNormals(_n);
                mesh.SetColors(_c);
                mesh.SetTriangles(_t, 0);
                mesh.RecalculateBounds();
                AssetDatabase.CreateAsset(mesh, $"{WorldBuild.Gen}/Tiles/{mesh.name}.asset");
                var go = new GameObject("Houses") { isStatic = true };
                go.transform.SetParent(_standIn.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = go.AddComponent<MeshRenderer>();
                draw.shadowCastingMode = ShadowCastingMode.Off;
                draw.sharedMaterial = MaterialLibrary.Save(
                    new Material(MaterialLibrary.Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/FarTown.shader")),
                    "M_Far_Town"
                );
            }

            void Face(Color paint, params Vector3[] p)
            {
                int i = _v.Count;
                Vector3 normal = Vector3.Cross(p[1] - p[0], p[2] - p[0]).normalized;
                foreach (Vector3 q in p)
                {
                    _v.Add(q);
                    _n.Add(normal);
                    _c.Add(paint);
                }
                for (int k = 2; k < p.Length; k++)
                {
                    _t.AddRange(new[] { i, i + k - 1, i + k });
                }
            }
        }
    }
}
