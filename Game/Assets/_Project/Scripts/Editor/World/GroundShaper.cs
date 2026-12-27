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
        const float RoadBed = 0.12f;                        // the ground sits this far under the road surface
        const float TarmacClearance = 0.04f;                // and nowhere comes closer than this
        const int JunctionGroup = 1000000;                  // carve groups: roads are 1..n, junctions start here
        const float Verge = 0.9f;                           // level ground beside the tarmac
        const float CutRise = 1f;                           // a laterite cutting stands at 1 in 1
        const float FillDrop = 1f / 1.5f;                   // loose fill does not hold more than 1 in 1.5
        const float SlopeReach = 30f;
        const float NearWater = 60f, NearRoad = 80f, NearHouse = 60f;       // how far the proximity grids look
        const int SiteSeed = 20261226;
        const float MostPadFall = 0.45f;                    // a pad whose corners differ by more than this is not level ground

        /// <summary>The 30 m elevation source is smooth; real hillsides are not. Adds fine relief (stronger on steep ground), fading to nothing at the region edge.</summary>
        public static void AddFineRelief(WorldBuild build)
        {
            HeightField ground = build.Ground;
            int res = ground.Res;
            var delta = new float[res, res];
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                {
                    float wx = x * ground.Cx, wz = z * ground.Cz, relief = 0;
                    relief += (Mathf.PerlinNoise(wx / 90f + 13.1f, wz / 90f + 7.7f) - 0.5f) * 2f;
                    relief += (Mathf.PerlinNoise(wx / 37f + 3.3f, wz / 37f + 51.2f) - 0.5f);
                    relief += (Mathf.PerlinNoise(wx / 15f + 81.4f, wz / 15f + 2.9f) - 0.5f) * 0.5f;
                    relief += (Mathf.PerlinNoise(wx / 6f + 9.5f, wz / 6f + 33.8f) - 0.5f) * 0.22f;
                    float strength = Mathf.Lerp(0.22f, 2.0f, Mathf.InverseLerp(8f, 40f, ground.SlopeDegrees(x, z)));
                    float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(wx, ground.SizeX - wx), Mathf.Min(wz, ground.SizeZ - wz)) / 120f);
                    delta[z, x] = relief * strength * edge;
                }
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                    ground.H[z, x] += delta[z, x];
            build.Untouched = (float[,])ground.H.Clone();
        }

        public static void Shape(WorldBuild build)
        {
            CutChannels(build);
            CutRoadBeds(build);
            LevelBuildingPads(build);
            LimitSlopesBesideRoads(build);
            CutGroundOffRoads(build);
            KeepGroundUnderTarmac(build);
            GiveUpUnevenSites(build);
        }

        /// <summary>
        /// Water: first a low bank on both sides (raise only), so a stream that crosses a slope is held in by ground and never hangs in the
        /// air, then the channel cut into it (lower only). The water surface is wider than the channel and its edges are buried in the bank,
        /// so the shoreline is wherever the ground meets the water, not a ruled line.
        /// </summary>
        static void CutChannels(WorldBuild build)
        {
            HeightField ground = build.Ground;
            ground.BeginCarve();
            foreach (Run water in build.Waters)
            {
                float bed = WorldBuild.BedHalf(water), bank = WorldBuild.BankReach(water);
                for (int i = 0; i < water.Count; i++)
                    if (water.Inside[i]) ground.Stamp(water.P[i], water.H[i] + 0.25f, bed + bank + 0.3f, bank + 1f);
            }
            ground.EndCarve(false, true);

            ground.BeginCarve();
            foreach (Run water in build.Waters)
            {
                float depth = water.Way.cls == "river" ? 2.8f : 0.55f;
                for (int i = 0; i < water.Count; i++)
                {
                    if (!water.Inside[i]) continue;
                    ground.Stamp(water.P[i], water.H[i] - depth, WorldBuild.BedHalf(water), WorldBuild.BankReach(water));
                    build.WaterNear.Stamp(water.P[i], NearWater);
                }
            }
            ground.EndCarve(true);
            build.Water = new Zones(ground);
        }

        static void CutRoadBeds(WorldBuild build)
        {
            const float FallOff = 4.5f;
            foreach (Run road in build.Roads)
                for (int i = 0; i < road.Count; i++)
                    if (road.Inside[i]) build.RoadNear.Stamp(road.P[i], NearRoad);

            build.Ground.BeginCarve();
            StampRoads(build, Verge, FallOff);
            StampJunctions(build, Verge, 1.9f, FallOff);
            build.Ground.EndCarve(false);
            build.Road = new Zones(build.Ground);
        }

        static void LevelBuildingPads(WorldBuild build)
        {
            HeightField ground = build.Ground;
            build.Hamlet = new Vector2(ground.SizeX * 0.5f, ground.SizeZ * 0.5f);
            foreach (Place place in build.Data.places)
                if (place.kind == "hamlet" && place.name == build.SceneName) build.Hamlet = new Vector2(place.x, place.z);
            var homes = new List<BuildingFactory.Site>();
            foreach (HomeFactory.Wanted wanted in HomeFactory.ForRegion(build.Data, build.Hamlet))
                if (HomeFactory.FindPlot(wanted, build.Roads, ground, build.Road, build.WaterNear, homes) is { } plot) homes.Add(plot);
                else Debug.LogWarning("IDUKKI_WARN no level plot for " + wanted.Name);
            build.Sites = BuildingFactory.ChooseSites(build.Roads, ground, build.Road.Distance, build.Road.Flat, build.WaterNear, build.Hamlet, SiteSeed, homes);

            ground.BeginCarve();
            foreach (BuildingFactory.Site site in build.Sites)
            {
                if (site.Home.HasValue) { HomeFactory.StampPlot(ground, build.HouseNear, site, NearHouse); continue; }
                ground.Stamp(site.P, site.PadHeight, site.Shop ? 5.5f : 8f, 6f);
                build.HouseNear.Stamp(site.P, NearHouse);
            }
            build.Pad = new Zones(ground);
            for (int z = 0; z < ground.Res; z++)            // a building pad must never bury or undercut a road
                for (int x = 0; x < ground.Res; x++)
                    if (build.Road.Covers(z, x, 0.6f)) build.Pad.Distance[z, x] = float.MaxValue;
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
                    if (build.OnOwnGround(r, i)) edges.Add((road.P[i], road.H[i] - RoadBed, road.Way.width * 0.5f + Verge));
            }
            for (int j = 0; j < build.Junctions.Count; j++)
            {
                Junction junction = build.Junctions[j];
                if (build.PatchOf.TryGetValue(j, out JunctionPatch patch))
                {
                    foreach ((Vector2 p, float h) in patch.Ground) edges.Add((p, h - RoadBed, 1.9f));
                }
                else if (!build.Absorbed.Contains(j)) edges.Add((junction.P, junction.H - RoadBed, junction.Width * 0.62f + Verge));
            }

            Zones water = build.Water, pad = build.Pad;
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
                    build.Ground.Stamp(road.P[i], road.H[i] - 0.75f, road.Way.width * 0.5f + 0.6f, FallOff, crossing.Run + 1);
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
                    if (build.OnOwnGround(r, i)) build.Ground.Stamp(road.P[i], road.H[i] - RoadBed, road.Way.width * 0.5f + beside, fallOff, r + 1);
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
                    if (!build.OnOwnGround(r, s) || !build.OnOwnGround(r, s + 1)) continue;
                    Vector2 a = road.P[s], ab = road.P[s + 1] - a;
                    float length2 = ab.sqrMagnitude;
                    if (length2 < 1e-6f) continue;

                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, a.x + ab.x) - reach) / ground.Cx), x1 = Mathf.CeilToInt((Mathf.Max(a.x, a.x + ab.x) + reach) / ground.Cx);
                    int z0 = Mathf.FloorToInt((Mathf.Min(a.y, a.y + ab.y) - reach) / ground.Cz), z1 = Mathf.CeilToInt((Mathf.Max(a.y, a.y + ab.y) + reach) / ground.Cz);
                    for (int z = z0; z <= z1; z++)
                        for (int x = x0; x <= x1; x++)
                        {
                            var cell = new Vector2(x * ground.Cx, z * ground.Cz);
                            float t = Vector2.Dot(cell - a, ab) / length2;
                            if (t < 0f || t > 1f) continue;
                            float lateral = (a + ab * t - cell).magnitude;
                            if (lateral > reach) continue;
                            if (nearest.TryGetValue((x, z), out var had) && had.lateral <= lateral) continue;
                            nearest[(x, z)] = (lateral, Mathf.Lerp(road.H[s], road.H[s + 1], t) - RoadBed);
                        }
                }
                foreach (var cell in nearest) ground.StampCell(cell.Key.x, cell.Key.z, cell.Value.target, fallOff, r + 1);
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
                    foreach ((Vector2 p, float h) in patch.Ground) build.Ground.Stamp(p, h - RoadBed, besidePoint, fallOff, group);
                    StampUnder(build.Ground, patch.Surface, fallOff, group);
                }
                else if (build.DiscOf.TryGetValue(j, out Mesh disc))
                {
                    build.Ground.Stamp(junction.P, junction.H - RoadBed, junction.Width * 0.62f + besideDisc, fallOff, group);
                    StampUnder(build.Ground, disc, fallOff, group);
                }
            }
        }

        /// <summary>
        /// The ground under a junction, cell by cell. A junction on a hill is not level, and ground cut to the height of the nearest of a
        /// handful of points stands above the tarmac on the downhill side of each. Every terrain cell under the surface, and one cell beyond
        /// its rim (the terrain between two cells is a blend of both), is put below the lowest the surface gets within a cell of it.
        /// </summary>
        static void StampUnder(HeightField ground, Mesh surface, float fallOff, int group)
        {
            Vector3[] fan = surface.vertices;
            float[] angles = RoadNetwork.FanAngles(fan);
            Bounds bounds = surface.bounds;
            float beyond = Mathf.Sqrt(ground.Cx * ground.Cx + ground.Cz * ground.Cz);
            int x0 = Mathf.FloorToInt((bounds.min.x - beyond) / ground.Cx), x1 = Mathf.CeilToInt((bounds.max.x + beyond) / ground.Cx);
            int z0 = Mathf.FloorToInt((bounds.min.z - beyond) / ground.Cz), z1 = Mathf.CeilToInt((bounds.max.z + beyond) / ground.Cz);
            for (int z = z0; z <= z1; z++)
                for (int x = x0; x <= x1; x++)
                {
                    var cell = new Vector2(x * ground.Cx, z * ground.Cz);
                    if (!RoadNetwork.HeightOnFan(fan, angles, cell, beyond, out float lowest)) continue;
                    for (int dz = -2; dz <= 2; dz++)
                        for (int dx = -2; dx <= 2; dx++)
                        {
                            Vector2 beside = cell + new Vector2(dx * 0.5f * ground.Cx, dz * 0.5f * ground.Cz);
                            if (RoadNetwork.HeightOnFan(fan, angles, beside, beyond, out float h)) lowest = Mathf.Min(lowest, h);
                        }
                    ground.StampCell(x, z, lowest - RoadBed, fallOff, group);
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
                    build.Strips.Add((road, RoadNetwork.Ribbon(road, start, end, road.Way.width, 0f)));
            }

            int lowered = 0;
            foreach (var strip in build.Strips) lowered += KeepBelow(build.Ground, strip.mesh);
            foreach (JunctionPatch patch in build.Patches) lowered += KeepBelow(build.Ground, patch.Surface);
            foreach (Mesh disc in build.DiscOf.Values) lowered += KeepBelow(build.Ground, disc);
            Debug.Log($"IDUKKI_ROAD_GROUND lowered at {lowered} points under {build.Strips.Count} road strips and {build.Patches.Count + build.DiscOf.Count} junctions");
        }

        static int KeepBelow(HeightField ground, Mesh tarmac)
        {
            Vector3[] v = tarmac.vertices;
            int[] t = tarmac.triangles;
            int lowered = 0;
            for (int i = 0; i < t.Length; i += 3) lowered += ground.KeepBelow(v[t[i]], v[t[i + 1]], v[t[i + 2]], TarmacClearance);
            return lowered;
        }

        /// <summary>A building needs level ground under it. Where the last cuts took a bite out of a pad, that site is given up.</summary>
        static void GiveUpUnevenSites(WorldBuild build)
        {
            var corners = new[] { new Vector2(2.5f, 2.5f), new Vector2(-2.5f, 2.5f), new Vector2(2.5f, -2.5f), new Vector2(-2.5f, -2.5f) };
            build.Sites.RemoveAll(site =>
            {
                if (site.Home.HasValue) return false;               // its plinth and walls go down into the ground, and the tests check the yard
                float lowest = float.MaxValue, highest = float.MinValue;
                foreach (Vector2 corner in corners)
                {
                    float height = build.Ground.Sample(site.P + corner);
                    lowest = Mathf.Min(lowest, height);
                    highest = Mathf.Max(highest, height);
                }
                return highest - lowest > MostPadFall;
            });
        }
    }
}
