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
    /// and far away three cards with pictures of it, from the side and from above, so whole hillsides of forest stay cheap to draw.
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
            Material Bark(string name, string set, Color tint) => MaterialLibrary.Pbr("M_Bark_" + name, set, 2f, tint);
            Material bark = Bark("Brown", "BarkBrown", new Color(0.80f, 0.74f, 0.68f)), grey = Bark("Grey", "BarkBrown", new Color(1.05f, 1.04f, 0.98f)), pale = Bark("Pale", "BarkBrown", new Color(1.65f, 1.55f, 1.38f)), palmBark = Bark("Palm", "BarkPalm", new Color(0.85f, 0.82f, 0.76f)), culm = MaterialLibrary.Plain("M_Bamboo_Culm", new Color(0.30f, 0.36f, 0.12f), 0.45f);
            // Every tree has its leaves on one sheet and so one material: Tools/blender/make_leaf_sheet.py, make_trees.py.
            Material leaf = MaterialLibrary.Foliage("M_Leaves_Idukki", MaterialLibrary.Load<Texture2D>(Textures + "T_Leaves_Idukki_Albedo.png"), Color.white);
            Material Garden(string kind, string picture, Color? tint = null) => MaterialLibrary.Foliage("M_Leaves_" + kind, MaterialLibrary.Load<Texture2D>(Textures + picture + "_Albedo.png"), tint ?? Color.white);

            // UVs on trunks are 0..1 style from Blender, so bark materials use a plain tiling instead of metres.
            foreach (Material m in new[] { bark, grey, pale, palmBark }) m.SetTextureScale("_BaseMap", new Vector2(1f, 1f));

            Quaternion sunWas = sun.transform.rotation; sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.35f, -0.70f, 0.62f));
            var list = new List<Prototype>
            {
                Make(gen, "Tree_Jackfruit_A", bark, leaf, 0.30f, 0.10f, 0.004f, 0.30f, true),
                Make(gen, "Tree_Mango_A", bark, leaf, 0.30f, 0.10f, 0.004f, 0.32f, true),
                Make(gen, "Tree_Anjili_A", grey, leaf, 0.30f, 0.10f, 0.004f, 0.42f, true),
                Make(gen, "Tree_SilverOak_A", bark, leaf, 0.30f, 0.10f, 0.004f, 0.26f, true),
                Make(gen, "Tree_Murikku_A", grey, leaf, 0.30f, 0.10f, 0.004f, 0.22f, true),
                Make(gen, "Tree_Karuna_A", grey, leaf, 0.30f, 0.10f, 0.004f, 0.24f, true),
                Make(gen, "Tree_RedCedar_A", bark, leaf, 0.30f, 0.10f, 0.004f, 0.34f, true),
                Make(gen, "Tree_Teak_A", pale, leaf, 0.30f, 0.10f, 0.004f, 0.24f, true),
                Make(gen, "Tree_Rubber_A", grey, leaf, 0.30f, 0.10f, 0.004f, 0.20f, true),
                Make(gen, "Tree_Eucalyptus_A", pale, leaf, 0.30f, 0.10f, 0.004f, 0.28f, true),
                Make(gen, "Tree_Coconut_A", palmBark, leaf, 0.30f, 0.10f, 0.004f, 0.20f, true),
                Make(gen, "Tree_Arecanut_A", palmBark, leaf, 0.30f, 0.10f, 0.004f, 0.12f, true),
                Make(gen, "Tree_Fishtail_A", palmBark, leaf, 0.30f, 0.10f, 0.004f, 0.18f, true),
                Make(gen, "Tree_Bamboo_A", culm, leaf, 0.30f, 0.10f, 0.004f, 0.50f, true),
                Make(gen, "Tree_Gulmohar_A", bark, leaf, 0.30f, 0.10f, 0.004f, 0.28f, true),
                Make(gen, "Tree_Jacaranda_A", bark, leaf, 0.30f, 0.10f, 0.004f, 0.24f, true),
                Make(gen, "Tree_TulipTree_A", grey, leaf, 0.30f, 0.10f, 0.004f, 0.30f, true),
                Make(gen, "Tree_Konna_A", bark, leaf, 0.30f, 0.10f, 0.004f, 0.20f, true),
                Make(gen, "Shrub_Cardamom_A", bark, Garden("Cardamom", "T_Cardamom_Fan", new Color(0.86f, 1.0f, 0.80f)), 0.20f, 0.018f, 0.018f, 0f, false),
                Make(gen, "Shrub_Coffee_A", bark, leaf, 0.20f, 0.016f, 0.016f, 0f, false),
                Make(gen, "Shrub_Cocoa_A", bark, leaf, 0.24f, 0.014f, 0.014f, 0f, false),
                Make(gen, "Shrub_Tea_A", bark, leaf, 0.20f, 0.010f, 0.010f, 0f, false),
                Make(gen, "Plant_Cannabis_A", culm, leaf, 0.20f, 0.014f, 0.014f, 0f, false),
                Make(gen, "Plant_Banana_A", MaterialLibrary.Plain("M_Banana_Stem", new Color(0.36f, 0.42f, 0.16f), 0.35f), Garden("Banana", "T_Banana_Leaf"), 0.25f, 0.05f, 0.012f, 0f, true),
                Make(gen, "Shrub_Bougainvillea_A", bark, Garden("Bougainvillea", "T_Bougainvillea_Spray"), 0.22f, 0.012f, 0.012f, 0f, false),
                Make(gen, "Shrub_Croton_A", bark, Garden("Croton", "T_Croton_Fan"), 0.16f, 0.018f, 0.018f, 0f, false),
            };
            sun.transform.rotation = sunWas; return list;
        }

        static Prototype Make(string gen, string name, Material bark, Material leaves, float lod1At, float billboardAt, float cullAt, float trunkRadius, bool billboard, string model = null)
        {
            Mesh m0 = MaterialLibrary.Load<GameObject>(Models + "SM_" + (model ?? name) + "_LOD0.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
            Mesh m1 = MaterialLibrary.Load<GameObject>(Models + "SM_" + (model ?? name) + "_Far1.fbx").GetComponentInChildren<MeshFilter>().sharedMesh;
            Bounds b = m0.bounds; var mats = m0.subMeshCount > 1 ? new[] { bark, leaves } : new[] { leaves };     // card-only plants have no bark part
            Debug.Log($"IDUKKI_VEG {name} bounds centre {b.center} size {b.size} submeshes {m0.subMeshCount}");

            Material billboardMat = null; Mesh billboardMesh = null;
            if (billboard)
            {
                Texture2D tex = Bake(m0, mats, b, gen + "/Vegetation/T_" + name + "_Billboard.png", out float side);
                billboardMat = MaterialLibrary.Foliage("M_" + name + "_Billboard", tex, new Color(0.84f, 0.84f, 0.84f), 0f);
                billboardMesh = FarPictures(b, name, side); AssetDatabase.CreateAsset(billboardMesh, gen + "/Vegetation/SM_" + name + "_Billboard.asset");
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
                var group = root.AddComponent<LODGroup>(); group.fadeMode = LODFadeMode.CrossFade; for (int i = 0; i < lods.Count; i++) { LOD l = lods[i]; l.fadeTransitionWidth = 0.3f; lods[i] = l; } group.SetLODs(lods.ToArray()); group.RecalculateBounds();
                if (solid && trunkRadius > 0f) { var c = root.AddComponent<CapsuleCollider>(); c.radius = trunkRadius; c.height = 5f; c.center = new Vector3(0, 2.2f, 0); }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, gen + "/Vegetation/" + root.name + ".prefab"); Object.DestroyImmediate(root); return prefab;
            }
            return new Prototype { Name = name, Prefab = Assemble(false), SolidPrefab = trunkRadius > 0f ? Assemble(true) : null, Height = b.size.y };
        }

        /// <summary>A clump of grass for the terrain's details: one mesh, one material for all kinds, drawn many at a time, no shadow of its own.</summary>
        public static GameObject Grass(string name)
        {
            string path = $"{WorldBuild.Gen}/Vegetation/PF_Grass_{name}.prefab"; var made = AssetDatabase.LoadAssetAtPath<GameObject>(path); if (made) return made; var paint = AssetDatabase.LoadAssetAtPath<Material>(WorldBuild.Gen + "/Materials/M_Grass_Idukki.mat");
            if (!paint) { paint = new Material(MaterialLibrary.Load<Shader>("Assets/_Project/Art/Shaders/IdukkiGrass.shader")) { enableInstancing = true }; paint.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>(Textures + "T_Grass_Idukki_Albedo.png")); paint = MaterialLibrary.Save(paint, "M_Grass_Idukki"); }
            var go = new GameObject("PF_Grass_" + name); go.AddComponent<MeshFilter>().sharedMesh = MaterialLibrary.Load<GameObject>($"Assets/_Project/Art/Vegetation/Models/SM_Grass_{name}.fbx").GetComponentInChildren<MeshFilter>().sharedMesh; var draw = go.AddComponent<MeshRenderer>(); draw.sharedMaterial = paint; draw.shadowCastingMode = ShadowCastingMode.Off;
            made = PrefabUtility.SaveAsPrefabAsset(go, path); Object.DestroyImmediate(go); return made;
        }

        static bool _warm;

        /// <summary>The picture of a tree for far off: seen from the side (left, <paramref name="side"/> of the width) and from straight above (right). Without the second a hillside seen from a height is a field of crosses.</summary>
        static Texture2D Bake(Mesh mesh, Material[] mats, Bounds b, string path, out float side)
        {
            if (!_warm) { _warm = true; Look(mesh, mats, b, false, out _, out _); }          // the first picture of a run comes before the light of the sky is there, and is dark
            Color32[] a = Look(mesh, mats, b, false, out int wa, out int h), c = Look(mesh, mats, b, true, out int wc, out _); int w = wa + wc; var all = new Color32[w * h]; side = wa / (float)w;
            for (int y = 0; y < h; y++) { System.Array.Copy(a, y * wa, all, y * w, wa); System.Array.Copy(c, y * wc, all, y * w + wa, wc); }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); tex.SetPixels32(all); tex.Apply(); File.WriteAllBytes(path, tex.EncodeToPNG()); Object.DestroyImmediate(tex); AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); return MaterialLibrary.Load<Texture2D>(path);
        }

        /// <summary>Renders the full-detail tree twice (black and white backgrounds) to recover colour and transparency, and saves it as a texture.</summary>
        static Color32[] Look(Mesh mesh, Material[] mats, Bounds b, bool above, out int w, out int h)
        {
            Vector3 origin = new Vector3(0, -4000, 0); var go = new GameObject("BakeSubject"); go.transform.position = origin;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            float half = Mathf.Max(b.extents.x, b.extents.z) * 1.02f, halfY = above ? half : b.extents.y * 1.02f; h = 512; w = Mathf.Clamp(Mathf.RoundToInt(h * half / halfY / 4f) * 4, 96, 512);
            var camGo = new GameObject("BakeCamera"); var cam = camGo.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = halfY; cam.aspect = half / halfY;
            cam.nearClipPlane = 0.5f; cam.farClipPlane = 400f; cam.clearFlags = CameraClearFlags.SolidColor; cam.allowHDR = false; cam.allowMSAA = false;
            cam.transform.position = origin + new Vector3(b.center.x, b.center.y, b.center.z - 200f); cam.transform.rotation = Quaternion.identity;
            if (above) { cam.transform.position = origin + b.center + Vector3.up * 200f; cam.transform.rotation = Quaternion.Euler(90f, 0f, 0f); }
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32); cam.targetTexture = rt;
            int wide = w, tall = h;
            Color32[] Shot(Color bg)
            {
                cam.backgroundColor = bg; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(wide, tall, TextureFormat.RGBA32, false);
                t.ReadPixels(new Rect(0, 0, wide, tall), 0, 0); t.Apply(); RenderTexture.active = null; var px = t.GetPixels32(); Object.DestroyImmediate(t); return px;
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
                if (mats[i].HasProperty("_Through")) { unlit[i].SetFloat("_AlphaClip", 1f); unlit[i].SetFloat("_Cutoff", 0.35f); unlit[i].EnableKeyword("_ALPHATEST_ON"); }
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
            if (n == 0) throw new System.InvalidOperationException("Billboard bake produced an empty image for " + mesh.name);
            var fill = new Color32((byte)(sr / n), (byte)(sg / n), (byte)(sb / n), 0);
            for (int i = 0; i < outPx.Length; i++) if (outPx[i].a < 8) outPx[i] = fill;      // foliage colour under transparent pixels avoids dark halos
            cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(camGo); Object.DestroyImmediate(go); return outPx;
        }

        static Mesh FarPictures(Bounds b, string name, float side)
        {
            float half = Mathf.Max(b.extents.x, b.extents.z) * 1.02f, y0 = b.center.y - b.extents.y * 1.02f, y1 = b.center.y + b.extents.y * 1.02f; Vector3 c = new Vector3(b.center.x, 0, b.center.z);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var nrm = new List<Vector3>(); var tri = new List<int>();
            foreach (Vector3 axis in new[] { Vector3.right, Vector3.forward })
            {
                int i = v.Count; v.Add(c - axis * half + Vector3.up * y0); v.Add(c + axis * half + Vector3.up * y0); v.Add(c + axis * half + Vector3.up * y1); v.Add(c - axis * half + Vector3.up * y1);
                uv.AddRange(new[] { new Vector2(0, 0), new Vector2(side, 0), new Vector2(side, 1), new Vector2(0, 1) });
                for (int k = 0; k < 4; k++) nrm.Add(Vector3.up);     // lit like the top of a crown, the same from every side
                tri.AddRange(new[] { i, i + 3, i + 2, i, i + 2, i + 1 });
            }
            // The crown from above, lying in its middle.
            { int i = v.Count; float y = b.center.y + b.extents.y * 0.36f; v.Add(c + new Vector3(-half, y, -half)); v.Add(c + new Vector3(half, y, -half)); v.Add(c + new Vector3(half, y, half)); v.Add(c + new Vector3(-half, y, half)); uv.AddRange(new[] { new Vector2(side, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(side, 1) }); for (int k = 0; k < 4; k++) nrm.Add(Vector3.up); tri.AddRange(new[] { i, i + 3, i + 2, i, i + 2, i + 1 }); }
            var m = new Mesh { name = "SM_" + name + "_Billboard" }; m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(nrm); m.SetTriangles(tri, 0); m.RecalculateBounds(); return m;
        }
    }
}
