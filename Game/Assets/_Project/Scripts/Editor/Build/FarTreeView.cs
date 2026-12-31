using System.IO;
using System.Linq;
using Idukki.Editor.World;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// Every tree beside its far picture, from five sides, high above the world: Builds/Previews/far_trees_[n].png. Above the real tree, below the card that
    /// stands for it. Look at this after any change to a tree or to World/FarTreeBaker.
    /// IDUKKI_TREES="Mango,Coconut" takes only these, and takes their pictures afresh first.
    /// </summary>
    public static class FarTreeView
    {
        public static void Capture()
        {
            WorldScenes.OpenStart();
            string wanted = System.Environment.GetEnvironmentVariable("IDUKKI_TREES");
            int wait = 8;
            EditorApplication.update += Later;
            void Later()
            {
                EditorApplication.QueuePlayerLoopUpdate();
                if (--wait > 0)
                {
                    return;
                }

                EditorApplication.update -= Later;
                int code = 0;
                try
                {
                    Take(wanted);
                    Debug.Log("IDUKKI_PREVIEW_OK");
                }
                catch (System.Exception e)
                {
                    Debug.LogException(e);
                    code = 1;
                }
                EditorApplication.Exit(code);
            }
        }

        static void Take(string wanted)
        {
            const int tile = 240;
            const int sides = 5;
            const int rows = 4;
            string dir = WorldBuild.Gen + "/Vegetation/";
            string[] names = string.IsNullOrEmpty(wanted) ? null : wanted.Split(',');
            GameObject[] trees = Directory
                .GetFiles(dir, "PF_*.prefab")
                .Where(p => !p.Contains("_Solid") && !p.Contains("Grass"))
                .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
                .Where(t => t.GetComponent<LODGroup>().GetLODs().Length == 3 && (names == null || names.Any(t.name.Contains)))
                .ToArray();
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.enabled = false;
            eye.fieldOfView = 20f;
            eye.farClipPlane = 3000f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.62f, 0.72f, 0.82f);
            var target = new RenderTexture(tile, tile, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            eye.targetTexture = target;
            Light sun = RenderSettings.sun ? RenderSettings.sun : Object.FindAnyObjectByType<Light>();
            Shader.SetGlobalFloat("_IdukkiFarViews", 3f);
            bool fog = RenderSettings.fog;
            RenderSettings.fog = false;
            for (int page = 0; page * rows < trees.Length; page++)
            {
                var sheet = new Texture2D(tile * sides, tile * 2 * rows, TextureFormat.RGB24, false);
                for (int row = 0; row < rows && page * rows + row < trees.Length; row++)
                {
                    GameObject tree = trees[page * rows + row];
                    LOD[] levels = tree.GetComponent<LODGroup>().GetLODs();
                    var near = levels[0].renderers[0];
                    var far = levels[2].renderers[0];
                    Mesh card = far.GetComponent<MeshFilter>().sharedMesh;
                    Material look = far.sharedMaterial;
                    Material fresh = null;
                    Mesh model = near.GetComponent<MeshFilter>().sharedMesh;
                    if (names != null)
                    {
                        AssetDatabase.DeleteAsset($"{WorldBuild.Gen}/Materials/M_{tree.name.Substring(3)}_Far.mat");
                        Art.MaterialLibrary.Begin(WorldBuild.Gen);
                        (card, fresh) = FarTreeBaker.Bake(
                            WorldBuild.Gen,
                            tree.name.Substring(3),
                            model,
                            near.sharedMaterials,
                            model.bounds
                        );
                        look = fresh;
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        var go = new GameObject("Tree");
                        go.transform.position = new Vector3(0f, 3000f, 0f);
                        go.AddComponent<MeshFilter>().sharedMesh = k == 0 ? model : card;
                        var draw = go.AddComponent<MeshRenderer>();
                        draw.sharedMaterials = k == 0 ? near.sharedMaterials : new[] { look };
                        draw.shadowCastingMode =
                            k == 0 ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
                        Vector3 middle = go.transform.position + model.bounds.center;
                        float size = model.bounds.extents.magnitude;
                        for (int side = 0; side < sides; side++)
                        {
                            float round = new[] { 10f, 62f, 201f, 128f, 300f }[side];
                            float up = new[] { 2f, 9f, 5f, 35f, 72f }[side];
                            eye.transform.position = middle + Quaternion.Euler(up, round, 0f) * Vector3.back * size * 6.2f;
                            eye.transform.LookAt(middle);
                            eye.Render();
                            RenderTexture.active = target;
                            sheet.ReadPixels(new Rect(0, 0, tile, tile), side * tile, ((rows - 1 - row) * 2 + 1 - k) * tile);
                            RenderTexture.active = null;
                        }
                        Object.DestroyImmediate(go);
                    }
                }
                Directory.CreateDirectory("../Builds/Previews");
                File.WriteAllBytes($"../Builds/Previews/far_trees_{page}.png", sheet.EncodeToPNG());
                Object.DestroyImmediate(sheet);
            }
            RenderSettings.fog = fog;
            Debug.Log($"IDUKKI_PREVIEW {trees.Length} trees, sun from {sun.transform.eulerAngles}");
        }
    }
}
