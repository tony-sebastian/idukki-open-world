using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>How many simpler shapes each person and vehicle has, and of how many triangles (Unity's Mesh LOD), as IDUKKI_LODS lines.</summary>
    public static class LodList
    {
        private static readonly string[] searchInFolders = new[] { "Assets/_Project/Art/Characters", "Assets/_Project/Art/Vehicles" };

        public static void Print()
        {
            foreach (
                string path in AssetDatabase
                    .FindAssets("t:Model", searchInFolders)
                    .Select(AssetDatabase.GUIDToAssetPath)
                    .Where(p => !p.Contains("/Animations/"))
            )
            {
                foreach (Mesh m in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>())
                {
                    string sizes = string.Join(
                        " ",
                        Enumerable
                            .Range(0, m.lodCount)
                            .Select(l => Enumerable.Range(0, m.subMeshCount).Sum(s => m.GetLod(s, l).indexCount) / 3)
                    );
                    Debug.Log($"IDUKKI_LODS {System.IO.Path.GetFileNameWithoutExtension(path)}/{m.name}: {sizes}");
                }
            }

            Debug.Log("IDUKKI_LODS done");
        }
    }
}
