using System.Collections.Generic;
using Idukki.Planning;
using OpenWorld.World;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>The surfaces of the lakes (<see cref="Lakes"/>), each one level sheet, out to where they reach past the edge of the world.</summary>
    public sealed class LakeSurfaces
    {
        readonly Lakes _lakes;
        readonly WorldPlan _plan;
        readonly string _gen;
        Transform _root;
        Material _water;

        public LakeSurfaces(Lakes lakes, WorldPlan plan, string gen)
        {
            _lakes = lakes;
            _plan = plan;
            _gen = gen;
        }

        public void Run()
        {
            NearLakes();
            FarLakes();
        }

        void NearLakes()
        {
            _root = new GameObject("Lakes").transform;
            _water = Rivers.Material("M_Water_Lake", 9f, 0.6f, true);
            var points = new List<Vector4>();
            int w = _lakes.World.coverNx;
            int h = _lakes.World.coverNz;
            int number = 0;
            foreach (Lakes.Lake lake in _lakes.All)
            {
                LayLake(lake, w, h, ref number, points);
            }
            _root.gameObject.AddComponent<WaterMap>().Configure(points.ToArray(), true);
        }

        void LayLake(Lakes.Lake lake, int w, int h, ref int number, List<Vector4> points)
        {
            var wet = new HashSet<int>(lake.Cells);
            var spread = new HashSet<int>(wet);
            SpreadToTheShore(lake, w, h, spread);

            var strips = new List<Rect>();
            var rows = new SortedDictionary<int, List<int>>();
            foreach (int c in spread)
            {
                if (!rows.TryGetValue(c / w, out var row))
                {
                    rows[c / w] = row = new List<int>();
                }

                row.Add(c % w);
            }
            LayRows(strips, rows);
            Surface(_root, $"Lake {++number} at {_lakes.World.minHeight + lake.Level:0} m", strips, lake.Level, _plan, _water, _gen);
            foreach (int c in wet)
            {
                if ((c % w) % 2 == 0 && (c / w) % 2 == 0)
                {
                    Vector3 at = _plan.ToScene(
                        new Vector2((c % w + 1f) * Lakes.Cell - _lakes.World.margin, (c / w + 1f) * Lakes.Cell - _lakes.World.margin),
                        lake.Level
                    );
                    points.Add(new Vector4(at.x, at.y, at.z, 15f));
                }
            }
        }

        void LayRows(List<Rect> strips, SortedDictionary<int, List<int>> rows)
        {
            foreach (var row in rows)
            {
                row.Value.Sort();
                int from = row.Value[0];
                int last = from;
                void End() =>
                    strips.Add(
                        new Rect(
                            from * Lakes.Cell - _lakes.World.margin,
                            row.Key * Lakes.Cell - _lakes.World.margin,
                            (last - from + 1) * Lakes.Cell,
                            Lakes.Cell
                        )
                    );
                foreach (int x in row.Value)
                {
                    if (x > last + 1)
                    {
                        End();
                        from = x;
                    }
                    last = x;
                }
                End();
            }
        }

        void SpreadToTheShore(Lakes.Lake lake, int w, int h, HashSet<int> spread)
        {
            foreach (int c in lake.Cells)
            {
                if (_lakes.AtTheShore(c))
                {
                    for (int dz = -2; dz <= 2; dz++)
                    {
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            int x = c % w + dx;
                            int z = c / w + dz;
                            if (
                                x >= 0
                                && z >= 0
                                && x < w
                                && z < h
                                && !_lakes.World.BelowADam(
                                    (x + 0.5) * Lakes.Cell - _lakes.World.margin,
                                    (z + 0.5) * Lakes.Cell - _lakes.World.margin
                                )
                            )
                            {
                                spread.Add(z * w + x);
                            }
                        } // its edge is buried in the shore
                    }
                }
            }
        }

        void FarLakes()
        {
            // The same reservoirs where they reach past the edge of the world.
            (float[,] heights, byte[,] cover) = _lakes.World.ReadFar();
            int res = _lakes.World.farRes;
            float sx = (_lakes.World.SizeX + 2f * _lakes.World.around) / (res - 1);
            float sz = (_lakes.World.SizeZ + 2f * _lakes.World.around) / (res - 1);
            foreach (Lakes.Lake lake in _lakes.All)
            {
                LayFarLake(lake, res, sx, sz, cover, heights);
            }
        }

        void LayFarLake(Lakes.Lake lake, int res, float sx, float sz, byte[,] cover, float[,] heights)
        {
            if (lake.Cells.Count < 1000)
            {
                return;
            }

            var strips = new List<Rect>();
            for (int z = 0; z < res; z++)
            {
                int from = -1;
                for (int x = 0; x <= res; x++)
                {
                    float wx = x * sx - _lakes.World.around;
                    float wz = z * sz - _lakes.World.around;
                    bool wet =
                        x < res
                        && cover[z, x] == LandCoverClass.Water
                        && Mathf.Abs(heights[z, x] - lake.Level) < 4f
                        && !(wx > -100f && wz > -100f && wx < _lakes.World.SizeX + 100f && wz < _lakes.World.SizeZ + 100f);
                    if (wet && from < 0)
                    {
                        from = x;
                    }
                    else if (!wet && from >= 0)
                    {
                        strips.Add(new Rect(from * sx - _lakes.World.around - sx * 0.5f, wz - sz * 0.5f, (x - from) * sx, sz));
                        from = -1;
                    }
                }
            }
            if (strips.Count > 0)
            {
                Surface(
                    _root,
                    $"Lake at {_lakes.World.minHeight + lake.Level:0} m, beyond the edge",
                    strips,
                    lake.Level + 0.4f,
                    _plan,
                    _water,
                    _gen
                );
            }
        }

        static void Surface(Transform root, string name, List<Rect> strips, float level, WorldPlan plan, Material water, string gen)
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            foreach (Rect r in strips)
            {
                int o = v.Count;
                foreach (
                    Vector2 p in new[]
                    {
                        new Vector2(r.xMin, r.yMin),
                        new Vector2(r.xMin, r.yMax),
                        new Vector2(r.xMax, r.yMax),
                        new Vector2(r.xMax, r.yMin),
                    }
                )
                {
                    v.Add(plan.ToScene(p, level));
                    uv.Add(p);
                }
                t.AddRange(new[] { o, o + 1, o + 2, o, o + 2, o + 3 });
            }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            string folder = gen + "/Lakes";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(gen, "Lakes");
            }

            AssetDatabase.CreateAsset(mesh, $"{folder}/{name.Replace(",", "")}.asset");
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.isStatic = true;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = water;
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
