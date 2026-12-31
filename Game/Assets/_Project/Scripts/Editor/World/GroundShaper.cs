using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Import step: shapes the ground. Fine relief first; then, once the roads are planned, stream banks and channels, road beds,
    /// building pads, cuttings and embankments, and last the ground directly under the tarmac. The order matters: a later cut wins.
    /// </summary>
    public static partial class GroundShaper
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
            CutBanks(build, ground);
            ground.EndCarve(false, true);

            // The streams first, then the rivers, each only ever deeper: a stream's shallow bed does not run out into the river as a tongue of earth.
            CutBeds(build, ground);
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

        static void CutBeds(WorldBuild build, HeightField ground)
        {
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
        }

        static void CutBanks(WorldBuild build, HeightField ground)
        {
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
        }

        // A road's fill used to run out level towards a river far below and end in a wall at the water. From the water's edge the ground now rises
        // evenly, no steeper than it must. Roads and yards keep their heights.
        static void SlopeDownToTheWater(WorldBuild build) => new BankSlopes(build).Run();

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
