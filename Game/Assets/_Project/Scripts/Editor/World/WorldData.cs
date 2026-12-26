using System;
using System.IO;
using UnityEngine;

namespace Idukki.Editor.World
{
    // Mirrors WorldData/<region>/world.json written by Tools/geo/build_world_data.py. Keep the two in sync.
    [Serializable] public class BBox { public double south, west, north, east; }
    [Serializable] public class Way { public long id; public string name, cls, surface; public float width; public bool bridge; public float[] pts; }
    [Serializable] public class Building { public long id; public string name, kind; public int levels; public float[] pts; }
    [Serializable] public class Place { public long id; public string name, kind; public float x, z; }

    [Serializable]
    public class WorldData
    {
        public string region; public BBox bbox; public int res, landcoverRes; public float sizeX, sizeZ, minHeight, maxHeight;
        public Way[] roads, waterways; public Building[] buildings; public Place[] places;
        [NonSerialized] public string Dir;

        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        public static WorldData Load(string region)
        {
            string dir = Path.Combine(RepoRoot, "WorldData", region);
            var d = JsonUtility.FromJson<WorldData>(File.ReadAllText(Path.Combine(dir, "world.json"))); d.Dir = dir; return d;
        }

        /// <summary>Heights in metres above minHeight; [z, x] with row 0 = south, column 0 = west.</summary>
        public float[,] ReadHeights()
        {
            byte[] raw = File.ReadAllBytes(Path.Combine(Dir, "heightmap_r16.raw")); float range = maxHeight - minHeight; var h = new float[res, res];
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) { int i = (z * res + x) * 2; h[z, x] = (raw[i] | (raw[i + 1] << 8)) / 65535f * range; }
            return h;
        }

        /// <summary>ESA WorldCover class per cell (10 tree cover, 30 grass, 40 crop, 50 built-up, 80 water); [z, x], row 0 = south.</summary>
        public byte[,] ReadLandCover()
        {
            int n = landcoverRes; var lc = new byte[n, n]; string p = Path.Combine(Dir, "landcover_u8.raw");
            if (n == 0 || !File.Exists(p)) return null;
            Buffer.BlockCopy(File.ReadAllBytes(p), 0, lc, 0, n * n); return lc;
        }
    }
}
