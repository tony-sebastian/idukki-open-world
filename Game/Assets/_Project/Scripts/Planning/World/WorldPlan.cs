using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    /// <summary>
    /// The course and height of every road and river of the whole world, worked out once, before any tile is built. A road's height at one place depends
    /// on roads kilometres away (slopes, junctions, bridges), so tiles that each worked it out for themselves would not meet. Each tile then takes
    /// the stretches that fall in its own window (<see cref="Window"/>). Positions here are metres from the world's south-west corner.
    /// </summary>
    public sealed partial class WorldPlan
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

        /// <summary>The names a sign can carry: there is lettering for them.</summary>
        public HashSet<string> Lettered { get; }

        /// <summary>The off-road track once it is laid: its line in metres from the world's corner.</summary>
        public Vector2[] Track { get; set; } = System.Array.Empty<Vector2>();

        List<Sign> _signs;

        /// <summary>Direction signs before junctions.</summary>
        public List<Sign> Signs => _signs ??= SignPlanning.Plan(this);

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
                    _hidden = PlantationPlace.Find(this);
                    Told.Say($"IDUKKI_HIDDEN {(_hidden is { } h ? ToScene(h).ToString() : "no place found")}");
                }
                return _hidden;
            }
        }

        // Filled while the tiles are built, for the main scene.
        public Dictionary<(int, int), List<Site>> Houses { get; } = new Dictionary<(int, int), List<Site>>(); // in metres of the world
        public List<(Site site, Vector3 offset)> Homes { get; } = new List<(Site, Vector3)>();
        public (Vector3 at, Vector3 direction)? RoadStart { get; set; }

        readonly Dictionary<(int, int), List<int>> _roadsIn = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<(int, int), List<int>> _watersIn = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<(int, int), List<int>> _junctionsIn = new Dictionary<(int, int), List<int>>();

        public WorldPlan(WorldRegion region, HashSet<string> lettered)
        {
            Lettered = lettered;
            Region = region;
            ReadRoadsAndWaters(region);
            RoadPlanner.Heights(Roads, Waters, out List<Crossing> crossings, out List<Junction> junctions);
            Crossings = crossings;
            Junctions = junctions;
            ReadVillages(region);
            Start = Villages.Find(v => v.name == region.start).at;
            if (Start == Vector2.zero)
            {
                throw new System.InvalidOperationException($"The village where the game begins, '{region.start}', is not in the data.");
            }

            Origin = Start;
            Origin = new Vector2(Mathf.Round(Origin.x / region.tile) * region.tile, Mathf.Round(Origin.y / region.tile) * region.tile);
            IndexEverything(region);
        }

        void IndexEverything(WorldRegion region)
        {
            for (int r = 0; r < Roads.Count; r++)
            {
                foreach (Vector2 p in Roads[r].P)
                {
                    Index(_roadsIn, r, p, region);
                }
            }

            for (int r = 0; r < Waters.Count; r++)
            {
                foreach (Vector2 p in Waters[r].P)
                {
                    Index(_watersIn, r, p, region);
                }
            }

            for (int j = 0; j < Junctions.Count; j++)
            {
                Index(_junctionsIn, j, Junctions[j].P, region);
            }
        }

        void ReadVillages(WorldRegion region)
        {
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
        }

        void ReadRoadsAndWaters(WorldRegion region)
        {
            foreach (Way way in region.roads)
            {
                if (way.cls is "path" or "steps" or "footway")
                {
                    continue;
                }

                Roads.Add(RoadNetwork.Resample(way, p => Dry(p, region), p => Inside(p, region)));
            }
            RoadNetwork.RoundBends(Roads);
            foreach (Run road in Roads)
            {
                for (int i = 0; i < road.Count; i++)
                {
                    road.H[i] = Dry(road.P[i], region);
                    road.Inside[i] = Inside(road.P[i], region);
                }
                RoadNetwork.Smooth(road, 15, 2);
            }
            foreach (Way way in region.waterways)
            {
                foreach (Run water in RiverLevels.CutAtDams(RoadNetwork.Resample(way, p => Wet(p, region), p => Inside(p, region)), region))
                {
                    RoadNetwork.MakeFlowDownhill(water);
                    Waters.Add(water);
                }
            }

            RiverLevels.PoolsAndRapids(Waters);
            RiverWidths.Widen(Waters, Roads);
            PoolsOfStreams.Dig(Waters, Roads);
            RiverLevels.Mouths(Waters);
        }

        // a river ends at the lake's level, not on its bed
        static float Wet(Vector2 p, WorldRegion region) => Mathf.Max(Height(p, region), (region.Lakes.Level(p.x, p.y) ?? -100f) - 0.06f);

        // a road beside a lake stays above it, and one across it is a causeway
        static float Dry(Vector2 p, WorldRegion region) => Mathf.Max(Height(p, region), (region.Lakes.Level(p.x, p.y) ?? -100f) + 1.1f);

        static void Index(Dictionary<(int, int), List<int>> into, int i, Vector2 p, WorldRegion region)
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

        static bool Inside(Vector2 p, WorldRegion region) =>
            p.x > -region.margin && p.y > -region.margin && p.x < region.SizeX + region.margin && p.y < region.SizeZ + region.margin;

        static float Height(Vector2 p, WorldRegion region) => region.Ground(p.x, p.y);

        /// <summary>The Unity position of a point of the world.</summary>
        public Vector3 ToScene(Vector2 p, float height = 0f) => new Vector3(p.x - Origin.x, height, p.y - Origin.y);

        /// <summary>Whether a tile has any road that can be driven.</summary>
        public bool HasRoads(int tx, int tz) => _roadsIn.TryGetValue((tx, tz), out var l) && l.Count > 0;

        /// <summary>
        /// Everything a tile needs, in the window's own metres: ground, roads, rivers, crossings and junctions of the tile and the margin round it.
        /// </summary>
        public WorldWindow Window(int tx, int tz, MakeWindow make = null) =>
            new Cutting(this, tx, tz, make ?? ((p, x, z, shift, ground, cover) => new WorldWindow(p, x, z, shift, ground, cover))).Run();

        /// <summary>Who builds from the plan keeps more in a window than the plan does, and makes his own.</summary>
        public delegate WorldWindow MakeWindow(WorldPlan plan, int tileX, int tileZ, Vector2 shift, HeightField ground, byte[,] landCover);
    }
}
