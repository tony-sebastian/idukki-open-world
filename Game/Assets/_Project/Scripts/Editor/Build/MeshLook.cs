using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>Looks for normals and tangents in the generated shapes that are no directions at all: a computer may hide them, a phone's half numbers do
    /// not.</summary>
    public static class MeshLook
    {
        private static readonly string[] searchInFolders = new[] { "Assets/_Project/Generated" };

        public static void Run()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", searchInFolders))
            {
                foreach (Mesh mesh in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(guid)).OfType<Mesh>())
                {
                    Vector3[] n = mesh.normals;
                    Vector4[] t = mesh.tangents;
                    int badN = n.Count(v => !(Mathf.Abs(v.magnitude - 1f) < 0.05f));
                    int badT = t.Count(v => !(Mathf.Abs(((Vector3)v).magnitude - 1f) < 0.05f) || Mathf.Abs(v.w) < 0.5f);
                    int down = n.Count(v => v.y < 0f);
                    string form = string.Join(" ", mesh.GetVertexAttributes().Select(a => $"{a.attribute}:{a.format}{a.dimension}"));
                    if (badN + badT > 0 || mesh.name.Contains("oad") || mesh.name.Contains("unction"))
                    {
                        Debug.Log(
                            $"IDUKKI_MESH {mesh.name}: {mesh.vertexCount} points, no normals {badN}, no tangents {badT}, down {down}, {form}, bounds "
                                + $"{mesh.bounds.size}"
                        );
                    }
                }
            }

            Debug.Log("IDUKKI_MESH done");
        }
    }
}
