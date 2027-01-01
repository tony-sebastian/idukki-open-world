using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// One plain shape casts the shadow of a whole vehicle, in one draw. Before, every part cast its own, each as fine as it is drawn: half of all triangles in
    /// the town were shadows (P-0106; the houses have had this since 2026-12-31).
    /// </summary>
    static class VehicleShadow
    {
        static readonly string[] Within =
        {
            "Seat",
            "_Lining",
            "_CabinLight",
            "_Curtain",
            "_Steel",
            "_Rim", // in the shadow of its tyre
            "_Dial",
            "Indicator",
            "light",
            "Light",
        };
        const int OfABody = 1200; // triangles, at most
        const int OfABus = 3000;
        const float Long = 6f; // metres
        const int OfASmallPart = 70;
        const float Small = 1.7f; // metres

        public static void Give(GameObject car, string gen)
        {
            List<MeshRenderer> casts = Casting(car);
            var corners = new List<Vector3>();
            var faces = new List<int>();
            MeshRenderer largest = casts.OrderByDescending(r => r.GetComponent<MeshFilter>().sharedMesh.bounds.size.sqrMagnitude).First();
            LODGroup levels = largest.GetComponentInParent<LODGroup>();
            Transform on = levels ? levels.transform : largest.transform;
            foreach (MeshRenderer part in casts)
            {
                Add(part, on, corners, faces);
            }

            var shape = new Mesh { name = "SM_Shadow_" + car.name, indexFormat = IndexFormat.UInt16 };
            shape.SetVertices(corners);
            shape.SetTriangles(faces, 0);
            shape.Optimize();
            shape.RecalculateNormals();
            string path = $"{gen}/Vehicles/{shape.name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(shape, path);
            foreach (MeshRenderer r in car.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            var go = new GameObject("Shadow");
            go.transform.SetParent(on, false);
            go.AddComponent<MeshFilter>().sharedMesh = shape;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = MaterialLibrary.ShadowOnly();
            draw.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            Debug.Log($"IDUKKI_SHADOW {car.name}: {casts.Count} parts, now one of {faces.Count / 3} triangles");
        }

        // What casts now; of a part with several levels only the plainest.
        static List<MeshRenderer> Casting(GameObject car)
        {
            var finer = new HashSet<Renderer>();
            foreach (LODGroup group in car.GetComponentsInChildren<LODGroup>())
            {
                LOD[] levels = group.GetLODs();
                finer.UnionWith(levels.Take(levels.Length - 1).SelectMany(l => l.renderers).Except(levels[^1].renderers));
            }

            return car.GetComponentsInChildren<MeshRenderer>()
                .Where(r => r.enabled && r.shadowCastingMode != ShadowCastingMode.Off && !finer.Contains(r))
                .Where(r => r.TryGetComponent(out MeshFilter shown) && shown.sharedMesh)
                .ToList();
        }

        static void Add(MeshRenderer part, Transform on, List<Vector3> corners, List<int> faces)
        {
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            float size = mesh.bounds.size.magnitude;
            int most =
                size < Small ? OfASmallPart
                : size > Long ? OfABus
                : OfABody;
            int level = 0;
            while (level < mesh.lodCount - 1 && Triangles(mesh, level) > most)
            {
                level++;
            }

            Vector3[] from = mesh.vertices;
            Matrix4x4 to = on.worldToLocalMatrix * part.transform.localToWorldMatrix;
            var taken = new Dictionary<int, int>();
            for (int sub = 0; sub < mesh.subMeshCount; sub++)
            {
                Material look = part.sharedMaterials[Mathf.Min(sub, part.sharedMaterials.Length - 1)];
                // Light comes through the glass, and nobody sees the shadow of a seat under a roof.
                if (look && (look.renderQueue >= (int)RenderQueue.Transparent || Within.Any(look.name.Contains)))
                {
                    continue;
                }

                foreach (int i in mesh.GetTriangles(sub, level, true))
                {
                    if (!taken.TryGetValue(i, out int at))
                    {
                        taken[i] = at = corners.Count;
                        corners.Add(to.MultiplyPoint3x4(from[i]));
                    }

                    faces.Add(at);
                }
            }
        }

        static int Triangles(Mesh mesh, int level) =>
            Enumerable.Range(0, mesh.subMeshCount).Sum(sub => (int)mesh.GetLod(sub, level).indexCount) / 3;
    }
}
