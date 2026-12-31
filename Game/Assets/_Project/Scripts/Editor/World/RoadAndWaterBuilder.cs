using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>Import step: puts the roads, junctions, road paint, water and bridges into the scene.</summary>
    public static class RoadAndWaterBuilder
    {
        const float PaintLift = 0.02f;
        const float PaintWidth = 0.10f;

        public static void Create(WorldBuild build)
        {
            Material asphalt = MaterialLibrary.Pbr(
                "M_Road_Asphalt",
                "Tar",
                4f,
                new Color(0.33f, 0.33f, 0.34f),
                1f,
                MaterialLibrary.AmbientCG
            );
            Material dirt = MaterialLibrary.Pbr("M_Road_Dirt", "DirtRoad", 3f, new Color(0.92f, 0.82f, 0.74f));
            Transform roads = new GameObject("Roads").transform;
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                foreach (var (from, to) in RoadNetwork.Spans(road, build.InJunction[r]))
                {
                    Run fine = RoadNetwork.Fine(road, from, to, out int[] at);
                    foreach (var (start, end) in build.Own(road, from, to))
                    {
                        Spawn(
                            build,
                            roads,
                            NameOf(road, "Road"),
                            RoadNetwork.Ribbon(fine, at[start - from], at[end - from], road.Way.width, 0f, 0, fine.Count - 1, true),
                            WorldBuild.Paved(road) ? asphalt : dirt,
                            true
                        );
                    }
                }
            }
            CreateJunctions(build, roads, asphalt, dirt);
            RecordCentreLines(build, roads);
            CreateShoulders(build);
            PaintMainRoads(build);
            CreateWater(build);
            CreateBridges(build);
        }

        static string NameOf(Run run, string kind) => string.IsNullOrEmpty(run.Way.name) ? kind + " " + run.Way.id : run.Way.name;

        static GameObject Spawn(WorldBuild build, Transform parent, string name, Mesh mesh, Material material, bool collide)
        {
            var go = new GameObject(name) { isStatic = true };
            go.transform.SetParent(parent, false);
            build.Meshes.Add(mesh, name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (collide)
            {
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
            }

            return go;
        }

        /// <summary>A junction is tarmac if any road at it is; where two earth tracks meet it is earth.</summary>
        static void CreateJunctions(WorldBuild build, Transform roads, Material asphalt, Material dirt)
        {
            // Beside a junction the earth slopes from the tar down to the ground, as along the road (CreateShoulders), and falls away under that.
            Transform skirts = new GameObject("Junction Skirts").transform;
            Material bank = MaterialLibrary.Pbr("M_Road_Bank", "Laterite", 3f, new Color(0.52f, 0.50f, 0.47f));
            for (int j = 0; j < build.Junctions.Count; j++)
            {
                if (build.PatchOf.TryGetValue(j, out JunctionPatch patch))
                {
                    if (!build.Owns(patch.Centre))
                    {
                        continue;
                    }

                    Spawn(build, roads, "Junction", patch.Surface, patch.Tar ? asphalt : dirt, true)
                        .GetComponent<MeshRenderer>()
                        .sharedMaterials = patch.Surface.subMeshCount == 2 ? new[] { asphalt, dirt } : new[] { patch.Tar ? asphalt : dirt };
                    if (patch.Skirt)
                    {
                        Spawn(build, skirts, "Skirt", patch.Skirt, bank, true);
                    }
                }
                else if (build.DiscOf.TryGetValue(j, out Mesh disc))
                {
                    if (!build.Owns(build.Junctions[j].P))
                    {
                        continue;
                    }

                    bool paved = build.Junctions[j].Nodes.Exists(node => WorldBuild.Paved(build.Roads[node.run]));
                    Spawn(build, roads, "Junction (disc)", disc, paved ? asphalt : dirt, true);
                }
            }
            Debug.Log($"IDUKKI_JUNCTIONS {build.Patches.Count} of {build.Junctions.Count} built as one surface");
        }

        /// <summary>Where every road runs, kept with the roads: the test that the tarmac has no holes reads it.</summary>
        static void RecordCentreLines(WorldBuild build, Transform roads)
        {
            var points = new List<Vector3>();
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                for (int i = 0; i < road.Count; i++)
                {
                    if (build.Owns(road.P[i]) && !build.OverWater[r][i])
                    {
                        points.Add(new Vector3(road.P[i].x, road.H[i], road.P[i].y));
                    }
                }
            }
            roads.gameObject.AddComponent<RoadSamples>().Configure(points.ToArray());
        }

        // The lowest ground at a place and a metre before, behind and just outside it: the foot of a shoulder runs straight from one point
        // of the road to the next, and must be in the ground all the way.
        static float LowestRound(WorldBuild build, Vector2 foot, Vector2 along, Vector2 out_)
        {
            float low = build.Ground.Sample(foot + out_ * 0.25f);
            for (int k = -1; k <= 1; k++)
            {
                low = Mathf.Min(low, build.Ground.Sample(foot + along * k));
            }

            return low;
        }

        /// <summary>
        /// The shoulder: a strip of beaten earth from the edge of the tar down to the ground beside it (which lies twelve centimetres lower, so that it never
        /// shows through the tar). A jeep that has slipped off
        /// rolls up it again; before, its wheels stood against a step. (The owner, 2026-12-31: "it needs to blend".)
        /// </summary>
        static void CreateShoulders(WorldBuild build)
        {
            Material earth = MaterialLibrary.Pbr("M_Road_Bank", "Laterite", 3f, new Color(0.52f, 0.50f, 0.47f));
            Transform root = new GameObject("Road Shoulders").transform;
            var others = new RoadPointGrid(build.Roads);
            float[] out_ = { -0.07f, 0.30f, 0.80f, 1.35f };
            float[] down = { 0f, 0.10f, 0.55f, 1f };
            int made = 0;
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                if (!WorldBuild.Paved(road))
                {
                    continue;
                }

                int self = r;
                float half = road.Way.width * 0.5f;
                foreach (var (from, to) in RoadNetwork.Spans(road, build.InJunction[r]))
                {
                    foreach (var (start, end) in build.Own(road, from, to))
                    {
                        foreach (float side in new[] { 1f, -1f })
                        {
                            var v = new List<Vector3>();
                            var uv = new List<Vector2>();
                            var t = new List<int>();
                            int last = -1;
                            for (int i = start; i <= end; i++)
                            {
                                Vector2 along = (road.P[Mathf.Min(road.Count - 1, i + 1)] - road.P[Mathf.Max(0, i - 1)]).normalized;
                                Vector2 across = new Vector2(-along.y, along.x) * side;
                                Vector2 rim = road.P[i] + across * (half + out_[3]);
                                if (build.OverWater[r][i] || InJunction(build, rim) || others.AnotherRoadNear(rim, self))
                                {
                                    last = -1;
                                    continue;
                                }
                                int row = v.Count;
                                float Ragged(int k) =>
                                    k == 0
                                        ? 0f
                                        : (
                                            Mathf.PerlinNoise(
                                                (road.P[i].x + build.Shift.x) * 0.31f + 9f * k,
                                                (road.P[i].y + build.Shift.y) * 0.31f + 5f * side + 20f
                                            ) - 0.5f
                                        ) * 0.28f;
                                Vector2 foot = road.P[i] + across * (half + out_[3] + Ragged(3));
                                float low = Mathf.Clamp(
                                    LowestRound(build, foot, along, across) - 0.03f,
                                    road.H[i] - 0.95f,
                                    road.H[i] - 0.03f
                                ); // where its foot really lies: on a steep bank a hand further out is a hand lower
                                for (int k = 0; k < out_.Length; k++)
                                {
                                    Vector2 p = road.P[i] + across * (half + out_[k] + Ragged(k));
                                    v.Add(new Vector3(p.x, Mathf.Lerp(road.H[i] - 0.015f, low, down[k]), p.y));
                                    uv.Add(p + build.Shift);
                                }
                                if (last >= 0)
                                {
                                    for (int k = 0; k + 1 < out_.Length; k++)
                                    {
                                        int a = last + k;
                                        int b = row + k;
                                        t.AddRange(
                                            side > 0f ? new[] { a, a + 1, b, b, a + 1, b + 1 } : new[] { a, b, a + 1, b, b + 1, a + 1 }
                                        );
                                    }
                                }

                                last = row;
                            }
                            if (t.Count == 0)
                            {
                                continue;
                            }

                            var m = new Mesh
                            {
                                indexFormat =
                                    v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16,
                            };
                            m.SetVertices(v);
                            m.SetUVs(0, uv);
                            m.SetTriangles(t, 0);
                            m.RecalculateNormals();
                            if (m.normals[t[0]].y < 0f)
                            {
                                t.Reverse();
                                m.SetTriangles(t, 0);
                                m.RecalculateNormals();
                            }
                            m.RecalculateTangents();
                            m.RecalculateBounds();
                            Spawn(build, root, "Shoulder " + road.Way.id, m, earth, true);
                            made++;
                        }
                    }
                }
            }
            Debug.Log($"IDUKKI_SHOULDERS {made} strips");
        }

        /// <summary>
        /// Paint, on the main road only (village lanes in Idukki have none): a broken white centre line (3 m marks, 4.5 m gaps) and a solid
        /// line near each edge. Lines stop at junctions and where another road's surface lies over this one.
        /// </summary>
        static void PaintMainRoads(WorldBuild build)
        {
            Material paint = MaterialLibrary.Plain("M_Road_Paint", new Color(0.80f, 0.80f, 0.76f), 0.30f);
            Transform markings = new GameObject("Road Markings").transform;
            var others = new RoadPointGrid(build.Roads);
            int lines = 0;
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                bool main = road.Way.cls is "primary" or "secondary" && road.Way.width >= 6f;
                if (!main)
                {
                    continue;
                }

                int self = r;
                bool NoPaint(Vector2 p) => InJunction(build, p) || others.AnotherRoadNear(p, self);
                float edge = road.Way.width * 0.5f - 0.22f;
                foreach (var (from, to) in RoadNetwork.Spans(road, build.InJunction[r]))
                {
                    Run fine = RoadNetwork.Fine(road, from, to, out _);
                    int start = 0;
                    int end = fine.Count - 1;
                    var stripes = new[]
                    {
                        RoadNetwork.Stripe(fine, start, end, 0f, PaintWidth, 3f, 4.5f, PaintLift, NoPaint, build.Owns),
                        RoadNetwork.Stripe(fine, start, end, edge, PaintWidth, 1f, 0f, PaintLift, NoPaint, build.Owns),
                        RoadNetwork.Stripe(fine, start, end, -edge, PaintWidth, 1f, 0f, PaintLift, NoPaint, build.Owns),
                    };
                    foreach (Mesh stripe in stripes)
                    {
                        if (stripe == null)
                        {
                            continue;
                        }

                        Spawn(build, markings, "Markings " + road.Way.id, stripe, paint, false);
                        lines++;
                    }
                }
            }
            Debug.Log($"IDUKKI_MARKINGS {lines} line meshes");
        }

        static bool InJunction(WorldBuild build, Vector2 p)
        {
            for (int j = 0; j < build.Junctions.Count; j++)
            {
                if (build.PatchOf.TryGetValue(j, out JunctionPatch patch))
                {
                    float reach = patch.Reach + 0.5f;
                    if ((patch.Centre - p).sqrMagnitude < reach * reach && patch.Field.Height(p, 0.2f, out _))
                    {
                        return true;
                    }

                    continue;
                }
                if (build.Absorbed.Contains(j))
                {
                    continue;
                }

                float clear = build.Junctions[j].Width * 0.87f;
                if ((build.Junctions[j].P - p).sqrMagnitude < clear * clear)
                {
                    return true;
                }
            }
            return false;
        }

        static void CreateWater(WorldBuild build)
        {
            Material material = Rivers.Material("M_Water_River", 6f, 0.55f, false);
            Transform root = new GameObject("Water").transform;
            var points = new List<Vector4>();
            foreach (Run water in build.Waters)
            {
                foreach (var (from, to) in RoadNetwork.InsideSpans(water))
                {
                    foreach (var (start, end) in build.Own(water, from, to))
                    {
                        Spawn(
                            build,
                            root,
                            NameOf(water, water.Way.cls),
                            Rivers.Surface(build, water, start, end, from, to),
                            material,
                            false
                        ).layer = Rivers.WaterLayer;
                    }
                }

                for (int i = 0; i < water.Count; i++)
                {
                    if (build.Owns(water.P[i]) && WorldBuild.BedHalf(water, i) > 0f)
                    {
                        points.Add(
                            new Vector4(water.P[i].x, water.H[i], water.P[i].y, WorldBuild.BedHalf(water, i) + WorldBuild.BankReach(water))
                        );
                    }
                }
            }
            root.gameObject.AddComponent<WaterMap>().Configure(points.ToArray());
        }

        static void CreateBridges(WorldBuild build)
        {
            Transform root = new GameObject("Bridges").transform;
            Material concrete = MaterialLibrary.Pbr("M_Bridge_Concrete", "WornConcrete", 2.5f, new Color(0.86f, 0.85f, 0.82f));
            foreach (Crossing crossing in build.Crossings)
            {
                Run road = build.Roads[crossing.Run];
                if (!build.Owns(road.P[(crossing.Start + crossing.End) / 2]))
                {
                    continue;
                }

                string name = (crossing.River ? "Bridge " : "Culvert ") + road.Way.id;
                GameObject bridge = Spawn(build, root, name, RoadNetwork.Bridge(road, crossing, build.Ground), concrete, true);
                bridge.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
                if (!crossing.River)
                {
                    continue;
                }

                Mesh wall = RoadNetwork.Bridge(road, crossing, build.Ground, true);
                build.Meshes.Add(wall, name + " Solid");
                bridge.GetComponent<MeshCollider>().sharedMesh = wall;
                Spawn(
                    build,
                    bridge.transform,
                    "Joints",
                    RoadNetwork.BridgeJoints(road, crossing),
                    MaterialLibrary.Plain("M_Bridge_Joint", new Color(0.018f, 0.018f, 0.018f), 0.35f),
                    false
                );
            }
        }

        /// <summary>Every point of every road in a grid of eight-metre cells, to find quickly whether another road passes close by.</summary>
        sealed class RoadPointGrid
        {
            const float Cell = 8f;
            const float Margin = 4f;
            readonly Dictionary<(int, int), List<(Vector2 p, int road, float half)>> _cells =
                new Dictionary<(int, int), List<(Vector2, int, float)>>();

            public RoadPointGrid(List<Run> roads)
            {
                for (int r = 0; r < roads.Count; r++)
                {
                    foreach (Vector2 p in roads[r].P)
                    {
                        (int, int) key = (Index(p.x), Index(p.y));
                        if (!_cells.TryGetValue(key, out var points))
                        {
                            _cells[key] = points = new List<(Vector2, int, float)>();
                        }

                        points.Add((p, r, roads[r].Way.width * 0.5f));
                    }
                }
            }

            static int Index(float metres) => Mathf.FloorToInt(metres / Cell);

            public bool AnotherRoadNear(Vector2 p, int self)
            {
                int cx = Index(p.x);
                int cy = Index(p.y);
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (!_cells.TryGetValue((cx + dx, cy + dy), out var points))
                        {
                            continue;
                        }

                        foreach ((Vector2 q, int road, float half) in points)
                        {
                            if (road != self && (q - p).sqrMagnitude < (half + Margin) * (half + Margin))
                            {
                                return true;
                            }
                        }
                    }
                }

                return false;
            }
        }
    }
}
