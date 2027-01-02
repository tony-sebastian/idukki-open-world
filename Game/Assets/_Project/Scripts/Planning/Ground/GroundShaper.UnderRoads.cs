using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    public static partial class GroundShaper
    {
        static void CutRoadBeds(WorldWindow build)
        {
            const float FallOff = 4.5f;
            foreach (Run road in build.Roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    if (road.Inside[i])
                    {
                        build.RoadNear.Stamp(road.P[i], NearRoad);
                    }
                }
            }

            build.Ground.BeginCarve();
            StampRoads(build, Verge, FallOff);
            StampJunctions(build, Verge, 1.9f, FallOff);
            build.Ground.EndCarve(false);
            build.Road = new Zones(build.Ground);
        }

        /// <summary>
        /// Cut faces and embankments: beside a road the ground rises at most 1 in 1 and falls at most 1 in 1.5, starting a verge's width
        /// from the tarmac. This removes the heaps and steps the blended stamps leave between close roads. Stream channels, their banks and
        /// building pads are left as shaped.
        /// </summary>
        static void LimitSlopesBesideRoads(WorldWindow build)
        {
            var edges = new List<(Vector2, float, float)>();
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                for (int i = 0; i < road.Count; i++)
                {
                    if (build.OnOwnGround(r, i))
                    {
                        edges.Add((road.P[i], road.H[i] - RoadBed, road.Way.width * 0.5f + Verge));
                    }
                }
            }
            for (int j = 0; j < build.Junctions.Count; j++)
            {
                Junction junction = build.Junctions[j];
                if (build.PatchOf.TryGetValue(j, out JunctionPatch patch))
                {
                    foreach ((Vector2 p, float h) in patch.Ground)
                    {
                        edges.Add((p, h - RoadBed, 1.9f));
                    }
                }
                else if (!build.Absorbed.Contains(j))
                {
                    edges.Add((junction.P, junction.H - RoadBed, junction.Width * 0.62f + Verge));
                }
            }

            Zones water = build.Water;
            Zones pad = build.Pad;
            build.Ground.LimitSlopes(edges, CutRise, FillDrop, SlopeReach, (x, z) =>
            {
                bool byWater = water.Reaches(z, x) && water.Distance[z, x] <= water.Flat[z, x] + 2.5f;
                bool onPad = pad.Reaches(z, x) && pad.Distance[z, x] <= pad.Flat[z, x];
                return byWater || onPad;
            });
        }

        /// <summary>
        /// Nothing may stand on a road. Whatever banks, pads or a neighbouring road left there is cut down to just below the road surface,
        /// across its width. (Checked by the WorldRules tests.)
        /// </summary>
        static void CutGroundOffRoads(WorldWindow build)
        {
            const float FallOff = 2.2f;
            build.Ground.BeginCarve();
            StampRoads(build, 0.4f, FallOff);
            StampAlongRoadSlopes(build, FallOff);
            StampJunctions(build, 0.4f, 1.5f, FallOff);
            // Under a bridge the ground is left alone, except where it would poke through the deck: that is cut to below the slab.
            foreach (Crossing crossing in build.Crossings)
            {
                Run road = build.Roads[crossing.Run];
                for (int i = crossing.Start; i <= crossing.End; i++)
                {
                    build.Ground.Stamp(road.P[i], road.H[i] - 0.75f, road.Way.width * 0.5f + 0.6f, FallOff, crossing.Run + 1);
                }
            }
            build.Ground.EndCarve(true);
        }

        /// <summary>Ground at the height of the nearest road sample, level for <paramref name="beside"/> metres past the tarmac.</summary>
        static void StampRoads(WorldWindow build, float beside, float fallOff)
        {
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                for (int i = 0; i < road.Count; i++)
                {
                    if (build.OnOwnGround(r, i))
                    {
                        build.Ground.Stamp(road.P[i], road.H[i] - RoadBed, road.Way.width * 0.5f + beside, fallOff, r + 1);
                    }
                }
            }
        }

        /// <summary>
        /// A road on a gradient is not a staircase: between two samples the ground follows the tarmac's own slope, across the road and its
        /// verge. Ground cut to the height of the nearest sample stands above the tarmac on the downhill side of each one (2% of the road
        /// surface had earth showing through it before this). Each cell takes the stretch of road it is squarely beside and nearest to:
        /// never the lowest of several, which on the inside of a hairpin is the leg two metres below, and never a stretch it is merely past
        /// the end of, which on a hill is at the wrong height by the gradient times the distance.
        /// </summary>
        static void StampAlongRoadSlopes(WorldWindow build, float fallOff)
        {
            HeightField ground = build.Ground;
            var nearest = new Dictionary<(int x, int z), (float lateral, float target)>();
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                float reach = road.Way.width * 0.5f + Verge;
                nearest.Clear();
                for (int s = 0; s + 1 < road.Count; s++)
                {
                    if (!build.OnOwnGround(r, s) || !build.OnOwnGround(r, s + 1))
                    {
                        continue;
                    }

                    Vector2 a = road.P[s];
                    Vector2 ab = road.P[s + 1] - a;
                    float length2 = ab.sqrMagnitude;
                    if (length2 < 1e-6f)
                    {
                        continue;
                    }

                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, a.x + ab.x) - reach) / ground.Cx);
                    int x1 = Mathf.CeilToInt((Mathf.Max(a.x, a.x + ab.x) + reach) / ground.Cx);
                    int z0 = Mathf.FloorToInt((Mathf.Min(a.y, a.y + ab.y) - reach) / ground.Cz);
                    int z1 = Mathf.CeilToInt((Mathf.Max(a.y, a.y + ab.y) + reach) / ground.Cz);
                    for (int z = z0; z <= z1; z++)
                    {
                        for (int x = x0; x <= x1; x++)
                        {
                            var cell = new Vector2(x * ground.Cx, z * ground.Cz);
                            float t = Vector2.Dot(cell - a, ab) / length2;
                            if (t < 0f || t > 1f)
                            {
                                continue;
                            }

                            float lateral = (a + ab * t - cell).magnitude;
                            if (lateral > reach)
                            {
                                continue;
                            }

                            if (nearest.TryGetValue((x, z), out var had) && had.lateral <= lateral)
                            {
                                continue;
                            }

                            nearest[(x, z)] = (lateral, Mathf.Lerp(road.H[s], road.H[s + 1], t) - RoadBed);
                        }
                    }
                }
                foreach (var cell in nearest)
                {
                    ground.StampCell(cell.Key.x, cell.Key.z, cell.Value.target, fallOff, r + 1);
                }
            }
        }

        static void StampJunctions(WorldWindow build, float besideDisc, float besidePoint, float fallOff)
        {
            for (int j = 0; j < build.Junctions.Count; j++)
            {
                Junction junction = build.Junctions[j];
                int group = JunctionGroup + j;
                if (build.PatchOf.TryGetValue(j, out JunctionPatch patch))
                {
                    foreach ((Vector2 p, float h) in patch.Ground)
                    {
                        build.Ground.Stamp(p, h - RoadBed, besidePoint, fallOff, group);
                    }

                    StampUnder(
                        build.Ground,
                        patch.Surface,
                        (p, beyond) => !patch.Field.Wet(p) && patch.Field.Height(p, beyond, out float h) ? h : null,
                        fallOff,
                        group
                    ); // not under a deck
                }
                else if (build.DiscOf.TryGetValue(j, out Sheet disc))
                {
                    build.Ground.Stamp(junction.P, junction.H - RoadBed, junction.Width * 0.62f + besideDisc, fallOff, group);
                    float reach = junction.Width * 0.6f;
                    StampUnder(
                        build.Ground,
                        disc,
                        (p, beyond) =>
                            (p - junction.P).magnitude < reach + beyond
                                ? RoadLevels.HeightOnRoads(build.Roads, junction.Nodes, p, junction.H)
                                : null,
                        fallOff,
                        group
                    );
                }
            }
        }

        /// <summary>
        /// The ground under a junction, cell by cell. A junction on a hill is not level, and ground cut to the height of the nearest of a
        /// handful of points stands above the tarmac on the downhill side of each. Every terrain cell under the surface, and one cell beyond
        /// its rim (the terrain between two cells is a blend of both), follows the surface a hand below it. What still comes through is cut by
        /// <see cref="KeepGroundUnderTarmac"/>; cutting deep enough here to be sure left the sheet standing half a metre above its own verge.
        /// </summary>
        static void StampUnder(HeightField ground, Sheet over, System.Func<Vector2, float, float?> surface, float fallOff, int group)
        {
            float beyond = Mathf.Sqrt(ground.Cx * ground.Cx + ground.Cz * ground.Cz);
            int x0 = Mathf.FloorToInt((over.Low.x - beyond) / ground.Cx);
            int x1 = Mathf.CeilToInt((over.High.x + beyond) / ground.Cx);
            int z0 = Mathf.FloorToInt((over.Low.z - beyond) / ground.Cz);
            int z1 = Mathf.CeilToInt((over.High.z + beyond) / ground.Cz);
            for (int z = z0; z <= z1; z++)
            {
                for (int x = x0; x <= x1; x++)
                {
                    var cell = new Vector2(x * ground.Cx, z * ground.Cz);
                    if (surface(cell, beyond) is not { } lowest)
                    {
                        continue;
                    }

                    ground.StampCell(x, z, lowest - RoadBed, fallOff, group);
                }
            }
        }

        /// <summary>
        /// Last word on the ground, exactly and against the tarmac itself. The cuts before this work cell by cell from the road's centre line;
        /// what is drawn is triangles of tarmac over triangles of ground, and on a bend, at a strip's end or at the map's edge a corner of
        /// ground can still come through. Every road strip and junction is laid over the ground point by point and the ground lowered
        /// wherever it comes too close (it was 55 points of 218,000 before this, up to half a metre).
        /// </summary>
        static void KeepGroundUnderTarmac(WorldWindow build)
        {
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                foreach (var (start, end) in RoadNetwork.Spans(road, build.InJunction[r]))
                {
                    build.Strips.Add(
                        (road, RoadSheets.Ribbon(RoadNetwork.Fine(road, start, end, out int[] at), 0, at[end - start], road.Way.width, 0f))
                    );
                }
            }

            int lowered = 0;
            foreach (var strip in build.Strips)
            {
                lowered += KeepBelow(build.Ground, strip.sheet);
            }

            foreach (JunctionPatch patch in build.Patches)
            {
                lowered += KeepBelow(build.Ground, patch.Surface);
            }

            foreach (Sheet disc in build.DiscOf.Values)
            {
                lowered += KeepBelow(build.Ground, disc);
            }

            Told.Say(
                $"IDUKKI_ROAD_GROUND lowered at {lowered} points under {build.Strips.Count} road strips and "
                    + $"{build.Patches.Count + build.DiscOf.Count} junctions"
            );
        }

        static int KeepBelow(HeightField ground, Sheet tarmac)
        {
            IReadOnlyList<Vector3> v = tarmac.Points;
            int lowered = 0;
            foreach (IReadOnlyList<int> t in tarmac.Parts)
            {
                for (int i = 0; i < t.Count; i += 3)
                {
                    lowered += ground.KeepBelow(v[t[i]], v[t[i + 1]], v[t[i + 2]], TarmacClearance);
                }
            }

            return lowered;
        }
    }
}
