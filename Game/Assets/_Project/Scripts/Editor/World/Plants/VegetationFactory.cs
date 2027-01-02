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
    public static partial class VegetationFactory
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

        public static List<Prototype> Build(string gen) => new Kinds(gen).Run();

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
        ) => new OneKind(gen, name, bark, leaves, lod1At, billboardAt, cullAt, trunkRadius, billboard, model).Run();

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
                paint = new Material(MaterialLibrary.Load<Shader>("Packages/com.tonysebastian.openworld/Shaders/Grass.shader"))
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
