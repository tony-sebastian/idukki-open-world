using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The course and height of every road and river of the whole world, worked out once, before any tile is built. A road's height at one place depends
    /// on roads kilometres away (slopes, junctions, bridges), so tiles that each worked it out for themselves would not meet. Each tile then takes
    /// the stretches that fall in its own window (<see cref="Window"/>). Positions here are metres from the world's south-west corner.
    /// </summary>
    public sealed class WorldPlan
    {
        public const float Margin = 128f; // a tile is shaped together with this much of its neighbours, so both sides of a seam come out the same

        public WorldRegion Region { get; }
        public List<Run> Roads { get; } = new List<Run>();
        public List<Run> Waters { get; } = new List<Run>();
        public List<Crossing> Crossings { get; }
        public List<Junction> Junctions { get; }

        /// <summary>Where Unity's origin lies in the world: by the first village, so that numbers stay small, and positions exact, where the game
        /// begins.</summary>
        public Vector2 Origin { get; }

        /// <summary>The middle of the village where the game begins, in metres of the world.</summary>
        public Vector2 Start { get; }

        /// <summary>Villages and towns: where shops stand, and how far the bazaar reaches.</summary>
        public List<(Vector2 at, float reach, string name)> Villages { get; } = new List<(Vector2, float, string)>();

        List<RoadSigns.Sign> _signs;

        /// <summary>Direction signs before junctions.</summary>
        public List<RoadSigns.Sign> Signs => _signs ??= RoadSigns.Plan(this);

        bool _looked;
        Vector2? _hidden;

        /// <summary>The plantation in the forest, in metres of the world.</summary>
        public Vector2? Hidden
        {
            get
            {
                if (!_looked)
                {
                    _looked = true;
                    _hidden = HiddenPlantation.Find(this);
                    Debug.Log($"IDUKKI_HIDDEN {(_hidden is { } h ? ToScene(h).ToString() : "no place found")}");
                }
                return _hidden;
            }
        }

        // Filled while the tiles are built, for the main scene.
        public Dictionary<(int, int), List<BuildingFactory.Site>> Houses { get; } =
            new Dictionary<(int, int), List<BuildingFactory.Site>>(); // in metres of the world
        public List<(BuildingFactory.Site site, Vector3 offset)> Homes { get; } = new List<(BuildingFactory.Site, Vector3)>();
        public (Vector3 at, Vector3 direction)? RoadStart { get; set; }

        readonly Dictionary<(int, int), List<int>> _roadsIn = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<(int, int), List<int>> _watersIn = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<(int, int), List<int>> _junctionsIn = new Dictionary<(int, int), List<int>>();

        public WorldPlan(WorldRegion region)
        {
            Region = region;
            float Height(Vector2 p) => region.Ground(p.x, p.y);
            bool Inside(Vector2 p) =>
                p.x > -region.margin && p.y > -region.margin && p.x < region.SizeX + region.margin && p.y < region.SizeZ + region.margin;
            // a road beside a lake stays above it, and one across it is a causeway
            float Dry(Vector2 p) => Mathf.Max(Height(p), (region.Lakes.Level(p.x, p.y) ?? -100f) + 1.1f);
            float Wet(Vector2 p) => Mathf.Max(Height(p), (region.Lakes.Level(p.x, p.y) ?? -100f) - 0.06f); // a river ends at the lake's level, not on its bed
            foreach (Way way in region.roads)
            {
                if (way.cls is "path" or "steps" or "footway")
                {
                    continue;
                }

                Roads.Add(RoadNetwork.Resample(way, Dry, Inside));
            }
            RoadNetwork.RoundBends(Roads);
            foreach (Run road in Roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    road.H[i] = Dry(road.P[i]);
                    road.Inside[i] = Inside(road.P[i]);
                }
                RoadNetwork.Smooth(road, 15, 2);
            }
            foreach (Way way in region.waterways)
            {
                foreach (Run water in Rivers.CutAtDams(RoadNetwork.Resample(way, Wet, Inside), region))
                {
                    RoadNetwork.MakeFlowDownhill(water);
                    Waters.Add(water);
                }
            }

            Rivers.PoolsAndRapids(Waters);
            Rivers.Widen(Waters, Roads);
            Rivers.Mouths(Waters);
            RoadPlanner.Heights(Roads, Waters, out List<Crossing> crossings, out List<Junction> junctions);
            Crossings = crossings;
            Junctions = junctions;
            foreach (Place p in region.places)
            {
                float reach = p.kind switch
                {
                    "town" => 170f,
                    "village" => 190f,
                    "hamlet" => 120f,
                    _ => 0f,
                };
                if (reach > 0f)
                {
                    Villages.Add((new Vector2(p.x, p.z), reach, p.name));
                }
            }
            Start = Villages.Find(v => v.name == region.start).at;
            if (Start == Vector2.zero)
            {
                throw new System.InvalidOperationException($"The village where the game begins, '{region.start}', is not in the data.");
            }

            Origin = Start;
            Origin = new Vector2(Mathf.Round(Origin.x / region.tile) * region.tile, Mathf.Round(Origin.y / region.tile) * region.tile);
            void Index(Dictionary<(int, int), List<int>> into, int i, Vector2 p)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        var k = (
                            Mathf.FloorToInt((p.x + dx * (Margin + 4f)) / region.tile),
                            Mathf.FloorToInt((p.y + dz * (Margin + 4f)) / region.tile)
                        );
                        if (!into.TryGetValue(k, out var l))
                        {
                            into[k] = l = new List<int>();
                        }

                        if (l.Count == 0 || l[^1] != i)
                        {
                            l.Add(i);
                        }
                    }
                }
            }
            for (int r = 0; r < Roads.Count; r++)
            {
                foreach (Vector2 p in Roads[r].P)
                {
                    Index(_roadsIn, r, p);
                }
            }

            for (int r = 0; r < Waters.Count; r++)
            {
                foreach (Vector2 p in Waters[r].P)
                {
                    Index(_watersIn, r, p);
                }
            }

            for (int j = 0; j < Junctions.Count; j++)
            {
                Index(_junctionsIn, j, Junctions[j].P);
            }
        }

        /// <summary>The Unity position of a point of the world.</summary>
        public Vector3 ToScene(Vector2 p, float height = 0f) => new Vector3(p.x - Origin.x, height, p.y - Origin.y);

        /// <summary>Whether a tile has any road that can be driven.</summary>
        public bool HasRoads(int tx, int tz) => _roadsIn.TryGetValue((tx, tz), out var l) && l.Count > 0;

        /// <summary>
        /// Everything a tile needs, in the window's own metres: ground, roads, rivers, crossings and junctions of the tile and the margin round it.
        /// </summary>
        public WorldBuild Window(int tx, int tz)
        {
            float tile = Region.tile;
            float size = tile + 2f * Margin;
            int cells = Mathf.RoundToInt(tile / WorldBuild.CellSize);
            int res = cells + 2 * Mathf.RoundToInt(Margin / WorldBuild.CellSize) + 1;
            double ox = tx * (double)tile - Margin;
            double oz = tz * (double)tile - Margin;
            var h = new float[res, res];
            Strips.Rows(res, z =>
            {
                for (int x = 0; x < res; x++)
                {
                    h[z, x] = Region.Ground(ox + x * WorldBuild.CellSize, oz + z * WorldBuild.CellSize);
                }
            });
            int n = Mathf.RoundToInt(size / 10f);
            var cover = new byte[n, n];
            Strips.Rows(n, z =>
            {
                for (int x = 0; x < n; x++)
                {
                    cover[z, x] = Region.Cover(ox + (x + 0.5) * size / n, oz + (z + 0.5) * size / n);
                }
            });
            var shift = new Vector2((float)ox, (float)oz);
            var build = new WorldBuild(this, tx, tz, shift, new HeightField(h, size, size), cover);

            // The stretches of each run inside the window, and where each of their samples went.
            Dictionary<(int run, int idx), (int run, int idx)> Cut(List<Run> all, Dictionary<(int, int), List<int>> index, List<Run> into)
            {
                var went = new Dictionary<(int, int), (int, int)>();
                if (!index.TryGetValue((tx, tz), out var here))
                {
                    return went;
                }

                foreach (int r in here)
                {
                    Run g = all[r];
                    Run part = null;
                    float gone = 0f;
                    for (int i = 0; i < g.Count; i++)
                    {
                        if (i > 0)
                        {
                            gone += Vector2.Distance(g.P[i], g.P[i - 1]);
                        }

                        Vector2 p = g.P[i] - shift;
                        if (
                            p.x <= 1f
                            || p.y <= 1f
                            || p.x >= size - 1f
                            || p.y >= size - 1f
                            || (all == Waters && Region.Lakes.Inside(g.P[i].x, g.P[i].y) > 1)
                        )
                        {
                            part = null;
                            continue;
                        } // out in a lake there is no river to be seen
                        if (part == null)
                        {
                            part = new Run
                            {
                                Way = g.Way,
                                Gone = gone % 12f,
                                Bed = g.Bed == null ? null : new List<float>(),
                            };
                            into.Add(part);
                        }
                        part.P.Add(p);
                        part.H.Add(g.H[i]);
                        part.Bed?.Add(g.Bed[i]);
                        part.IsNode.Add(g.IsNode[i]);
                        part.Inside.Add(p.x > 3f && p.y > 3f && p.x < size - 3f && p.y < size - 3f);
                        went[(r, i)] = (into.Count - 1, part.Count - 1);
                    }
                }
                return went;
            }
            var road = Cut(Roads, _roadsIn, build.Roads);
            Cut(Waters, _watersIn, build.Waters);
            foreach (Crossing c in Crossings)
            {
                if (road.TryGetValue((c.Run, c.Start), out var a) && road.TryGetValue((c.Run, c.End), out var b) && a.run == b.run)
                {
                    build.Crossings.Add(
                        new Crossing
                        {
                            Run = a.run,
                            Start = a.idx,
                            End = b.idx,
                            WaterLevel = c.WaterLevel,
                            River = c.River,
                        }
                    );
                }
            }

            if (_junctionsIn.TryGetValue((tx, tz), out var near))
            {
                foreach (int j in near)
                {
                    Junction g = Junctions[j];
                    Vector2 p = g.P - shift;
                    if (p.x < 6f || p.y < 6f || p.x > size - 6f || p.y > size - 6f)
                    {
                        continue;
                    }

                    var nodes = new List<(int, int)>();
                    foreach (var node in g.Nodes)
                    {
                        if (road.TryGetValue(node, out var at))
                        {
                            nodes.Add(at);
                        }
                    }

                    if (nodes.Count > 0)
                    {
                        build.Junctions.Add(
                            new Junction
                            {
                                P = p,
                                H = g.H,
                                Width = g.Width,
                                Nodes = nodes,
                            }
                        );
                    }
                }
            }

            RoadPlanner.Surfaces(build);
            return build;
        }
    }
}
