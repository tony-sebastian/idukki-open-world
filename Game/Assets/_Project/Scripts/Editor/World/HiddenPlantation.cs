using System;
using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// A marijuana plantation somewhere in the forest (the owner's wish): a clearing far from every road, rows of plants, a camp under a tarpaulin. It is
    /// scenery to be come upon. No sign
    /// points to it, and the map does not show it to the player. There is one, always at the same place, found from the map itself: deep in trees, away from
    /// roads and water, on ground that is not too steep.
    /// </summary>
    public static class HiddenPlantation
    {
        public const float Clearing = 24f;
        const float Step = 96f;
        const float FromRoads = 240f;
        const float Furthest = 9000f;

        /// <summary>Its middle, in metres of the world.</summary>
        public static Vector2? Find(WorldPlan plan)
        {
            WorldRegion r = plan.Region;
            var near = new HashSet<(int, int)>();
            foreach (Run road in plan.Roads)
            {
                for (int i = 0; i < road.Count; i += 8)
                {
                    near.Add(((int)(road.P[i].x / 60f), (int)(road.P[i].y / 60f)));
                }
            }

            bool RoadWithin(Vector2 p, float reach)
            {
                int n = Mathf.CeilToInt(reach / 60f);
                int x = (int)(p.x / 60f);
                int z = (int)(p.y / 60f);
                for (int i = -n; i <= n; i++)
                {
                    for (int j = -n; j <= n; j++)
                    {
                        if (near.Contains((x + i, z + j)))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
            Vector2 start = plan.Start;
            Vector2[] edge = WorldRegion.Points(r.edge);
            Vector2? best = null;
            float score = float.MinValue;
            for (float z = start.y - Furthest; z < start.y + Furthest; z += Step)
            {
                for (float x = start.x - Furthest; x < start.x + Furthest; x += Step)
                {
                    if (x < 200f || z < 200f || x > r.SizeX - 200f || z > r.SizeZ - 200f)
                    {
                        continue;
                    }

                    int tx = (int)(x / r.tile);
                    int tz = (int)(z / r.tile);
                    if (
                        !r.Has(tx, tz)
                        || Mathf.Min(x - tx * r.tile, z - tz * r.tile) < 60f
                        || Mathf.Max(x - tx * r.tile, z - tz * r.tile) > r.tile - 60f
                    )
                    {
                        continue;
                    }

                    float slope = r.SlopeDegrees(x, z);
                    if (slope > 17f || r.Lakes.Inside(x, z) > 0)
                    {
                        continue;
                    }

                    int trees = 0;
                    for (int i = -4; i <= 4; i++)
                    {
                        for (int j = -4; j <= 4; j++)
                        {
                            if (r.Cover(x + i * 20f, z + j * 20f) == LandCoverClass.Trees)
                            {
                                trees++;
                            }
                        }
                    }

                    if (trees < 74)
                    {
                        continue;
                    }

                    var p = new Vector2(x, z);
                    if (RoadWithin(p, FromRoads) || edge.Length > 2 && WorldEdge.Inside(edge, p) < 150f)
                    {
                        continue;
                    }

                    float s = trees * 0.4f - slope - Vector2.Distance(p, start) * 0.004f;
                    if (s > score)
                    {
                        score = s;
                        best = p;
                    }
                }
            }

            return best;
        }

        /// <summary>Rows of plants, with gaps, and room for the camp at one side.</summary>
        public static void Plant(WorldBuild build, Vector2 middle, Action<string, Vector2> add, Func<float> chance)
        {
            Vector2 camp = CampAt(build, middle);
            for (float z = -16f; z <= 16f; z += 1.9f)
            {
                for (float x = -20f; x <= 20f; x += 1.35f)
                {
                    var o = new Vector2(x + (chance() - 0.5f) * 0.5f, z + (chance() - 0.5f) * 0.35f);
                    if (new Vector2(o.x / 20f, o.y / 16f).magnitude > 0.96f || (middle + o - camp).magnitude < 5f || chance() < 0.07f)
                    {
                        continue;
                    }

                    add("Plant_Cannabis_A", middle + o);
                }
            }
        }

        // The levellest spot along the edge.
        static Vector2 CampAt(WorldBuild build, Vector2 middle)
        {
            Vector2 best = middle;
            float least = float.MaxValue;
            for (int k = 0; k < 24; k++)
            {
                float a = k * Mathf.PI / 12f;
                Vector2 p = middle + new Vector2(Mathf.Cos(a) * 15f, Mathf.Sin(a) * 12f);
                float s =
                    build.Ground.SlopeDegrees(p)
                    + build.Ground.SlopeDegrees(p + Vector2.right * 1.5f)
                    + build.Ground.SlopeDegrees(p + Vector2.up * 1.5f);
                if (s < least)
                {
                    least = s;
                    best = p;
                }
            }
            return best;
        }

        /// <summary>The camp, and the place marked for the checking teleport.</summary>
        public static void Build(WorldBuild build)
        {
            if (build.Hidden is not { } middle)
            {
                return;
            }

            Vector2 p = CampAt(build, middle);
            var root = new GameObject("Hidden Plantation").transform;
            root.position = new Vector3(p.x, build.Ground.Sample(p), p.y);
            root.rotation = Quaternion.Euler(0f, 220f, 0f);
            Renderer draw = Bazaar.Model(root, "Camp");
            var group = root.gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(0.03f, new[] { draw }) });
            group.RecalculateBounds();
        }
    }
}
