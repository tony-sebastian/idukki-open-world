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
        /// <summary>One line for each square of this import; written beside the world, so that two machines can compare what they built.</summary>
        public static readonly List<string> Lines = new List<string>();
        public const string File = WorldBuild.Gen + "/world-fingerprint.txt";

        const ulong Seed = 14695981039346656037UL;

        public static void Log(WorldBuild build)
        {
            ulong terrain = Seed;
            foreach (float height in build.Ground.H)
            {
                Mix(ref terrain, height);
            }

            var meshes = new List<Mesh>();
            foreach (var strip in build.Strips)
            {
                meshes.Add(strip.mesh);
            }

            foreach (JunctionPatch patch in build.Patches)
            {
                meshes.Add(patch.Surface);
            }

            meshes.AddRange(build.DiscOf.Values);
            ulong roads = Seed;
            foreach (Mesh mesh in meshes)
            {
                foreach (Vector3 vertex in mesh.vertices)
                {
                    Mix(ref roads, vertex.x);
                    Mix(ref roads, vertex.y);
                    Mix(ref roads, vertex.z);
                }
            }

            Debug.Log($"IDUKKI_FINGERPRINT terrain {terrain:x16} roads {roads:x16}");
            Lines.Add($"{build.SceneName} terrain {terrain:x16} roads {roads:x16} houses {build.Sites.Count}");
        }

        static void Mix(ref ulong print, float metres)
        {
            print ^= (ulong)(long)Mathf.RoundToInt(metres * 1000f);
            print *= 1099511628211UL;
        }
    }
}
