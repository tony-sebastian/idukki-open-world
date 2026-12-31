using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds tree and shrub prefabs with three detail levels: full mesh near the camera, simplified mesh at mid distance,
    /// and far away one card with pictures of it from all round (FarTreeBaker), so whole hillsides of forest stay cheap to draw.
    /// </summary>
    public static class VegetationFactory
    {
        public sealed class Prototype
        {
            public string Name { get; set; }
            public GameObject Prefab { get; set; }
            public GameObject SolidPrefab { get; set; }
            public float Height { get; set; }
        }

        const string Models = "Assets/_Project/Art/Vegetation/Models/";
        const string Textures = "Assets/_Project/Art/Vegetation/Textures/";

        public static List<Prototype> Build(string gen)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
            {
                throw new System.InvalidOperationException(
                    "The pictures of far trees are taken during import, so the importer needs a graphics device. Do not pass -nographics (see docs/BUILD.md)."
                );
            }

            AssetDatabase.CreateFolder(gen, "Vegetation");
            Material Bark(string name, string set, Color tint) => MaterialLibrary.Bark("M_Bark_" + name, set, tint);
            Material bark = Bark("Brown", "BarkBrown", new Color(0.80f, 0.74f, 0.68f));
            Material grey = Bark("Grey", "BarkBrown", new Color(1.05f, 1.04f, 0.98f));
            Material pale = Bark("Pale", "BarkBrown", new Color(1.65f, 1.55f, 1.38f));
            Material palmBark = Bark("Palm", "BarkPalm", new Color(0.85f, 0.82f, 0.76f));
            Material culm = Bark("Bamboo", null, new Color(0.30f, 0.36f, 0.12f));
            // Every tree has its leaves on one sheet and so one material: Tools/blender/make_leaf_sheet.py, make_trees.py.
            Material leaf = MaterialLibrary.Foliage(
                "M_Leaves_Idukki",
                MaterialLibrary.Load<Texture2D>(Textures + "T_Leaves_Idukki_Albedo.png"),
                Color.white
            );
            Material Garden(string kind, string picture, Color? tint = null) =>
                MaterialLibrary.Foliage(
                    "M_Leaves_" + kind,
                    MaterialLibrary.Load<Texture2D>(Textures + picture + "_Albedo.png"),
                    tint ?? Color.white
                );

            // UVs on trunks are 0..1 style from Blender, so bark materials use a plain tiling instead of metres.
            foreach (Material m in new[] { bark, grey, pale, palmBark })
            {
                m.SetTextureScale("_BaseMap", new Vector2(1f, 1f));
            }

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
                Make(
                    gen,
                    "Shrub_Cardamom_A",
                    bark,
                    Garden("Cardamom", "T_Cardamom_Fan", new Color(0.86f, 1.0f, 0.80f)),
                    0.20f,
                    0.018f,
                    0.018f,
                    0f,
                    false
                ),
                Make(gen, "Shrub_Coffee_A", bark, leaf, 0.20f, 0.016f, 0.016f, 0f, false),
                Make(gen, "Shrub_Cocoa_A", bark, leaf, 0.24f, 0.014f, 0.014f, 0f, false),
                Make(gen, "Shrub_Tea_A", bark, leaf, 0.20f, 0.010f, 0.010f, 0f, false),
                Make(gen, "Plant_Cannabis_A", culm, leaf, 0.20f, 0.014f, 0.014f, 0f, false),
                Make(
                    gen,
                    "Plant_Banana_A",
                    Bark("Banana", null, new Color(0.36f, 0.42f, 0.16f)),
                    Garden("Banana", "T_Banana_Leaf"),
                    0.25f,
                    0.05f,
                    0.012f,
                    0f,
                    true
                ),
                Make(
                    gen,
                    "Shrub_Bougainvillea_A",
                    bark,
                    Garden("Bougainvillea", "T_Bougainvillea_Spray"),
                    0.22f,
                    0.012f,
                    0.012f,
                    0f,
                    false
                ),
                Make(gen, "Shrub_Croton_A", bark, Garden("Croton", "T_Croton_Fan"), 0.16f, 0.018f, 0.018f, 0f, false),
            };
            return list;
        }

        static Prototype Make(
            string gen,
            string name,
            Material bark,
            Material leaves,
            float lod1At,
            float billboardAt,
            float cullAt,
            float trunkRadius,
            bool billboard,
            string model = null
        )
        {
            Mesh m0 = MaterialLibrary
                .Load<GameObject>(Models + "SM_" + (model ?? name) + "_LOD0.fbx")
                .GetComponentInChildren<MeshFilter>()
                .sharedMesh;
            Mesh m1 = MaterialLibrary
                .Load<GameObject>(Models + "SM_" + (model ?? name) + "_Far1.fbx")
                .GetComponentInChildren<MeshFilter>()
                .sharedMesh;
            Bounds b = m0.bounds;
            var mats = m0.subMeshCount > 1 ? new[] { bark, leaves } : new[] { leaves }; // card-only plants have no bark part
            Debug.Log($"IDUKKI_VEG {name} bounds centre {b.center} size {b.size} submeshes {m0.subMeshCount}");

            Material billboardMat = null;
            Mesh billboardMesh = null;
            if (billboard)
            {
                (billboardMesh, billboardMat) = FarTreeBaker.Bake(gen, name, m0, mats, b);
            }

            GameObject Assemble(bool solid)
            {
                var root = new GameObject("PF_" + name + (solid ? "_Solid" : ""));
                var lods = new List<LOD>();
                Renderer Child(string n, Mesh mesh, Material[] ms, ShadowCastingMode shadows)
                {
                    var g = new GameObject(n);
                    g.transform.SetParent(root.transform, false);
                    g.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = g.AddComponent<MeshRenderer>();
                    r.sharedMaterials = ms;
                    r.shadowCastingMode = shadows;
                    return r;
                }
                lods.Add(new LOD(lod1At, new[] { Child("LOD0", m0, mats, ShadowCastingMode.On) }));
                lods.Add(new LOD(billboard ? billboardAt : cullAt, new[] { Child("LOD1", m1, mats, ShadowCastingMode.On) }));
                if (billboard)
                {
                    lods.Add(new LOD(cullAt, new[] { Child("LOD2", billboardMesh, new[] { billboardMat }, ShadowCastingMode.Off) }));
                }

                var group = root.AddComponent<LODGroup>();
                group.fadeMode = LODFadeMode.CrossFade;
                for (int i = 0; i < lods.Count; i++)
                {
                    LOD l = lods[i];
                    l.fadeTransitionWidth = 0.3f;
                    lods[i] = l;
                }
                group.SetLODs(lods.ToArray());
                group.RecalculateBounds();
                if (solid && trunkRadius > 0f)
                {
                    var c = root.AddComponent<CapsuleCollider>();
                    c.radius = trunkRadius;
                    c.height = 5f;
                    c.center = new Vector3(0, 2.2f, 0);
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, gen + "/Vegetation/" + root.name + ".prefab");
                Object.DestroyImmediate(root);
                return prefab;
            }
            return new Prototype
            {
                Name = name,
                Prefab = Assemble(false),
                SolidPrefab = trunkRadius > 0f ? Assemble(true) : null,
                Height = b.size.y,
            };
        }

        /// <summary>A clump of grass for the terrain's details: one mesh, one material for all kinds, drawn many at a time, no shadow of its own.</summary>
        public static GameObject Grass(string name)
        {
            string path = $"{WorldBuild.Gen}/Vegetation/PF_Grass_{name}.prefab";
            var made = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (made)
            {
                return made;
            }

            var paint = AssetDatabase.LoadAssetAtPath<Material>(WorldBuild.Gen + "/Materials/M_Grass_Idukki.mat");
            if (!paint)
            {
                paint = new Material(MaterialLibrary.Load<Shader>("Assets/_Project/Art/Shaders/IdukkiGrass.shader"))
                {
                    enableInstancing = true,
                };
                paint.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>(Textures + "T_Grass_Idukki_Albedo.png"));
                paint = MaterialLibrary.Save(paint, "M_Grass_Idukki");
            }
            var go = new GameObject("PF_Grass_" + name);
            go.AddComponent<MeshFilter>().sharedMesh = MaterialLibrary
                .Load<GameObject>($"Assets/_Project/Art/Vegetation/Models/SM_Grass_{name}.fbx")
                .GetComponentInChildren<MeshFilter>()
                .sharedMesh;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterial = paint;
            draw.shadowCastingMode = ShadowCastingMode.Off;
            made = PrefabUtility.SaveAsPrefabAsset(go, path);
            Object.DestroyImmediate(go);
            return made;
        }
    }
}
