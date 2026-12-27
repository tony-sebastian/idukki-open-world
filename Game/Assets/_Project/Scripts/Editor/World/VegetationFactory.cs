using System.Collections.Generic;
using System.IO;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds tree and shrub prefabs with three detail levels: full mesh near the camera, simplified mesh at mid distance,
    /// and a baked two-card billboard far away, so whole hillsides of forest stay cheap to draw.
    /// </summary>
    public static class VegetationFactory
    {
        public sealed class Prototype { public string Name; public GameObject Prefab, SolidPrefab; public float Height; }

        const string Models = "Assets/_Project/Art/Vegetation/Models/", Textures = "Assets/_Project/Art/Vegetation/Textures/";

        public static List<Prototype> Build(string gen, Light sun)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                throw new System.InvalidOperationException("Tree billboards are rendered during import, so the importer needs a graphics device. Do not pass -nographics (see docs/BUILD.md).");
            AssetDatabase.CreateFolder(gen, "Vegetation");
            Material bark = MaterialLibrary.Pbr("M_Bark_Brown", "BarkBrown", 2f, new Color(0.80f, 0.74f, 0.68f));
            Material palmBark = MaterialLibrary.Pbr("M_Bark_Palm", "BarkPalm", 1.5f, new Color(0.85f, 0.82f, 0.76f));
            // No two kinds of tree have the same green: fresh, blue-dark, yellowish, silver, and the copper red of young mango and cinnamon leaves.
            Material Leaves(string kind, Color tint) => MaterialLibrary.Foliage("M_Leaves_" + kind, MaterialLibrary.Load<Texture2D>(Textures + "T_LeafCluster_Broadleaf_Albedo.png"), tint);
            Material leaf = Leaves("Broadleaf", new Color(1.04f, 0.86f, 0.92f)), dark = Leaves("Dark", new Color(0.86f, 0.82f, 0.92f)), light = Leaves("Light", new Color(1.20f, 0.94f, 0.80f)), copper = Leaves("Copper", new Color(1.75f, 0.82f, 0.62f)), silver = Leaves("Silver", new Color(1.12f, 1.10f, 1.16f));
            Material Flowers(string kind) => MaterialLibrary.Foliage("M_Leaves_" + kind, MaterialLibrary.Load<Texture2D>(Textures + "T_LeafCluster_" + kind + "_Albedo.png"), Color.white);
            Material Garden(string kind, string picture) => MaterialLibrary.Foliage("M_Leaves_" + kind, MaterialLibrary.Load<Texture2D>(Textures + picture + "_Albedo.png"), Color.white);
            Material frond = MaterialLibrary.Foliage("M_Leaves_PalmFrond", MaterialLibrary.Load<Texture2D>(Textures + "T_Palm_Frond_Albedo.png"), new Color(0.82f, 0.94f, 0.68f));
            Material cardamom = MaterialLibrary.Foliage("M_Leaves_Cardamom", MaterialLibrary.Load<Texture2D>(Textures + "T_Cardamom_Fan_Albedo.png"), new Color(0.86f, 1.0f, 0.80f));

            // UVs on trunks are 0..1 style from Blender, so bark materials use a plain tiling instead of metres.
            bark.SetTextureScale("_BaseMap", new Vector2(1f, 1f)); palmBark.SetTextureScale("_BaseMap", new Vector2(1f, 1f));

            Quaternion sunWas = sun.transform.rotation; sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.35f, -0.70f, 0.62f));
            var list = new List<Prototype>
            {
                Make(gen, "Tree_Broadleaf_A", bark, leaf, 0.34f, 0.10f, 0.004f, 0.30f, true),
                Make(gen, "Tree_Broadleaf_B", bark, dark, 0.34f, 0.10f, 0.004f, 0.36f, true),
                Make(gen, "Tree_Broadleaf_C", bark, light, 0.34f, 0.10f, 0.004f, 0.22f, true),
                Make(gen, "Tree_Coconut_A", palmBark, frond, 0.30f, 0.09f, 0.004f, 0.20f, true),
                Make(gen, "Shrub_Cardamom_A", bark, cardamom, 0.20f, 0.018f, 0.018f, 0f, false),
                Make(gen, "Tree_Copper_A", bark, copper, 0.34f, 0.10f, 0.004f, 0.22f, true, "Tree_Flowering_A"),
                Make(gen, "Tree_SilverOak_A", bark, silver, 0.34f, 0.10f, 0.004f, 0.30f, true, "Tree_Broadleaf_B"),
                Make(gen, "Tree_Gulmohar_A", bark, Flowers("Gulmohar"), 0.34f, 0.10f, 0.004f, 0.26f, true),
                Make(gen, "Tree_Konna_A", bark, Flowers("Konna"), 0.34f, 0.10f, 0.004f, 0.20f, true, "Tree_Flowering_A"),
                Make(gen, "Tree_Jacaranda_A", bark, Flowers("Jacaranda"), 0.34f, 0.10f, 0.004f, 0.24f, true, "Tree_Broadleaf_C"),
                Make(gen, "Tree_TulipTree_A", bark, Flowers("TulipTree"), 0.34f, 0.10f, 0.004f, 0.30f, true, "Tree_Broadleaf_A"),
                Make(gen, "Plant_Banana_A", MaterialLibrary.Plain("M_Banana_Stem", new Color(0.36f, 0.42f, 0.16f), 0.35f), Garden("Banana", "T_Banana_Leaf"), 0.25f, 0.05f, 0.012f, 0f, true),
                Make(gen, "Shrub_Bougainvillea_A", bark, Garden("Bougainvillea", "T_Bougainvillea_Spray"), 0.22f, 0.012f, 0.012f, 0f, false),
                Make(gen, "Shrub_Croton_A", bark, Garden("Croton", "T_Croton_Fan"), 0.16f, 0.018f, 0.018f, 0f, false),
            };
            sun.transform.rotation = sunWas; return list;
        }

        static Prototype Make(string gen, string name, Material bark, Material leaves, float lod1At, float billboardAt, float cullAt, float trunkRadius, bool billboard, string model = null)
        {
            Mesh m0 = MaterialLibrary.Load<GameObject>(Models + "SM_" + (model ?? name) + "_LOD0.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
            Mesh m1 = MaterialLibrary.Load<GameObject>(Models + "SM_" + (model ?? name) + "_LOD1.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
            Bounds b = m0.bounds; var mats = m0.subMeshCount > 1 ? new[] { bark, leaves } : new[] { leaves };     // card-only plants have no bark part
            Debug.Log($"IDUKKI_VEG {name} bounds centre {b.center} size {b.size} submeshes {m0.subMeshCount}");

            Material billboardMat = null; Mesh billboardMesh = null;
            if (billboard)
            {
                Texture2D tex = Bake(m0, mats, b, gen + "/Vegetation/T_" + name + "_Billboard.png");
                billboardMat = MaterialLibrary.Foliage("M_" + name + "_Billboard", tex, Color.white); billboardMat.SetFloat("_Smoothness", 0f);
                billboardMesh = CrossedQuads(b, name); AssetDatabase.CreateAsset(billboardMesh, gen + "/Vegetation/SM_" + name + "_Billboard.asset");
            }

            GameObject Assemble(bool solid)
            {
                var root = new GameObject("PF_" + name + (solid ? "_Solid" : "")); var lods = new List<LOD>();
                Renderer Child(string n, Mesh mesh, Material[] ms, ShadowCastingMode shadows)
                {
                    var g = new GameObject(n); g.transform.SetParent(root.transform, false); g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = ms; r.shadowCastingMode = shadows; return r;
                }
                lods.Add(new LOD(lod1At, new[] { Child("LOD0", m0, mats, ShadowCastingMode.On) }));
                lods.Add(new LOD(billboard ? billboardAt : cullAt, new[] { Child("LOD1", m1, mats, ShadowCastingMode.On) }));
                if (billboard) lods.Add(new LOD(cullAt, new[] { Child("LOD2", billboardMesh, new[] { billboardMat }, ShadowCastingMode.Off) }));
                var group = root.AddComponent<LODGroup>(); group.fadeMode = LODFadeMode.None; group.SetLODs(lods.ToArray()); group.RecalculateBounds();
                if (solid && trunkRadius > 0f) { var c = root.AddComponent<CapsuleCollider>(); c.radius = trunkRadius; c.height = 5f; c.center = new Vector3(0, 2.2f, 0); }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, gen + "/Vegetation/" + root.name + ".prefab"); Object.DestroyImmediate(root); return prefab;
            }
            return new Prototype { Name = name, Prefab = Assemble(false), SolidPrefab = trunkRadius > 0f ? Assemble(true) : null, Height = b.size.y };
        }

        /// <summary>Renders the full-detail tree twice (black and white backgrounds) to recover colour and transparency, and saves it as a texture.</summary>
        static Texture2D Bake(Mesh mesh, Material[] mats, Bounds b, string path)
        {
            Vector3 origin = new Vector3(0, -4000, 0); var go = new GameObject("BakeSubject"); go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            float half = Mathf.Max(b.extents.x, b.extents.z) * 1.02f, halfY = b.extents.y * 1.02f; int h = 512, w = Mathf.Clamp(Mathf.RoundToInt(h * half / halfY / 4f) * 4, 96, 512);
            var camGo = new GameObject("BakeCamera"); var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = halfY; cam.aspect = half / halfY;
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 400f; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowHDR = false; cam.allowMSAA = false;
            cam.transform.position = origin + new Vector3(b.center.x, b.center.y, b.center.z - 200f); cam.transform.rotation = Quaternion.identity;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
            Color32[] Shot(Color bg)
            {
                cam.backgroundColor = bg; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; var px = t.GetPixels32(); Object.DestroyImmediate(t); return px;
            }
            Color32[] onBlack = Shot(Color.black), onWhite = Shot(Color.white); var alpha = new int[onBlack.Length];
            for (int i = 0; i < alpha.Length; i++) alpha[i] = 255 - Mathf.Clamp(Mathf.Max(onWhite[i].r - onBlack[i].r, Mathf.Max(onWhite[i].g - onBlack[i].g, onWhite[i].b - onBlack[i].b)), 0, 255);
            var outPx = new Color32[onBlack.Length]; long sr = 0, sg = 0, sb = 0, n = 0;
            // A second pass with unlit copies of the materials gives the true surface colour; the lit image is rescaled to that
            // average so the billboard keeps its shading detail but is not "lit twice" when the game lights it again.
            var renderer = go.GetComponent<MeshRenderer>(); var unlit = new Material[mats.Length];
            for (int i = 0; i < mats.Length; i++)
            {
                unlit[i] = new Material(Shader.Find("Universal Render Pipeline/Unlit")); unlit[i].SetTexture("_BaseMap", mats[i].GetTexture("_BaseMap")); unlit[i].SetColor("_BaseColor", mats[i].GetColor("_BaseColor"));
                unlit[i].SetTextureScale("_BaseMap", mats[i].GetTextureScale("_BaseMap")); unlit[i].SetFloat("_Cull", 0f);
                if (mats[i].IsKeywordEnabled("_ALPHATEST_ON")) { unlit[i].SetFloat("_AlphaClip", 1f); unlit[i].SetFloat("_Cutoff", 0.35f); unlit[i].EnableKeyword("_ALPHATEST_ON"); }
            }
            renderer.sharedMaterials = unlit; Color32[] albedo = Shot(Color.black); double litSum = 0, albSum = 0;
            for (int i = 0; i < onBlack.Length; i++) { litSum += onBlack[i].r + onBlack[i].g + onBlack[i].b; albSum += albedo[i].r + albedo[i].g + albedo[i].b; }
            float gain = litSum > 0 ? Mathf.Clamp((float)(albSum / litSum), 0.3f, 3f) : 1f;
            for (int i = 0; i < onBlack.Length; i++)
            {
                float shade = Mathf.Lerp(1f, gain, 1f); Color32 c = onBlack[i];
                onBlack[i] = new Color32((byte)Mathf.Min(255, c.r * shade), (byte)Mathf.Min(255, c.g * shade), (byte)Mathf.Min(255, c.b * shade), 255);
            }
            foreach (var u in unlit) Object.DestroyImmediate(u);
            for (int i = 0; i < outPx.Length; i++)
            {
                int a = alpha[i];
                outPx[i] = new Color32(onBlack[i].r, onBlack[i].g, onBlack[i].b, (byte)a);
                if (a > 200) { sr += onBlack[i].r; sg += onBlack[i].g; sb += onBlack[i].b; n++; }
            }
            if (n == 0) throw new System.InvalidOperationException("Billboard bake produced an empty image for " + path);
            var fill = new Color32((byte)(sr / n), (byte)(sg / n), (byte)(sb / n), 0);
            for (int i = 0; i < outPx.Length; i++) if (outPx[i].a < 8) outPx[i] = fill;      // foliage colour under transparent pixels avoids dark halos
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.SetPixels32(outPx); tex.Apply(); File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); Object.DestroyImmediate(go); Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); return MaterialLibrary.Load<Texture2D>(path);
        }

        static Mesh CrossedQuads(Bounds b, string name)
        {
            float half = Mathf.Max(b.extents.x, b.extents.z) * 1.02f, y0 = b.center.y - b.extents.y * 1.02f, y1 = b.center.y + b.extents.y * 1.02f; Vector3 c = new Vector3(b.center.x, 0, b.center.z);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var nrm = new List<Vector3>(); var tri = new List<int>();
            foreach (Vector3 axis in new[] { Vector3.right, Vector3.forward })
            {
                int i = v.Count; v.Add(c - axis * half + Vector3.up * y0); v.Add(c + axis * half + Vector3.up * y0); v.Add(c + axis * half + Vector3.up * y1); v.Add(c - axis * half + Vector3.up * y1);
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
                for (int k = 0; k < 4; k++) nrm.Add(Vector3.up);     // lit like the top of a crown, the same from every side
                tri.AddRange(new[] { i, i + 3, i + 2, i, i + 2, i + 1 });
            }
            var m = new Mesh { name = "SM_" + name + "_Billboard" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(nrm); m.SetTriangles(tri, 0); m.RecalculateBounds(); return m;
        }
    }
}
