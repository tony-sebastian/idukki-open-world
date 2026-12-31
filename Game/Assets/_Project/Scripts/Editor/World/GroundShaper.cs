using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Import step: shapes the ground. Fine relief first; then, once the roads are planned, stream banks and channels, road beds,
    /// building pads, cuttings and embankments, and last the ground directly under the tarmac. The order matters: a later cut wins.
    /// </summary>
    public static class GroundShaper
    {
        internal const float RoadBed = 0.12f; // the ground sits this far under the road surface
        const float TarmacClearance = 0.04f; // and nowhere comes closer than this
        const int JunctionGroup = 1000000; // carve groups: roads are 1..n, junctions start here
        const float Verge = 0.9f; // level ground beside the tarmac
        const float CutRise = 1f; // a laterite cutting stands at 1 in 1
        const float FillDrop = 1f / 1.5f; // loose fill does not hold more than 1 in 1.5
        const float SlopeReach = 30f;
        const float NearWater = 60f;
        const float NearRoad = 80f;
        const float NearHouse = 60f; // how far the proximity grids look
        const int SiteSeed = 20261226;
        const float MostPadFall = 0.40f; // a pad whose corners differ by more than this is not level ground

        public static void Shape(WorldBuild build)
        {
            StandDamsClear(build);
            StepClock.Lap("ground: StandDamsClear");
            CutChannels(build);
            StepClock.Lap("ground: CutChannels");
            CutRoadBeds(build);
            StepClock.Lap("ground: CutRoadBeds");
            LevelBuildingPads(build);
            StepClock.Lap("ground: LevelBuildingPads");
            LimitSlopesBesideRoads(build);
            StepClock.Lap("ground: LimitSlopesBesideRoads");
            SlopeDownToTheWater(build);
            StepClock.Lap("ground: SlopeDownToTheWater");
            CutGroundOffRoads(build);
            StepClock.Lap("ground: CutGroundOffRoads");
            KeepGroundUnderTarmac(build);
            StepClock.Lap("ground: KeepGroundUnderTarmac");
            GiveUpUnevenSites(build);
            StepClock.Lap("ground: GiveUpUnevenSites");
            Waterfall.Shape(build);
            HillPlaces.Shape(build);
            StepClock.Lap("ground: Waterfall and hill places");
        }

        // The ten-metre heights round a dam's wall are a smear between the lake's bed and the valley. The wall is put on clean ground: the valley floor runs
        // level up to
        // its foot, the lake is deep before it, and nothing grows or is built where it stands.
        static void StandDamsClear(WorldBuild build)
        {
            WorldRegion world = build.Plan.Region;
            if (world.dams == null)
            {
                return;
            }

            HeightField ground = build.Ground;
            foreach (Dam dam in world.dams)
            {
                float length = dam.Length;
                float reach = length * 0.5f + dam.toe + 60f;
                Vector2 mid = build.Local(dam.Point(length * 0.5f, 0f));
                if (mid.x < -reach || mid.y < -reach || mid.x > ground.SizeX + reach || mid.y > ground.SizeZ + reach)
                {
                    continue;
                }

                var floor = new float[Mathf.CeilToInt(length / 4f) + 1];
                for (int i = 0; i < floor.Length; i++)
                {
                    floor[i] = float.MaxValue;
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 p = dam.Point(Mathf.Min(length, i * 4f), dam.toe + k * 12f);
                        floor[i] = Mathf.Min(floor[i], world.Smooth(p.x, p.y));
                    }
                }
                Vector2 lake = dam.Point(length * 0.5f, -30f);
                float belly = dam.kind == "arch" ? -23f : 0f;
                float level = world.Lakes.Level(lake.x, lake.y) ?? dam.full - world.minHeight;
                for (int z = 0; z < ground.Res; z++)
                {
                    for (int x = 0; x < ground.Res; x++)
                    {
                        var here = new Vector2(x * ground.Cx, z * ground.Cz);
                        if (Mathf.Abs(here.x - mid.x) > reach || Mathf.Abs(here.y - mid.y) > reach)
                        {
                            continue;
                        }

                        dam.Place(here + build.Shift, out float s, out float d);
                        if (s < 0f || s > length)
                        {
                            continue;
                        }

                        float side = Mathf.Min(s, length - s);
                        if (d >= belly && d <= dam.toe)
                        {
                            float at = s / 4f;
                            int i = Mathf.Min((int)at, floor.Length - 2);
                            ground.H[z, x] = Mathf.Min(ground.H[z, x], Mathf.Lerp(floor[i], floor[i + 1], at - i) + (dam.toe - d) * 0.03f);
                        }
                        else if (d < belly && d > -34f)
                        {
                            ground.H[z, x] = Mathf.Min(
                                ground.H[z, x],
                                level - Mathf.Min(15f, side * 0.45f) * Mathf.Clamp01((d + 34f) / 14f)
                            );
                        }
                    }
                }

                for (float s = -4f; s <= length + 4f; s += 6f)
                {
                    for (float d = -6f; d < (dam.kind == "arch" ? 26f : dam.toe * 0.8f); d += 8f)
                    {
                        build.WaterNear.Stamp(build.Local(dam.Point(s, d)), 24f, 8f);
                    }
                }
            }
        }

        /// <summary>
        /// Water: first a low bank on both sides (raise only), so a stream that crosses a slope is held in by ground and never hangs in the
        /// air, then the channel cut into it (lower only). The water surface is wider than the channel and its edges are buried in the bank,
        /// so the shoreline is wherever the ground meets the water, not a ruled line.
        /// </summary>
        // What came of it: how broad the river is where one can swim in it. Written to the log, so that a river that is only broad on paper is seen.
        static void Measure(WorldBuild build)
        {
            var broad = new System.Collections.Generic.List<float>();
            var deep = new System.Collections.Generic.List<float>();
            foreach (Run water in build.Waters)
            {
                if (water.Way.cls != "river")
                {
                    continue;
                }

                for (int i = 2; i + 2 < water.Count; i += 5)
                {
                    if (!water.Inside[i])
                    {
                        continue;
                    }

                    Vector2 along = (water.P[i + 1] - water.P[i - 1]).normalized;
                    Vector2 side = new Vector2(-along.y, along.x);
                    float swims = 0f;
                    float most = 0f;
                    for (float off = -40f; off <= 40f; off += 1f)
                    {
                        float d = water.H[i] - build.Ground.Sample(water.P[i] + side * off);
                        if (d > 1.5f)
                        {
                            swims += 1f;
                        }

                        most = Mathf.Max(most, d);
                    }
                    broad.Add(swims);
                    deep.Add(most);
                }
            }

            if (broad.Count == 0)
            {
                return;
            }

            broad.Sort();
            deep.Sort();
            Debug.Log(
                $"IDUKKI_RIVERS {build.SceneName}: {broad.Count} places; deep enough to swim over {broad[0]:0} m at the narrowest, "
                    + $"{broad[broad.Count / 2]:0} m in the middle case; deepest point {deep[0]:0.0} to {deep[deep.Count - 1]:0.0} m"
            );
        }

        static void CutChannels(WorldBuild build)
        {
            HeightField ground = build.Ground;
            ground.BeginCarve();
            foreach (Run water in build.Waters)
            {
                float bank = WorldBuild.BankReach(water);
                for (int i = 0; i < water.Count; i++)
                {
                    if (!water.Inside[i])
                    {
                        continue;
                    }

                    float flat = WorldBuild.BedHalf(water, i) + bank + 0.3f;
                    float high = 0f;
                    Vector2 along = (water.P[Mathf.Min(water.Count - 1, i + 1)] - water.P[Mathf.Max(0, i - 1)]).normalized;
                    Vector2 side = new Vector2(-along.y, along.x);
                    // The higher the hill beside it, the further back it is worn: a slope, not a wall.
                    for (float away = 6f; away <= 24f; away += 6f)
                    {
                        high = Mathf.Max(
                            high,
                            Mathf.Max(ground.Sample(water.P[i] + side * (flat + away)), ground.Sample(water.P[i] - side * (flat + away)))
                                - water.H[i]
                                - away * 0.45f
                        );
                    }

                    ground.Stamp(water.P[i], water.H[i] + 0.25f, flat, Mathf.Clamp(high * 1.9f, bank + 1f, 30f));
                }
            }
            ground.EndCarve(false, true);

            // The streams first, then the rivers, each only ever deeper: a stream's shallow bed does not run out into the river as a tongue of earth.
            foreach (bool rivers in new[] { false, true })
            {
                ground.BeginCarve();
                foreach (Run water in build.Waters)
                {
                    for (int i = 0; i < water.Count; i++)
                    {
                        if (water.Way.cls == "river" != rivers || !water.Inside[i])
                        {
                            continue;
                        }

                        ground.Stamp(
                            water.P[i],
                            water.H[i] - Rivers.Depth(water, i, build.Shift),
                            WorldBuild.BedHalf(water, i),
                            WorldBuild.BankReach(water)
                        );
                        build.WaterNear.Stamp(
                            water.P[i],
                            NearWater,
                            Mathf.Max(0f, WorldBuild.BedHalf(water, i) + WorldBuild.BankReach(water) - 3.4f)
                        ); // the distances everywhere are those from the middle of a small stream
                    }
                }

                ground.EndCarve(true);
            }
            Measure(build);
            // Lakes count as water too: nothing is built or planted in them.
            Lakes lakes = build.Plan.Region.Lakes;
            for (float z = 5f; z < ground.SizeZ; z += 10f)
            {
                for (float x = 5f; x < ground.SizeX; x += 10f)
                {
                    int inside = lakes.Inside(x + build.Shift.x, z + build.Shift.y);
                    if (inside > 0)
                    {
                        build.WaterNear.Stamp(new Vector2(x, z), inside < 3 ? NearWater : 16f, 7.5f);
                    }
                }
            }
            // Where the water is, both kinds together.
            ground.BeginCarve();
            foreach (Run water in build.Waters)
            {
                for (int i = 0; i < water.Count; i++)
                {
                    if (water.Inside[i])
                    {
                        ground.Stamp(water.P[i], water.H[i], WorldBuild.BedHalf(water, i), WorldBuild.BankReach(water));
                    }
                }
            }

            build.Water = new Zones(ground);
        }

        // A road's fill used to run out level towards a river far below and end in a wall at the water. From the water's edge the ground now rises evenly, no
        // steeper
        // than it must. Roads and yards keep their heights.
        static void SlopeDownToTheWater(WorldBuild build)
        {
            const float Reach = 26f;
            const float RiverBank = 0.95f;
            const float StreamBank = 1.15f;
            HeightField ground = build.Ground;
            var most = new float[ground.Res, ground.Res];
            for (int z = 0; z < ground.Res; z++)
            {
                for (int x = 0; x < ground.Res; x++)
                {
                    most[z, x] = float.MaxValue;
                }
            }

            foreach (Run water in build.Waters)
            {
                float least = water.Way.cls == "river" ? RiverBank : StreamBank;
                var rise = new float[water.Count];
                void Cells(int i, System.Action<int, int, float> each)
                {
                    Vector2 p = water.P[i];
                    float edge = Edge(i);
                    float outer = edge + Reach;
                    int x0 = Mathf.Max(0, Mathf.CeilToInt((p.x - outer) / ground.Cx));
                    int x1 = Mathf.Min(ground.Res - 1, Mathf.FloorToInt((p.x + outer) / ground.Cx));
                    int z0 = Mathf.Max(0, Mathf.CeilToInt((p.y - outer) / ground.Cz));
                    int z1 = Mathf.Min(ground.Res - 1, Mathf.FloorToInt((p.y + outer) / ground.Cz));
                    for (int z = z0; z <= z1; z++)
                    {
                        for (int x = x0; x <= x1; x++)
                        {
                            float dx = x * ground.Cx - p.x;
                            float dz = z * ground.Cz - p.y;
                            float d = Mathf.Sqrt(dx * dx + dz * dz);
                            if (d < outer)
                            {
                                each(x, z, d - edge);
                            }
                        }
                    }
                }
                float Edge(int i) => WorldBuild.BedHalf(water, i) + WorldBuild.BankReach(water) * 0.6f;
                // As steep as it takes to come up to a road that runs close above, up to 65 degrees.
                for (int i = 0; i < water.Count; i++)
                {
                    rise[i] = least;
                    if (!water.Inside[i])
                    {
                        continue;
                    }

                    Cells(i, (x, z, off) =>
                    {
                        if (off > 2f && OnRoadBed(x, z))
                        {
                            rise[i] = Mathf.Max(rise[i], Mathf.Min(2.1f, (ground.H[z, x] - water.H[i] - 0.3f) / (off - 1f)));
                        }
                    });
                }
                var even = new float[water.Count];
                for (int i = 0; i < water.Count; i++)
                {
                    float high = 0f;
                    for (int k = Mathf.Max(0, i - 3); k <= Mathf.Min(water.Count - 1, i + 3); k++)
                    {
                        high = Mathf.Max(high, rise[k]);
                    }

                    even[i] = high;
                }
                for (int i = 0; i < water.Count; i++)
                {
                    if (water.Inside[i])
                    {
                        Cells(i, (x, z, off) => most[z, x] = Mathf.Min(most[z, x], water.H[i] + 0.3f + Mathf.Max(0f, off) * even[i]));
                    }
                }
            }
            bool OnRoadBed(int x, int z) => build.Road.Reaches(z, x) && build.Road.Distance[z, x] <= build.Road.Flat[z, x] + 0.6f;
            for (int z = 0; z < ground.Res; z++)
            {
                for (int x = 0; x < ground.Res; x++)
                {
                    if (
                        ground.H[z, x] <= most[z, x]
                        || OnRoadBed(x, z)
                        || build.Pad.Reaches(z, x) && build.Pad.Distance[z, x] <= build.Pad.Flat[z, x] + 0.6f
                    )
                    {
                        continue;
                    }

                    ground.H[z, x] = most[z, x];
                }
            }
        }

        static void CutRoadBeds(WorldBuild build)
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

        static void LevelBuildingPads(WorldBuild build)
        {
            HeightField ground = build.Ground;
            // The houses he can own that belong to this tile, then the buildings the map knows, then likely ones along the roads.
            var homes = new List<BuildingFactory.Site>();
            foreach (HomeFactory.Wanted wanted in HomeFactory.ForRegion(build))
            {
                if (HomeFactory.FindPlot(wanted, build, homes) is { } plot)
                {
                    homes.Add(plot);
                }
                else
                {
                    Debug.LogWarning("IDUKKI_WARN no level plot for " + wanted.Name);
                }
            }

            build.Sites = BuildingFactory.ChooseSites(build, SiteSeed + build.TileX * 101 + build.TileZ * 10007, homes);

            ground.BeginCarve();
            foreach (BuildingFactory.Site site in build.Sites)
            {
                if (site.Home.HasValue)
                {
                    HomeFactory.StampPlot(ground, build.HouseNear, site, NearHouse);
                    continue;
                }
                ground.Stamp(site.P, site.PadHeight, site.Shop ? 5.5f : 8f, 6f);
                if (site.Shop)
                {
                    Vector3 along = Quaternion.Euler(0f, site.Yaw, 0f) * Vector3.right * Mathf.Max(0f, site.Width * 0.5f - 1.5f);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        ground.Stamp(site.P + new Vector2(along.x, along.z) * side, site.PadHeight, 5f, 6f);
                    }
                } // level to the ends of its front
                build.HouseNear.Stamp(site.P, NearHouse);
            }
            build.Pad = new Zones(ground);
            for (int z = 0; z < ground.Res; z++) // a building pad must never bury or undercut a road
            {
                for (int x = 0; x < ground.Res; x++)
                {
                    if (build.Road.Covers(z, x, 0.6f))
                    {
                        build.Pad.Distance[z, x] = float.MaxValue;
                    }
                }
            }

            ground.EndCarve(false);
        }

        /// <summary>
        /// Cut faces and embankments: beside a road the ground rises at most 1 in 1 and falls at most 1 in 1.5, starting a verge's width
        /// from the tarmac. This removes the heaps and steps the blended stamps leave between close roads. Stream channels, their banks and
        /// building pads are left as shaped.
        /// </summary>
        static void LimitSlopesBesideRoads(WorldBuild build)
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
        static void CutGroundOffRoads(WorldBuild build)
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
        static void StampRoads(WorldBuild build, float beside, float fallOff)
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
        static void StampAlongRoadSlopes(WorldBuild build, float fallOff)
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

        static void StampJunctions(WorldBuild build, float besideDisc, float besidePoint, float fallOff)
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
                        patch.Surface.bounds,
                        (p, beyond) => !patch.Field.Wet(p) && patch.Field.Height(p, beyond, out float h) ? h : null,
                        fallOff,
                        group
                    ); // not under a deck
                }
                else if (build.DiscOf.TryGetValue(j, out Mesh disc))
                {
                    build.Ground.Stamp(junction.P, junction.H - RoadBed, junction.Width * 0.62f + besideDisc, fallOff, group);
                    float reach = junction.Width * 0.6f;
                    StampUnder(
                        build.Ground,
                        disc.bounds,
                        (p, beyond) =>
                            (p - junction.P).magnitude < reach + beyond
                                ? RoadNetwork.HeightOnRoads(build.Roads, junction.Nodes, p, junction.H)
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
        static void StampUnder(HeightField ground, Bounds bounds, System.Func<Vector2, float, float?> surface, float fallOff, int group)
        {
            float beyond = Mathf.Sqrt(ground.Cx * ground.Cx + ground.Cz * ground.Cz);
            int x0 = Mathf.FloorToInt((bounds.min.x - beyond) / ground.Cx);
            int x1 = Mathf.CeilToInt((bounds.max.x + beyond) / ground.Cx);
            int z0 = Mathf.FloorToInt((bounds.min.z - beyond) / ground.Cz);
            int z1 = Mathf.CeilToInt((bounds.max.z + beyond) / ground.Cz);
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
        static void KeepGroundUnderTarmac(WorldBuild build)
        {
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run road = build.Roads[r];
                foreach (var (start, end) in RoadNetwork.Spans(road, build.InJunction[r]))
                {
                    build.Strips.Add(
                        (road, RoadNetwork.Ribbon(RoadNetwork.Fine(road, start, end, out int[] at), 0, at[end - start], road.Way.width, 0f))
                    );
                }
            }

            int lowered = 0;
            foreach (var strip in build.Strips)
            {
                lowered += KeepBelow(build.Ground, strip.mesh);
            }

            foreach (JunctionPatch patch in build.Patches)
            {
                lowered += KeepBelow(build.Ground, patch.Surface);
            }

            foreach (Mesh disc in build.DiscOf.Values)
            {
                lowered += KeepBelow(build.Ground, disc);
            }

            Debug.Log(
                $"IDUKKI_ROAD_GROUND lowered at {lowered} points under {build.Strips.Count} road strips and "
                    + $"{build.Patches.Count + build.DiscOf.Count} junctions"
            );
        }

        static int KeepBelow(HeightField ground, Mesh tarmac)
        {
            Vector3[] v = tarmac.vertices;
            int[] t = tarmac.triangles;
            int lowered = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                lowered += ground.KeepBelow(v[t[i]], v[t[i + 1]], v[t[i + 2]], TarmacClearance);
            }

            return lowered;
        }

        /// <summary>A building needs level ground under it. Where the last cuts took a bite out of a pad, that site is given up.</summary>
        static void GiveUpUnevenSites(WorldBuild build)
        {
            var corners = new[] { new Vector2(2.5f, 2.5f), new Vector2(-2.5f, 2.5f), new Vector2(2.5f, -2.5f), new Vector2(-2.5f, -2.5f) };
            int had = build.Sites.FindAll(s => s.Shop).Count;
            build.Sites.RemoveAll(site =>
            {
                if (site.Home.HasValue)
                {
                    return false; // its plinth and walls go down into the ground, and the tests check the yard
                }

                float lowest = float.MaxValue;
                float highest = float.MinValue;
                foreach (Vector2 corner in corners)
                {
                    float height = build.Ground.Sample(site.P + corner);
                    lowest = Mathf.Min(lowest, height);
                    highest = Mathf.Max(highest, height);
                }
                if (highest - lowest > MostPadFall)
                {
                    return true;
                }

                if (!site.Shop)
                {
                    return false;
                }
                // A shop is walked up to: its steps and floor must be clear of earth.
                Quaternion turn = Quaternion.Euler(0f, site.Yaw, 0f);
                foreach (float x in new[] { -0.5f, -0.25f, 0f, 0.25f, 0.5f })
                {
                    foreach (float z in new[] { -0.5f, 0.1f, 0.5f, 0.5f + 1.7f / site.Depth })
                    {
                        Vector3 o = turn * new Vector3(x * site.Width, 0f, z * site.Depth);
                        var p = new Vector2(site.P.x + o.x, site.P.y + o.z);
                        if (build.Ground.Sample(p) > site.PadHeight + (z > 0.5f ? 0.32f : 0.18f))
                        {
                            build.GivenUp++;
                            return true;
                        }
                    }
                }

                return false;
            });
            if (had > 0)
            {
                Debug.Log(
                    $"IDUKKI_SHOPS {build.SceneName}: {had - build.Sites.FindAll(s => s.Shop).Count} of {had} given up, {build.GivenUp} "
                        + $"because the earth stands in them"
                );
            }
        }
    }
}
