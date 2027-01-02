using System.Collections.Generic;
using System.Globalization;
using System.IO;
using OpenWorld.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Opens the world in the editor as the player finds it: the main scene and the squares round a place (pictures, tests, menu).</summary>
    public static class WorldScenes
    {
        [MenuItem("OpenWorld/World/Open round the Start")]
        public static void OpenStart() => Open(null, 300f);

        /// <summary>The main scene, with every square within so many metres of a place in the scene (null: where the game's road start is).</summary>
        public static void Open(Vector3? around, float reach)
        {
            EditorSceneManager.OpenScene(WorldImporter.MainScene);
            Vector3 at = around ?? GameObject.Find("Road Start").transform.position;
            Around(at, reach);
        }

        /// <summary>Adds the squares near a place to what is open, and closes those that are not.</summary>
        public static void Around(Vector3 at, float reach)
        {
            WorldStreamer world = Object.FindAnyObjectByType<WorldStreamer>();
            Vector2 corner = world.Corner;
            float size = world.Size;
            var keep = new HashSet<string>();
            for (int x = Mathf.FloorToInt((at.x - reach - corner.x) / size); x <= Mathf.FloorToInt((at.x + reach - corner.x) / size); x++)
            {
                for (
                    int z = Mathf.FloorToInt((at.z - reach - corner.y) / size);
                    z <= Mathf.FloorToInt((at.z + reach - corner.y) / size);
                    z++
                )
                {
                    string path = WorldImporter.TileScene(x, z);
                    if (x < 0 || z < 0 || !File.Exists(path))
                    {
                        continue;
                    }

                    keep.Add(path);
                    if (!EditorSceneManager.GetSceneByPath(path).isLoaded)
                    {
                        EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                    }

                    world.ShowStandIn(x, z, false);
                }
            }

            int closed = 0;
            for (int i = EditorSceneManager.sceneCount - 1; i > 0; i--)
            {
                var scene = EditorSceneManager.GetSceneAt(i);
                if (keep.Contains(scene.path))
                {
                    continue;
                }

                string[] p = scene.name.Split('_');
                if (p.Length != 3 || p[0] != "Tile")
                {
                    continue;
                }

                closed++;
                world.ShowStandIn(int.Parse(p[1], CultureInfo.InvariantCulture), int.Parse(p[2], CultureInfo.InvariantCulture), true);
                EditorSceneManager.CloseScene(scene, true);
            }
            // A town square weighs half a gigabyte with its meshes and what the physics makes of them: out of memory at once, not some time later.
            if (closed > 0)
            {
                EditorUtility.UnloadUnusedAssetsImmediate(true);
                System.GC.Collect();
            }
        }
    }
}
