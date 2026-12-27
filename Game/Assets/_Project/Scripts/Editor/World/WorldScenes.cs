using System.Collections.Generic;
using System.IO;
using Idukki.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Opens the world in the editor as the player finds it: the main scene and the squares round a place (pictures, tests, menu).</summary>
    public static class WorldScenes
    {
        [MenuItem("Idukki/World/Open round Perinjamkutty")] public static void OpenStart() => Open(null, 300f);

        /// <summary>The main scene, with every square within so many metres of a place in the scene (null: where the game's road start is).</summary>
        public static void Open(Vector3? around, float reach)
        {
            EditorSceneManager.OpenScene(WorldImporter.MainScene); Vector3 at = around ?? GameObject.Find("Road Start").transform.position; Around(at, reach);
        }

        /// <summary>Adds the squares near a place to what is open, and closes those that are not.</summary>
        public static void Around(Vector3 at, float reach)
        {
            WorldStreamer world = Object.FindFirstObjectByType<WorldStreamer>(); Vector2 corner = world.Corner; float size = world.Size; var keep = new HashSet<string>();
            for (int x = Mathf.FloorToInt((at.x - reach - corner.x) / size); x <= Mathf.FloorToInt((at.x + reach - corner.x) / size); x++)
                for (int z = Mathf.FloorToInt((at.z - reach - corner.y) / size); z <= Mathf.FloorToInt((at.z + reach - corner.y) / size); z++)
                {
                    string path = WorldImporter.TileScene(x, z); if (x < 0 || z < 0 || !File.Exists(path)) continue; keep.Add(path);
                    if (!EditorSceneManager.GetSceneByPath(path).isLoaded) EditorSceneManager.OpenScene(path, OpenSceneMode.Additive); world.ShowStandIn(x, z, false);
                }
            for (int i = EditorSceneManager.sceneCount - 1; i > 0; i--)
            {
                var scene = EditorSceneManager.GetSceneAt(i); if (keep.Contains(scene.path)) continue; string[] p = scene.name.Split('_'); if (p.Length != 3 || p[0] != "Tile") continue; world.ShowStandIn(int.Parse(p[1]), int.Parse(p[2]), true); EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
