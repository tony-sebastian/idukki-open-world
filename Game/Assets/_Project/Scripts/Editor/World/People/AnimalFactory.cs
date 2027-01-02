using System.Collections.Generic;
using Idukki.Animals;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>What lives in the water: the mesh and skin of the fish, the crocodile's prefab, and the scene objects that bring them to life.</summary>
    public static class AnimalFactory
    {
        const string Dir = "Assets/_Project/Art/Animals/";

        public static void Create(string gen)
        {
            string folder = gen + "/Animals";
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(gen, "Animals");
            }

            Mesh fish = Fish();
            AssetDatabase.CreateAsset(fish, folder + "/SM_Fish.asset");
            var skin = new Material(Shader.Find("OpenWorld/Fish")) { enableInstancing = true };
            skin.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>(Dir + "Fish/T_Fish_Albedo.png"));
            skin = MaterialLibrary.Save(skin, "M_Fish");
            var life = new GameObject("Water Life");
            life.AddComponent<FishSchools>().Configure(fish, skin);
            life.AddComponent<WaterLife>().Configure(Crocodile(folder));
        }

        // The outline is the one Tools/assets/make_fish_skin.py draws: one metre long, head at +z, as thick as half its height. The fins are part of a flat
        // sheet through the middle.
        static Mesh Fish()
        {
            const int Rows = 22;
            const int Round = 12;
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new List<int>();
            const float Tall = 0.25f; // v of 1 in the picture is a quarter of the length
            float Shape(float u)
            {
                float s = Mathf.Clamp01((u - 0.03f) / 0.78f);
                return Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.62f))), 0.85f) + 0.20f * Mathf.Clamp01(s * 1.6f);
            }
            for (int r = 0; r <= Rows; r++)
            {
                for (int k = 0; k <= Round; k++)
                {
                    float u = Mathf.Lerp(0.032f, 0.812f, (float)r / Rows);
                    float a = 2f * Mathf.PI * k / Round;
                    float up = 0.40f * Shape(u);
                    float down = 0.34f * Shape(u);
                    float y = Mathf.Cos(a) * (Mathf.Cos(a) > 0f ? up : down);
                    float thick =
                        Mathf.Sin(a) * (up + down) * 0.5f * Tall * 0.52f * Mathf.Lerp(1f, 0.35f, Mathf.Clamp01((u - 0.5f) / 0.31f));
                    v.Add(new Vector3(thick, y * Tall, 0.5f - u));
                    uv.Add(new Vector2(u, y * 0.5f + 0.5f));
                    if (r < Rows && k < Round)
                    {
                        int o = r * (Round + 1) + k;
                        t.AddRange(new[] { o, o + 1, o + Round + 1, o + 1, o + Round + 2, o + Round + 1 });
                    }
                }
            }

            int f = v.Count;
            const int Strips = 14;
            for (int r = 0; r <= Strips; r++)
            {
                float u = Mathf.Lerp(0.30f, 1f, (float)r / Strips);
                foreach (float y in new[] { -1f, 1f })
                {
                    v.Add(new Vector3(0f, y * Tall, 0.5f - u));
                    uv.Add(new Vector2(u, y * 0.5f + 0.5f));
                }
                if (r < Strips)
                {
                    int o = f + r * 2;
                    t.AddRange(new[] { o, o + 1, o + 2, o + 1, o + 3, o + 2 });
                }
            }
            var m = new Mesh { name = "SM_Fish" };
            m.SetVertices(v);
            m.SetUVs(0, uv);
            m.SetTriangles(t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }

        static GameObject Crocodile(string folder)
        {
            string at = Dir + "Mugger/";
            Material skin = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            skin.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>(at + "T_Mugger_Albedo.png"));
            skin.SetTexture("_BumpMap", MaterialLibrary.Load<Texture2D>(at + "T_Mugger_Normal.png"));
            skin.EnableKeyword("_NORMALMAP");
            var mask = MaterialLibrary.Load<Texture2D>(at + "T_Mugger_Mask.png");
            skin.SetTexture("_MetallicGlossMap", mask);
            skin.EnableKeyword("_METALLICSPECGLOSSMAP");
            skin.SetTexture("_OcclusionMap", mask);
            skin.EnableKeyword("_OCCLUSIONMAP");
            skin.SetFloat("_Smoothness", 1f);
            skin = MaterialLibrary.Save(skin, "M_Mugger");
            var go = (GameObject)Object.Instantiate(MaterialLibrary.Load<GameObject>(at + "SM_Animal_Mugger.fbx"));
            go.name = "PF_Animal_Mugger";
            foreach (Animator a in go.GetComponentsInChildren<Animator>())
            {
                Object.DestroyImmediate(a);
            }

            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.sharedMaterial = skin;
                r.updateWhenOffscreen = false;
                r.localBounds = new Bounds(r.localBounds.center, r.localBounds.size + Vector3.one * 1.2f);
            }
            var root = new GameObject("PF_Animal_Mugger");
            go.transform.SetParent(root.transform, false);
            go.name = "Body";
            root.AddComponent<Crocodile>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, folder + "/PF_Animal_Mugger.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }
    }
}
