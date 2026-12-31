using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Everything the steps of an import share. Each field says which step fills it; a step may read whatever an earlier step filled.
    /// </summary>
    public sealed class WorldBuild
    {
        public const string Gen = "Assets/_Project/Generated";

        public const float CellSize = 2f; // metres between two heights of the terrain

        public WorldPlan Plan { get; }
        public int TileX { get; }
        public int TileZ { get; }

        /// <summary>Where the window's corner lies in the world, and the part of the window that is this tile's own. The rest is margin, shaped but not
        /// built.</summary>
        public Vector2 Shift { get; }
        public Rect Core { get; }
        public string SceneName { get; }
        public HeightField Ground { get; } // the ground as it stands so far; every step up to GroundShaper.Shape changes it
        public byte[,] LandCover { get; } // ESA WorldCover class per cell, null when the region has none
        public MeshStore Meshes { get; }

        // GroundShaper.AddFineRelief
        public float[,] Untouched { get; set; } // heights before any road, river or pad was cut

        // RoadPlanner.Plan
        public List<Run> Roads { get; } = new List<Run>();
        public List<Run> Waters { get; } = new List<Run>();
        public List<Crossing> Crossings { get; } = new List<Crossing>();
        public List<Junction> Junctions { get; } = new List<Junction>();
        public bool[][] OverWater { get; set; } // per road, per sample: on a bridge or culvert
        public bool[][] InJunction { get; set; } // per road, per sample: belongs to a junction's surface, not to the road's strip
        public List<JunctionPatch> Patches { get; set; } // the junctions built as one surface

        // junction -> its surface, under the first junction the surface covers
        public Dictionary<int, JunctionPatch> PatchOf { get; } = new Dictionary<int, JunctionPatch>();
        public HashSet<int> Absorbed { get; } = new HashSet<int>(); // the other junctions a surface covers
        public Dictionary<int, Mesh> DiscOf { get; } = new Dictionary<int, Mesh>(); // junction -> its round patch, where no surface could be built

        // GroundShaper.Shape
        public ProximityGrid WaterNear { get; }
        public ProximityGrid RoadNear { get; }
        public ProximityGrid HouseNear { get; }
        public ProximityGrid SignNear { get; } // the last: signs, and the line along which they are read
        public Zones Water { get; set; }
        public Zones Road { get; set; }
        public Zones Pad { get; set; } // how far each cell is from the nearest channel, road and building pad
        public List<BuildingFactory.Site> Sites { get; set; }
        public int GivenUp { get; set; } // shops left out because the earth stands in them
        public List<(Run road, Mesh mesh)> Strips { get; } = new List<(Run road, Mesh mesh)>(); // the tarmac of every road between junctions

        // TerrainBuilder.Create
        public TerrainData Terrain { get; set; }

        public WorldBuild(WorldPlan plan, int tileX, int tileZ, Vector2 shift, HeightField ground, byte[,] landCover)
        {
            Plan = plan;
            TileX = tileX;
            TileZ = tileZ;
            Shift = shift;
            Ground = ground;
            LandCover = landCover;
            Untouched = (float[,])ground.H.Clone();
            SceneName = $"Tile_{tileX}_{tileZ}";
            Core = new Rect(WorldPlan.Margin, WorldPlan.Margin, plan.Region.tile, plan.Region.tile);
            Meshes = new MeshStore($"{Gen}/Tiles/{SceneName}_Meshes.asset");
            WaterNear = new ProximityGrid(Ground.SizeX, Ground.SizeZ);
            RoadNear = new ProximityGrid(Ground.SizeX, Ground.SizeZ);
            HouseNear = new ProximityGrid(Ground.SizeX, Ground.SizeZ);
            SignNear = new ProximityGrid(Ground.SizeX, Ground.SizeZ);
        }

        /// <summary>Whether a point is this tile's to build. Every point of the world belongs to exactly one tile.</summary>
        public bool Owns(Vector2 p) => p.x >= Core.xMin && p.y >= Core.yMin && p.x < Core.xMax && p.y < Core.yMax;

        public bool Owns(float x, float z) => Owns(new Vector2(x, z));

        /// <summary>The pieces of a stretch of run that are this tile's to build: each two-metre piece belongs to the tile its first point is in.</summary>
        public IEnumerable<(int start, int end)> Own(Run r, int start, int end)
        {
            int s = -1;
            for (int i = start; i <= end; i++)
            {
                bool mine = i < end && Owns(r.P[i]);
                if (mine && s < 0)
                {
                    s = i;
                }

                if (!mine && s >= 0)
                {
                    yield return (s, i);
                    s = -1;
                }
            }
        }

        /// <summary>The hidden plantation, when it lies in this tile, in the window's metres.</summary>
        public Vector2? Hidden => Plan.Hidden is { } h && Owns(Local(h)) ? Local(h) : (Vector2?)null;

        /// <summary>A place of the world in this window's metres.</summary>
        public Vector2 Local(Vector2 world) => world - Shift;

        /// <summary>A road sample that has its own tarmac on its own ground: on the map, not on a bridge, not inside a junction.</summary>
        public bool OnOwnGround(int road, int sample) =>
            Roads[road].Inside[sample] && !OverWater[road][sample] && !InJunction[road][sample];

        /// <summary>Half the width of a waterway's bed.</summary>
        public static float BedHalf(Run r)
        {
            if (r.Bed != null && r.Bed.Count > 0)
            {
                float sum = 0f;
                foreach (float b in r.Bed)
                {
                    sum += b;
                }

                return sum / r.Bed.Count;
            }
            return r.Way.cls == "river" ? r.Way.width * 0.5f : Mathf.Max(r.Way.width * 0.5f - 0.4f, 0.8f);
        }

        /// <summary>The same at one point of it.</summary>
        public static float BedHalf(Run r, int i) => r.Bed != null && i < r.Bed.Count ? r.Bed[i] : BedHalf(r);

        /// <summary>How far a waterway's bank slopes up from the edge of its bed.</summary>
        public static float BankReach(Run r) =>
            r.Way.cls == "river" ? Idukki.Rules.Water.RiverSize.RiverBank : Idukki.Rules.Water.RiverSize.StreamBank;

        /// <summary>Tarmac on these; the rest are earth tracks.</summary>
        public static bool Paved(Run r) => r.Way.cls is "primary" or "secondary" or "tertiary" or "unclassified" or "residential";

        /// <summary>The land cover class at a cell of a grid of <paramref name="n"/> x <paramref name="n"/> laid over the region (tree cover where there is no
        /// data).</summary>
        public static byte CoverAt(byte[,] landCover, int x, int z, int n)
        {
            if (landCover == null || landCover.GetLength(0) == 0)
            {
                return LandCoverClass.Trees;
            }

            int size = landCover.GetLength(0);
            return landCover[Mathf.Min(size - 1, z * size / n), Mathf.Min(size - 1, x * size / n)];
        }

        /// <summary>The land cover class at a point of the region, in metres from its south-west corner.</summary>
        public byte CoverAt(Vector2 p)
        {
            if (LandCover == null || LandCover.GetLength(0) == 0)
            {
                return LandCoverClass.Trees;
            }

            int size = LandCover.GetLength(0);
            int x = Mathf.Clamp((int)(p.x / Ground.SizeX * size), 0, size - 1);
            int z = Mathf.Clamp((int)(p.y / Ground.SizeZ * size), 0, size - 1);
            return LandCover[z, x];
        }

        /// <summary>How open to the sky a land cover class is: 0 under trees, 1 on open land, between the two among houses.</summary>
        public static float Openness(byte cover) =>
            cover == LandCoverClass.Trees ? 0f
            : cover == LandCoverClass.BuiltUp ? 0.55f
            : 1f;
    }

    /// <summary>
    /// What a round of carving leaves behind, per terrain cell: the distance to the nearest stamp (float.MaxValue: none in reach) and
    /// how far that stamp's level part extends.
    /// </summary>
    public readonly struct Zones
    {
        public readonly float[,] Distance;
        public readonly float[,] Flat;

        public Zones(HeightField ground)
        {
            Distance = ground.Dist;
            Flat = ground.Flat;
        }

        public bool Reaches(int z, int x) => Distance[z, x] != float.MaxValue;

        /// <summary>Closer than <paramref name="beyond"/> metres to the level part.</summary>
        public bool Covers(int z, int x, float beyond) => Reaches(z, x) && Distance[z, x] < Flat[z, x] + beyond;
    }

    /// <summary>The ESA WorldCover classes this project looks for.</summary>
    public static class LandCoverClass
    {
        public const byte Trees = 10;
        public const byte BuiltUp = 50;
        public const byte Water = 80;
    }

    /// <summary>Keeps generated meshes in one asset file instead of bloating the scene.</summary>
    public sealed class MeshStore
    {
        readonly string _path;
        Object _host;
        int _count;

        public MeshStore(string path) => _path = path;

        public void Add(Mesh mesh, string name)
        {
            mesh.name = name + "_" + _count++;
            MeshPacker.Pack(mesh);
            if (_host == null)
            {
                AssetDatabase.CreateAsset(mesh, _path);
                _host = mesh;
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, _host);
            }
        }

        public void Save()
        {
            if (_host != null)
            {
                EditorUtility.SetDirty(_host);
            }
        }
    }
}
