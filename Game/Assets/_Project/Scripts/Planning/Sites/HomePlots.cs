using System;
using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>The houses the player can own: which there are, and for each the most level plot beside a road.</summary>
    public static class HomePlots
    {
        // The plot in the model's own space: the house stands at the origin, the gateway is this far in front, and the walls run this far out.
        public const float Gate = 12.2f;
        public const float HalfWidth = 8f;
        public const float Back = 4.5f;
        public const float BesideRoad = 1.6f;

        /// <summary>The houses of a region: his own by the hamlet, and those for sale beside places the map names.</summary>
        public static List<WantedHome> ForRegion(WorldWindow build)
        {
            var all = new List<WantedHome>();
            WorldPlan plan = build.Plan;
            Vector2 Village(string name)
            {
                var v = plan.Villages.Find(x => x.name == name);
                return v.name == null ? new Vector2(-9999f, -9999f) : v.at;
            }
            all.AddRange(Listed(plan, plan.Start));
            all.Add(
                new(
                    "House in Elathottam",
                    Village("Elathottam"),
                    30f,
                    900f,
                    450000,
                    new Color(0.92f, 0.47f, 0.36f),
                    new Color(0.98f, 0.93f, 0.80f)
                )
            );
            all.Add(
                new(
                    "House in Vadakkumala",
                    Village("Vadakkumala"),
                    30f,
                    900f,
                    2200000,
                    new Color(0.42f, 0.34f, 0.66f),
                    new Color(0.94f, 0.78f, 0.30f)
                )
            );
            // Only those of this tile, in the window's own metres.
            var here = new List<WantedHome>();
            foreach (WantedHome w in all)
            {
                if (build.Owns(build.Local(w.Near)))
                {
                    here.Add(new WantedHome(w.Name, build.Local(w.Near), w.From, w.To, w.Price, w.Paint, w.Band));
                }
            }

            return here;
        }

        static List<WantedHome> Listed(WorldPlan plan, Vector2 hamlet)
        {
            WorldRegion data = plan.Region;
            var wanted = new List<WantedHome>
            {
                new("Your house", hamlet, 40f, 420f, 0, new Color(0.30f, 0.82f, 0.76f), new Color(0.46f, 0.08f, 0.12f)),
            };
            foreach (Building b in data.buildings)
            {
                if (b.name != null && b.name.StartsWith("Vyjayanthy", StringComparison.Ordinal))
                {
                    wanted.Add(
                        new(
                            "House by the club",
                            new Vector2(b.pts[0], b.pts[1]),
                            20f,
                            420f,
                            450000,
                            new Color(0.95f, 0.72f, 0.24f),
                            new Color(0.13f, 0.25f, 0.48f)
                        )
                    );
                }
            }

            return wanted;
        }

        /// <summary>
        /// The most level plot for a house: beside a road that is not steep there, away from water and other roads, needing the least earth
        /// moved. Null if the distance asked for has none.
        /// </summary>
        public static Site? FindPlot(WantedHome wanted, WorldWindow build, List<Site> taken) => new PlotSearch(wanted, build, taken).Run();

        /// <summary>Levels the whole plot, not just the ground under the house.</summary>
        public static void StampPlot(HeightField ground, ProximityGrid houses, Site site, float near)
        {
            Quaternion turn = Quaternion.Euler(0f, site.Yaw, 0f);
            for (float x = -HalfWidth + 1f; x <= HalfWidth - 1f + 0.01f; x += 3.5f)
            {
                for (float z = -Back + 1f; z <= Gate + 0.01f; z += 3f)
                {
                    Vector3 off = turn * new Vector3(x, 0f, z);
                    var q = new Vector2(site.P.x + off.x, site.P.y + off.z);
                    ground.Stamp(q, site.PadHeight, 3f, 6f);
                    houses.Stamp(q, near);
                }
            }
        }

        sealed class PlotSearch
        {
            readonly WantedHome _wanted;
            readonly WorldWindow _build;
            readonly List<Site> _taken;

            public PlotSearch(WantedHome wanted, WorldWindow build, List<Site> taken)
            {
                _wanted = wanted;
                _build = build;
                _taken = taken;
            }

            public Site? Run()
            {
                return Look();
            }

            Site? Look()
            {
                List<Run> roads = _build.Roads;
                HeightField ground = _build.Ground;
                Zones road = _build.Road;
                ProximityGrid water = _build.WaterNear;
                Rect core = _build.Core;
                Site? best = null;
                float bestScore = 9f;
                foreach (Run r in roads)
                {
                    LookAlong(r, core, water, ground, road, ref bestScore, ref best);
                }
                return best;
            }

            void LookAlong(Run r, Rect core, ProximityGrid water, HeightField ground, Zones road, ref float bestScore, ref Site? best)
            {
                if (r.Way.bridge || r.Way.width < 3f || r.Way.cls is "path" or "steps" or "track")
                {
                    return;
                }

                for (int i = 8; i < r.Count - 8; i += 2)
                {
                    LookAt(r, i, core, water, ground, road, ref bestScore, ref best);
                }
            }

            /// <summary>How far the ground of a plot is from level, in metres on average; below nothing where no house can stand.</summary>
            static float EarthToMove(
                Vector2 p,
                Vector2 right,
                Vector2 toRoad,
                float level,
                Rect core,
                ProximityGrid water,
                HeightField ground,
                Zones road
            )
            {
                float moved = 0f;
                int n = 0;
                for (float x = -HalfWidth; x <= HalfWidth; x += 2f)
                {
                    for (float z = -Back; z <= Gate; z += 2f)
                    {
                        Vector2 q = p + right * x + toRoad * z;
                        bool inside = q.x >= core.xMin + 14f && q.y >= core.yMin + 14f && q.x <= core.xMax - 14f && q.y <= core.yMax - 14f;
                        int cx = Mathf.RoundToInt(q.x / ground.Cx);
                        int cz = Mathf.RoundToInt(q.y / ground.Cz);
                        if (!inside || water.Distance(q) < 9f || (z < Gate - 1.5f && road.Covers(cz, cx, 0.3f)))
                        {
                            return -1f;
                        }

                        moved += Mathf.Abs(ground.Sample(q) - level);
                        n++;
                    }
                }
                return moved / n;
            }

            void LookAt(Run r, int i, Rect core, ProximityGrid water, HeightField ground, Zones road, ref float bestScore, ref Site? best)
            {
                float away = Vector2.Distance(r.P[i], _wanted.Near);
                if (!r.Inside[i - 8] || !r.Inside[i + 8] || away < _wanted.From || away > _wanted.To)
                {
                    return;
                }

                float grade = Mathf.Abs(r.H[i + 8] - r.H[i - 8]) / Mathf.Max(1f, Vector2.Distance(r.P[i + 8], r.P[i - 8]));
                if (grade > 0.09f)
                {
                    return;
                }

                Vector2 along = (r.P[i + 1] - r.P[i - 1]).normalized;
                Vector2 across = new Vector2(-along.y, along.x);
                foreach (float side in new[] { 1f, -1f })
                {
                    Vector2 toRoad = -across * side;
                    Vector2 p = r.P[i] - toRoad * (r.Way.width * 0.5f + BesideRoad + Gate);
                    Vector2 right = new Vector2(toRoad.y, -toRoad.x);
                    float level = r.H[i] + 0.1f;
                    float moved = EarthToMove(p, right, toRoad, level, core, water, ground, road);
                    if (moved < 0f || _taken.Exists(s => Vector2.Distance(s.P, p) < 34f))
                    {
                        continue;
                    }

                    float score = moved * 2f + grade * 20f + away * 0.004f;
                    if (score >= bestScore)
                    {
                        continue;
                    }

                    bestScore = score;
                    best = new Site
                    {
                        P = p,
                        Yaw = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg,
                        PadHeight = level,
                        Width = 9f,
                        Depth = 9f,
                        Seed = 7,
                        Home = _wanted,
                    };
                }
            }
        }
    }
}
