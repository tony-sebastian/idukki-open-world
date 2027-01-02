using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>Where the hidden plantation lies: deep in trees, away from roads, water and the edge, on ground that is not too steep. Found from the map
    /// itself, so always at the same place.</summary>
    public static class PlantationPlace
    {
        public const float Clearing = 24f;
        const float Step = 96f;
        const float FromRoads = 240f;
        const float Furthest = 9000f;

        /// <summary>Its middle, in metres of the world.</summary>
        public static Vector2? Find(WorldPlan plan) => new Search(plan).Run();

        sealed class Search
        {
            readonly WorldPlan _plan;
            HashSet<(int, int)> _near;

            public Search(WorldPlan plan)
            {
                _plan = plan;
            }

            public Vector2? Run()
            {
                return Look();
            }

            Vector2? Look()
            {
                WorldRegion r = _plan.Region;
                _near = new HashSet<(int, int)>();
                foreach (Run road in _plan.Roads)
                {
                    for (int i = 0; i < road.Count; i += 8)
                    {
                        _near.Add(((int)(road.P[i].x / 60f), (int)(road.P[i].y / 60f)));
                    }
                }
                Vector2 start = _plan.Start;
                Vector2[] edge = WorldRegion.Points(r.edge);
                Vector2? best = null;
                float score = float.MinValue;
                for (float z = start.y - Furthest; z < start.y + Furthest; z += Step)
                {
                    for (float x = start.x - Furthest; x < start.x + Furthest; x += Step)
                    {
                        Weigh(x, z, r, edge, start, ref score, ref best);
                    }
                }

                return best;
            }

            void Weigh(float x, float z, WorldRegion r, Vector2[] edge, Vector2 start, ref float score, ref Vector2? best)
            {
                if (x < 200f || z < 200f || x > r.SizeX - 200f || z > r.SizeZ - 200f)
                {
                    return;
                }

                int tx = (int)(x / r.tile);
                int tz = (int)(z / r.tile);
                if (
                    !r.Has(tx, tz)
                    || Mathf.Min(x - tx * r.tile, z - tz * r.tile) < 60f
                    || Mathf.Max(x - tx * r.tile, z - tz * r.tile) > r.tile - 60f
                )
                {
                    return;
                }

                float slope = r.SlopeDegrees(x, z);
                if (slope > 17f || r.Lakes.Inside(x, z) > 0)
                {
                    return;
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
                    return;
                }

                var p = new Vector2(x, z);
                if (RoadWithin(p, FromRoads) || edge.Length > 2 && Outline.Inside(edge, p) < 150f)
                {
                    return;
                }

                float s = trees * 0.4f - slope - Vector2.Distance(p, start) * 0.004f;
                if (s > score)
                {
                    score = s;
                    best = p;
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
                        if (_near.Contains((x + i, z + j)))
                        {
                            return true;
                        }
                    }
                }

                return false;
            }
        }
    }
}
