using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Standing water: the reservoirs. The land cover says where they are and the heights, which are flat there, at what level. A lake gets one level surface
    /// and a bed that falls away from its shore; the land round it is kept above the water (the satellite's heights waver by a metre or two at a shore).
    /// </summary>
    public sealed partial class Lakes
    {
        const int SmallestCells = 25;
        const float Cell = 10f;
        const float Wavers = 1.6f;
        const float Deepest = 16f;
        const float BedSlope = 0.22f;
        const float ShoreAbove = 0.55f;
        const byte WaterCover = LandCoverClass.Water;

        public sealed class Lake
        {
            public float Level { get; set; }
            public List<int> Cells { get; set; } = new List<int>();
        }

        public List<Lake> All { get; } = new List<Lake>();
        readonly WorldRegion _world;
        readonly short[] _lakeAt;
        readonly byte[] _in; // which lake a cell of land cover belongs to (+1), and how many cells it lies from the shore

        public Lakes(WorldRegion world, byte[] cover)
        {
            _world = world;
            int w = world.coverNx;
            int h = world.coverNz;
            _lakeAt = new short[w * h];
            _in = new byte[w * h];
            var seen = new bool[w * h];
            var queue = new Queue<int>();
            FindLakes(cover, w, h, seen, queue);
            // Rings from the shore inwards, then the land beside the water.
            var shore = new List<int>();
            FirstRing(w, h, shore);
            RingsInwards(w, h, shore);
            foreach (Lake lake in All)
            {
                foreach (int c in lake.Cells)
                {
                    if (_in[c] == 0)
                    {
                        _in[c] = 60;
                    }
                }
            }

            // A wall is no shore: the water is as deep before it as in the middle.
            LevelsBehindDams(world);

            float[] ground = world.Heights;
            CutBasins(world, w, h, ground);
        }

        void CutBasins(WorldRegion world, int w, int h, float[] ground)
        {
            for (int z = 0; z < world.nz; z++)
            {
                for (int x = 0; x < world.nx; x++)
                {
                    // A point of the height grid lies on the corner of four cells of cover.
                    int inside = int.MaxValue;
                    short lake = 0;
                    bool all = true;
                    for (int dz = -1; dz <= 0; dz++)
                    {
                        for (int dx = -1; dx <= 0; dx++)
                        {
                            int c = Mathf.Clamp(z + dz, 0, h - 1) * w + Mathf.Clamp(x + dx, 0, w - 1);
                            if (_lakeAt[c] == 0)
                            {
                                all = false;
                            }
                            else
                            {
                                lake = _lakeAt[c];
                                inside = Mathf.Min(inside, _in[c]);
                            }
                        }
                    }

                    int i = z * world.nx + x;
                    if (lake != 0 && all)
                    {
                        ground[i] = All[lake - 1].Level - Mathf.Min(Deepest, 0.5f + inside * Cell * BedSlope);
                        continue;
                    }
                    if (lake == 0)
                    {
                        for (int dz = -3; dz <= 2 && lake == 0; dz++)
                        {
                            for (int dx = -3; dx <= 2 && lake == 0; dx++)
                            {
                                lake = _lakeAt[Mathf.Clamp(z + dz, 0, h - 1) * w + Mathf.Clamp(x + dx, 0, w - 1)];
                            }
                        }
                    }

                    if (lake != 0 && !world.BelowADam(x * world.spacing - world.margin, z * world.spacing - world.margin))
                    {
                        ground[i] = Mathf.Max(ground[i], All[lake - 1].Level + ShoreAbove);
                    }
                }
            }
        }

        void LevelsBehindDams(WorldRegion world)
        {
            if (world.dams != null)
            {
                foreach (Dam dam in world.dams)
                {
                    float l = dam.Length;
                    for (float s = 5f; s < l; s += 5f)
                    {
                        for (float d = 3f; d < 75f; d += 5f)
                        {
                            Vector2 p = dam.Point(s, -d);
                            int c = CellOf(p.x, p.y);
                            if (_lakeAt[c] != 0)
                            {
                                _in[c] = (byte)Mathf.Max(_in[c], Mathf.Min(60f, Mathf.Min(s, l - s) / Cell));
                            }
                        }
                    }
                }
            }
        }

        List<int> RingsInwards(int w, int h, List<int> ring)
        {
            for (byte d = 2; ring.Count > 0 && d < 60; d++)
            {
                var next = new List<int>();
                foreach (int c in ring)
                {
                    foreach (int n in Beside(c, w, h))
                    {
                        if (_lakeAt[n] != 0 && _in[n] == 0)
                        {
                            _in[n] = d;
                            next.Add(n);
                        }
                    }
                }

                ring = next;
            }

            return ring;
        }

        void FirstRing(int w, int h, List<int> ring)
        {
            foreach (Lake lake in All)
            {
                foreach (int c in lake.Cells)
                {
                    foreach (int n in Beside(c, w, h))
                    {
                        if (_lakeAt[n] == 0)
                        {
                            _in[c] = 1;
                            ring.Add(c);
                            break;
                        }
                    }
                }
            }
        }

        void FindLakes(byte[] cover, int w, int h, bool[] seen, Queue<int> queue)
        {
            for (int s = 0; s < cover.Length; s++)
            {
                if (cover[s] != WaterCover || seen[s])
                {
                    continue;
                }

                var cells = new List<int>();
                seen[s] = true;
                queue.Enqueue(s);
                while (queue.Count > 0)
                {
                    int c = queue.Dequeue();
                    cells.Add(c);
                    foreach (int n in Beside(c, w, h))
                    {
                        if (!seen[n] && cover[n] == WaterCover)
                        {
                            seen[n] = true;
                            queue.Enqueue(n);
                        }
                    }
                }
                if (cells.Count < SmallestCells)
                {
                    continue;
                }

                var heights = new List<float>(cells.Count);
                foreach (int c in cells)
                {
                    heights.Add(At(c));
                }

                heights.Sort();
                float low = heights[heights.Count / 10];
                float level = heights[heights.Count / 2];
                if (level - low > Wavers)
                {
                    continue; // it slopes: a river, not a lake
                }

                var lake = new Lake { Level = level, Cells = cells };
                All.Add(lake);
                foreach (int c in cells)
                {
                    _lakeAt[c] = (short)All.Count;
                }
            }
        }

        float At(int cell)
        {
            int x = Mathf.Min(cell % _world.coverNx, _world.nx - 1);
            int z = Mathf.Min(cell / _world.coverNx, _world.nz - 1);
            return _world.Heights[z * _world.nx + x];
        }

        static IEnumerable<int> Beside(int c, int w, int h)
        {
            int x = c % w;
            int z = c / w;
            if (x > 0)
            {
                yield return c - 1;
            }

            if (x < w - 1)
            {
                yield return c + 1;
            }

            if (z > 0)
            {
                yield return c - w;
            }

            if (z < h - 1)
            {
                yield return c + w;
            }
        }

        int CellOf(double x, double z) =>
            Math.Clamp((int)((z + _world.margin) / Cell), 0, _world.coverNz - 1) * _world.coverNx
            + Math.Clamp((int)((x + _world.margin) / Cell), 0, _world.coverNx - 1);

        /// <summary>How far out in a lake a place is, in cells of ten metres from the shore; 0 on land.</summary>
        public int Inside(double x, double z) => _in[CellOf(x, z)];

        /// <summary>The level of the lake at a place, or of one within some thirty metres of it.</summary>
        public float? Level(double x, double z)
        {
            if (_world.BelowADam(x, z))
            {
                return null;
            }

            for (int r = 0; r <= 3; r++)
            {
                for (int dz = -r; dz <= r; dz++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dz)) == r && _lakeAt[CellOf(x + dx * Cell, z + dz * Cell)] is > 0 and var l)
                        {
                            return All[l - 1].Level;
                        }
                    }
                }
            }

            return null;
        }

        /// <summary>The water surfaces of all lakes, for the main scene: always there, near and far, over the squares and over the hills round the
        /// world.</summary>
        public void Create(WorldPlan plan, string gen) => new LakeSurfaces(this, plan, gen).Run();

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
