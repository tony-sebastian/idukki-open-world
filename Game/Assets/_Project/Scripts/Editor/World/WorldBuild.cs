using Idukki.Editor.Art;
using Idukki.Planning;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>A planned square of the world (<see cref="WorldWindow"/>) while it is built: with the meshes and the terrain made from the plan.</summary>
    public sealed class WorldBuild : WorldWindow
    {
        public const string Gen = "Assets/_Project/Generated";

        public MeshStore Meshes { get; }

        // TerrainBuilder.Create
        public TerrainData Terrain { get; set; }

        public WorldBuild(WorldPlan plan, int tileX, int tileZ, Vector2 shift, HeightField ground, byte[,] landCover)
            : base(plan, tileX, tileZ, shift, ground, landCover) => Meshes = new MeshStore($"{Gen}/Tiles/{SceneName}_Meshes.asset");

        /// <summary>The square of the plan at this place, to be built.</summary>
        public static WorldBuild Of(WorldPlan plan, int tx, int tz) =>
            (WorldBuild)plan.Window(tx, tz, (p, x, z, shift, ground, cover) => new WorldBuild(p, x, z, shift, ground, cover));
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
