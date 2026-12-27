using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// One number for the shape of the ground and one for every road surface, to the millimetre. A change that is meant to alter nothing
    /// must leave the IDUKKI_FINGERPRINT line of the import log as it was, on the same machine. For the rest of the scene: <see cref="SceneListing"/>.
    /// </summary>
    public static class WorldFingerprint
    {
        const ulong Seed = 14695981039346656037UL;

        public static void Log(WorldBuild build)
        {
            ulong terrain = Seed;
            foreach (float height in build.Ground.H) Mix(ref terrain, height);

            var meshes = new List<Mesh>();
            foreach (var strip in build.Strips) meshes.Add(strip.mesh);
            foreach (JunctionPatch patch in build.Patches) meshes.Add(patch.Surface);
            meshes.AddRange(build.DiscOf.Values);
            ulong roads = Seed;
            foreach (Mesh mesh in meshes)
                foreach (Vector3 vertex in mesh.vertices)
                {
                    Mix(ref roads, vertex.x);
                    Mix(ref roads, vertex.y);
                    Mix(ref roads, vertex.z);
                }
            Debug.Log($"IDUKKI_FINGERPRINT terrain {terrain:x16} roads {roads:x16}");
        }

        static void Mix(ref ulong print, float metres)
        {
            print ^= (ulong)(long)Mathf.RoundToInt(metres * 1000f);
            print *= 1099511628211UL;
        }
    }
}
