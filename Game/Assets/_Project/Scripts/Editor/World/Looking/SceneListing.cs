using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Writes down everything in the generated scenes, the main one and the squares round the start, one line per component: where it is,
    /// every setting it has, and a sum of its mesh, materials or terrain. Two listings of the same world are the same file, so `diff` shows
    /// exactly what a change to the importer altered. The import log's IDUKKI_FINGERPRINT covers the ground and the roads; this the rest.
    /// Menu: Idukki > World > List Scene.   Batch: -executeMethod Idukki.Editor.World.SceneListing.Write   Output: Builds/scene-listing.txt.
    /// </summary>
    public static class SceneListing
    {
        const ulong Seed = 14695981039346656037UL;
        const string WrittenForPeople = "m_EditorClassIdentifier"; // the name of its class, which Unity does not read: another one is no other world

        static readonly Dictionary<Object, ulong> Sums = new Dictionary<Object, ulong>(); // meshes and materials are shared by many objects

        [MenuItem("OpenWorld/World/List Scene")]
        public static void Write()
        {
            WorldScenes.OpenStart();
            Sums.Clear();
            var lines = new List<string>();
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    List(root.transform, scene.name, lines);
                }
            }

            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "scene-listing.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllLines(path, lines);
            Debug.Log($"IDUKKI_SCENE_LISTING {lines.Count} components in {path}");
        }

        static void List(Transform t, string parent, List<string> lines)
        {
            string path = $"{parent}/{t.name}[{t.GetSiblingIndex()}]";
            string state = $"active={t.gameObject.activeSelf} static={t.gameObject.isStatic} layer={t.gameObject.layer} tag={t.tag}";
            lines.Add($"{path} {state}");
            foreach (Component component in t.GetComponents<Component>())
            {
                if (component == null)
                {
                    lines.Add($"{path} : missing script");
                    continue;
                }
                string where = component is Transform ? $" at {t.position.ToString("F4", CultureInfo.InvariantCulture)}" : "";
                lines.Add($"{path} : {component.GetType().Name} {Sum(component):x16}{where}");
            }
            foreach (Transform child in t)
            {
                List(child, path, lines);
            }
        }

        /// <summary>A sum of every setting of an object; what it refers to counts by content for meshes, materials and terrain, by name for the rest.</summary>
        static ulong Sum(Object target)
        {
            if (Sums.TryGetValue(target, out ulong known))
            {
                return known;
            }

            ulong sum = Seed;
            var property = new SerializedObject(target).GetIterator();
            bool enter = true;
            while (property.Next(enter))
            {
                enter = property.propertyType == SerializedPropertyType.Generic;
                if (property.propertyPath == WrittenForPeople)
                {
                    continue;
                }

                Mix(ref sum, property.propertyPath);
                Mix(ref sum, Value(property));
            }
            if (target is Mesh mesh)
            {
                sum = MeshSum(mesh, sum);
            }

            if (target is TerrainData terrain)
            {
                sum = TerrainSum(terrain, sum);
            }

            if (!(target is Component))
            {
                Sums[target] = sum;
            }

            return sum;
        }

        static string Value(SerializedProperty p)
        {
            var c = CultureInfo.InvariantCulture;
            switch (p.propertyType)
            {
                case SerializedPropertyType.Float:
                    return p.doubleValue.ToString("R", c);
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.LayerMask:
                case SerializedPropertyType.ArraySize:
                case SerializedPropertyType.Character:
                    return p.longValue.ToString(c);
                case SerializedPropertyType.Enum:
                    return p.intValue.ToString(c);
                case SerializedPropertyType.Boolean:
                    return p.boolValue ? "1" : "0";
                case SerializedPropertyType.String:
                    return p.stringValue;
                case SerializedPropertyType.Color:
                    return p.colorValue.ToString("F5", c);
                case SerializedPropertyType.Vector2:
                    return p.vector2Value.ToString("F5", c);
                case SerializedPropertyType.Vector3:
                    return p.vector3Value.ToString("F5", c);
                case SerializedPropertyType.Vector4:
                    return p.vector4Value.ToString("F5", c);
                case SerializedPropertyType.Quaternion:
                    return p.quaternionValue.ToString("F5", c);
                case SerializedPropertyType.Rect:
                    return p.rectValue.ToString("F5", c);
                case SerializedPropertyType.Bounds:
                    return p.boundsValue.ToString("F5", c);
                case SerializedPropertyType.ObjectReference:
                    return Reference(p.objectReferenceValue);
                default:
                    return p.propertyType.ToString();
            }
        }

        static string Reference(Object o)
        {
            if (!o)
            {
                return "none";
            }

            bool byContent = o is Mesh || o is Material || o is TerrainData;
            return byContent ? $"{o.name} {Sum(o):x16}" : $"{o.GetType().Name} {o.name}";
        }

        static ulong MeshSum(Mesh mesh, ulong sum)
        {
            foreach (Vector3 v in mesh.vertices)
            {
                Mix(ref sum, v);
            }

            foreach (Vector3 n in mesh.normals)
            {
                Mix(ref sum, n);
            }

            foreach (Vector2 uv in mesh.uv)
            {
                Mix(ref sum, uv);
            }

            foreach (int i in mesh.triangles)
            {
                Mix(ref sum, i);
            }

            return sum;
        }

        static ulong TerrainSum(TerrainData t, ulong sum)
        {
            foreach (float h in t.GetHeights(0, 0, t.heightmapResolution, t.heightmapResolution))
            {
                Mix(ref sum, h);
            }

            foreach (float a in t.GetAlphamaps(0, 0, t.alphamapWidth, t.alphamapHeight))
            {
                Mix(ref sum, a);
            }

            for (int layer = 0; layer < t.detailPrototypes.Length; layer++)
            {
                foreach (int blades in t.GetDetailLayer(0, 0, t.detailWidth, t.detailHeight, layer))
                {
                    Mix(ref sum, blades);
                }
            }

            foreach (TreeInstance tree in t.treeInstances)
            {
                Mix(ref sum, tree.position);
                Mix(ref sum, new Vector3(tree.widthScale, tree.heightScale, tree.rotation));
                Mix(ref sum, tree.prototypeIndex);
            }
            return sum;
        }

        static void Mix(ref ulong sum, int value)
        {
            sum ^= (uint)value;
            sum *= 1099511628211UL;
        }

        static void Mix(ref ulong sum, float value) => Mix(ref sum, System.BitConverter.SingleToInt32Bits(value));

        static void Mix(ref ulong sum, Vector3 v)
        {
            Mix(ref sum, v.x);
            Mix(ref sum, v.y);
            Mix(ref sum, v.z);
        }

        static void Mix(ref ulong sum, string text)
        {
            foreach (byte b in Encoding.UTF8.GetBytes(text ?? ""))
            {
                Mix(ref sum, b);
            }
        }
    }
}
