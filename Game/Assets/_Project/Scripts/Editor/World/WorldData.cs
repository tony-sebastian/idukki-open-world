using System;
using System.IO;
using UnityEngine;

namespace Idukki.Editor.World
{
    // The records in WorldData/<region>/world.json, written by Tools/geo/build_world.py (read by WorldRegion). Keep the two in sync.
    [Serializable] public class Way { public long id; public string name, cls, surface; public float width; public bool bridge; public float[] pts; }
    [Serializable] public class Building { public long id; public string name, kind; public int levels; public float[] pts; }
    [Serializable] public class Place { public long id; public string name, kind, ml; public float x, z; }

    /// <summary>Where the repository's data lies.</summary>
    public static class WorldData
    {
        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
    }
}
