using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class HomeFactory
    {
        sealed class PlotSearch
        {
            readonly Wanted _wanted;
            readonly WorldBuild _build;
            readonly List<BuildingFactory.Site> _taken;

            public PlotSearch(Wanted wanted, WorldBuild build, List<BuildingFactory.Site> taken)
            {
                _wanted = wanted;
                _build = build;
                _taken = taken;
            }

            public BuildingFactory.Site? Run()
            {
                return Look();
            }

            BuildingFactory.Site? Look()
            {
                List<Run> roads = _build.Roads;
                HeightField ground = _build.Ground;
                Zones road = _build.Road;
                ProximityGrid water = _build.WaterNear;
                Rect core = _build.Core;
                BuildingFactory.Site? best = null;
                float bestScore = 9f;
                foreach (Run r in roads)
                {
                    LookAlong(r, core, water, ground, road, ref bestScore, ref best);
                }
                return best;
            }

            void LookAlong(
                World.Run r,
                Rect core,
                ProximityGrid water,
                HeightField ground,
                Zones road,
                ref float bestScore,
                ref BuildingFactory.Site? best
            )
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

            void LookAt(
                World.Run r,
                int i,
                Rect core,
                ProximityGrid water,
                HeightField ground,
                Zones road,
                ref float bestScore,
                ref BuildingFactory.Site? best
            )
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
                    best = new BuildingFactory.Site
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
