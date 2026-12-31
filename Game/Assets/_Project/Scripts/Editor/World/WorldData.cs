using System;
using System.IO;
using UnityEngine;

namespace Idukki.Editor.World
{
    // The records in WorldData/<region>/world.json, written by Tools/geo/make_small_world.py (read by WorldRegion). Keep the two in sync.
    [Serializable]
    public class Way
    {
        public long id;
        public string name;
        public string cls;
        public string surface;
        public float width;
        public bool bridge;
        public float[] pts;
    }

    [Serializable]
    public class Building
    {
        public long id;
        public string name;
        public string kind;
        public int levels;
        public float[] pts;
    }

    [Serializable]
    public class Place
    {
        public long id;
        public string name;
        public string kind;
        public string ml;
        public float x;
        public float z;
    }

    /// <summary>A planted field: an oval of so many metres, turned, and what grows on it (cardamom or pepper).</summary>
    [Serializable]
    public sealed class Field
    {
        public string name;
        public string kind;
        public float x;
        public float z;
        public float halfLong;
        public float halfWide;
        public float turn;

        /// <summary>Where a point lies in it: along and across its rows, in metres.</summary>
        public Vector2 In(Vector2 p)
        {
            float a = turn * Mathf.Deg2Rad;
            float dx = p.x - x;
            float dz = p.y - z;
            return new Vector2(dx * Mathf.Cos(a) + dz * Mathf.Sin(a), -dx * Mathf.Sin(a) + dz * Mathf.Cos(a));
        }

        public bool Has(Vector2 p, float beyond = 0f)
        {
            Vector2 q = In(p);
            float u = q.x / (halfLong + beyond);
            float v = q.y / (halfWide + beyond);
            return u * u + v * v < 1f;
        }
    }

    /// <summary>Where the repository's data lies.</summary>
    public static class WorldData
    {
        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));
    }
}
