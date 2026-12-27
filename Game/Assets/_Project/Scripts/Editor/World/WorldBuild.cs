using System.Collections.Generic;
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

        public readonly WorldData Data;
        public readonly string SceneName;
        public readonly HeightField Ground;                 // the ground as it stands so far; every step up to GroundShaper.Shape changes it
        public readonly byte[,] LandCover;                  // ESA WorldCover class per cell, null when the region has none
        public readonly MeshStore Meshes = new MeshStore(Gen + "/RoadAndWaterMeshes.asset");

        // GroundShaper.AddFineRelief
        public float[,] Untouched;                          // heights before any road, river or pad was cut

        // RoadPlanner.Plan
        public readonly List<Run> Roads = new List<Run>();
        public readonly List<Run> Waters = new List<Run>();
        public List<Crossing> Crossings;
        public List<Junction> Junctions;
        public bool[][] OverWater;                          // per road, per sample: on a bridge or culvert
        public bool[][] InJunction;                         // per road, per sample: belongs to a junction's surface, not to the road's strip
        public List<JunctionPatch> Patches;                 // the junctions built as one surface
        public readonly Dictionary<int, JunctionPatch> PatchOf = new Dictionary<int, JunctionPatch>();       // junction -> its surface, under the first junction the surface covers
        public readonly HashSet<int> Absorbed = new HashSet<int>();                                          // the other junctions a surface covers
        public readonly Dictionary<int, Mesh> DiscOf = new Dictionary<int, Mesh>();                          // junction -> its round patch, where no surface could be built

        // GroundShaper.Shape
        public readonly ProximityGrid WaterNear, RoadNear, HouseNear;
        public Zones Water, Road, Pad;                      // how far each cell is from the nearest channel, road and building pad
        public Vector2 Hamlet;
        public List<BuildingFactory.Site> Sites;
        public readonly List<(Run road, Mesh mesh)> Strips = new List<(Run road, Mesh mesh)>();              // the tarmac of every road between junctions

        // TerrainBuilder.Create
        public TerrainData Terrain;

        public WorldBuild(WorldData data, string sceneName)
        {
            Data = data;
            SceneName = sceneName;
            Ground = new HeightField(data.ReadHeights(), data.sizeX, data.sizeZ);
            LandCover = data.ReadLandCover();
            WaterNear = new ProximityGrid(Ground.SizeX, Ground.SizeZ);
            RoadNear = new ProximityGrid(Ground.SizeX, Ground.SizeZ);
            HouseNear = new ProximityGrid(Ground.SizeX, Ground.SizeZ);
        }

        /// <summary>A road sample that has its own tarmac on its own ground: on the map, not on a bridge, not inside a junction.</summary>
        public bool OnOwnGround(int road, int sample) => Roads[road].Inside[sample] && !OverWater[road][sample] && !InJunction[road][sample];

        /// <summary>Half the width of a waterway's bed.</summary>
        public static float BedHalf(Run r) => r.Way.cls == "river" ? r.Way.width * 0.5f : Mathf.Max(r.Way.width * 0.5f - 0.4f, 0.8f);

        /// <summary>How far a waterway's bank slopes up from the edge of its bed.</summary>
        public static float BankReach(Run r) => r.Way.cls == "river" ? 7.5f : 2.2f;

        /// <summary>Tarmac on these; the rest are earth tracks.</summary>
        public static bool Paved(Run r) => r.Way.cls is "primary" or "secondary" or "tertiary" or "unclassified" or "residential";

        /// <summary>The land cover class at a cell of a grid of <paramref name="n"/> x <paramref name="n"/> laid over the region (tree cover where there is no data).</summary>
        public static byte CoverAt(byte[,] landCover, int x, int z, int n)
        {
            if (landCover == null || landCover.GetLength(0) == 0) return LandCoverClass.Trees;
            int size = landCover.GetLength(0);
            return landCover[Mathf.Min(size - 1, z * size / n), Mathf.Min(size - 1, x * size / n)];
        }

        /// <summary>The land cover class at a point of the region, in metres from its south-west corner.</summary>
        public byte CoverAt(Vector2 p)
        {
            if (LandCover == null || LandCover.GetLength(0) == 0) return LandCoverClass.Trees;
            int size = LandCover.GetLength(0);
            int x = Mathf.Clamp((int)(p.x / Ground.SizeX * size), 0, size - 1);
            int z = Mathf.Clamp((int)(p.y / Ground.SizeZ * size), 0, size - 1);
            return LandCover[z, x];
        }

        /// <summary>How open to the sky a land cover class is: 0 under trees, 1 on open land, between the two among houses.</summary>
        public static float Openness(byte cover) => cover == LandCoverClass.Trees ? 0f : cover == LandCoverClass.BuiltUp ? 0.55f : 1f;
    }

    /// <summary>
    /// What a round of carving leaves behind, per terrain cell: the distance to the nearest stamp (float.MaxValue: none in reach) and
    /// how far that stamp's level part extends.
    /// </summary>
    public readonly struct Zones
    {
        public readonly float[,] Distance, Flat;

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
        public const byte Trees = 10, BuiltUp = 50;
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
            if (_host == null)
            {
                AssetDatabase.CreateAsset(mesh, _path);
                _host = mesh;
            }
            else AssetDatabase.AddObjectToAsset(mesh, _host);
        }

        public void Save()
        {
            if (_host != null) EditorUtility.SetDirty(_host);
        }
    }
}
