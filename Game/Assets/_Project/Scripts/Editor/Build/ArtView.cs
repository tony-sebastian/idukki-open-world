using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.Build
{
    /// <summary>
    /// A test view, not part of the game: Kerala's arts in the land itself (a pookalam, a serpent kalam, a Theyyam's crown and face, planted in rows on open
    /// hillsides so that they are seen from across the valley), by day and in the "second state" of the world, when colour deepens and the patterns glow.
    /// Nothing is saved in any scene. Pictures: Builds/Previews/art_*.png. The owner decides from these what goes into the world.
    /// </summary>
    public static class ArtView
    {
        const float Radius = 95f;
        const float RowEvery = 1.9f;
        static int _wait;

        [MenuItem("Idukki/Build/Capture Art View (test pictures)")]
        public static void Capture()
        {
            Idukki.Editor.World.WorldScenes.OpenStart();
            _wait = 8;
            EditorApplication.update += Later;
        }

        static void Later()
        {
            EditorApplication.QueuePlayerLoopUpdate();
            if (--_wait > 0)
            {
                return;
            }

            EditorApplication.update -= Later;
            try
            {
                Draw();
                Debug.Log("IDUKKI_PREVIEW_OK art");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(0);
                }
            }
            catch (System.Exception e)
            {
                Debug.LogError("IDUKKI_FAIL " + e);
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(3);
                }
            }
        }

        static void Draw()
        {
            Physics.SyncTransforms();
            Camera cam = Camera.main;
            foreach (var b in cam.GetComponents<MonoBehaviour>())
            {
                if (b.GetType().Namespace?.StartsWith("Idukki", StringComparison.Ordinal) == true)
                {
                    b.enabled = false;
                }
            }

            cam.farClipPlane = 6000f;
            string[] names = { "Theyyam", "Pookalam", "Naga" };
            var views = new List<(string name, Vector3 eye, Vector3 at)>();
            var glowing = new List<Material>();
            List<(Vector3 at, Vector3 down)> hills = Hillsides(names.Length);
            for (int i = 0; i < hills.Count; i++)
            {
                (Vector3 at, Vector3 down) = hills[i];
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                Texture2D picture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/_Project/Art/Concept/T_Art_{names[i]}.png");
                m.SetTexture("_BaseMap", picture);
                m.SetFloat("_Smoothness", 0.08f);
                m.SetColor("_BaseColor", new Color(0.82f, 0.82f, 0.82f));
                m.SetTexture("_EmissionMap", picture);
                glowing.Add(m);
                Clear(at);
                Plant(at, down, m);
                Vector3 eye = at + down * 235f;
                eye.y = Mathf.Max(at.y + 45f, Ground.Height(eye, eye.y) + 14f);
                views.Add((names[i].ToLowerInvariant(), eye, at));
            }
            if (views.Count == 0)
            {
                throw new System.InvalidOperationException("no open hillside found");
            }

            foreach (var v in views)
            {
                Shot(cam, v.eye, v.at, "art_day_" + v.name);
            }

            // The second state: the hour before sunrise. The air is thick and rose, shadow is indigo, and what is planted gives its own light.
            TheHourBeforeSunrise(glowing);
            foreach (var v in views)
            {
                Shot(cam, v.eye, v.at, "art_second_" + v.name);
            }
        }

        static void TheHourBeforeSunrise(List<Material> glowing)
        {
            Light sun = RenderSettings.sun;
            sun.color = new Color(1f, 0.62f, 0.42f);
            sun.intensity = 1.9f;
            Vector3 angles = sun.transform.eulerAngles;
            sun.transform.rotation = Quaternion.Euler(24f, angles.y, 0f);
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.48f, 1.15f);
            RenderSettings.ambientEquatorColor = new Color(0.95f, 0.42f, 0.66f);
            RenderSettings.ambientGroundColor = new Color(0.20f, 0.46f, 0.40f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.0011f;
            RenderSettings.fogColor = new Color(0.66f, 0.30f, 0.46f);
            var sky = new Material(RenderSettings.skybox);
            sky.SetColor("_Tint", new Color(0.60f, 0.40f, 0.52f));
            sky.SetFloat("_Exposure", 0.8f);
            RenderSettings.skybox = sky;
            foreach (Material m in glowing)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                m.SetColor("_EmissionColor", new Color(0.42f, 0.42f, 0.42f));
            }
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var colour = profile.Add<ColorAdjustments>(true);
            colour.saturation.Override(26f);
            colour.contrast.Override(12f);
            colour.postExposure.Override(0.25f);
            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.Override(0.85f);
            bloom.intensity.Override(0.7f);
            bloom.scatter.Override(0.75f);
            var volume = new GameObject("Second state").AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 50f;
            volume.sharedProfile = profile;
        }

        static void Shot(Camera cam, Vector3 eye, Vector3 at, string file)
        {
            cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(at - eye));
            cam.fieldOfView = 55f;
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0);
            tex.Apply();
            cam.targetTexture = null;
            RenderTexture.active = null;
            rt.Release();
            Directory.CreateDirectory("../Builds/Previews");
            File.WriteAllBytes($"../Builds/Previews/{file}.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            Debug.Log($"ART {file} from {eye} to {at}");
        }

        // Even slopes that tilt enough to be read from across the valley, with no house or road on them, well apart from each other.
        static List<(Vector3, Vector3)> Hillsides(int count)
        {
            var found = new List<(float score, Vector3 at, Vector3 down)>();
            foreach (Terrain t in Terrain.activeTerrains)
            {
                OpenOn(t, found);
            }
            var chosen = new List<(Vector3, Vector3)>();
            foreach (var f in found.OrderBy(f => f.score))
            {
                if (chosen.All(c => (c.Item1 - f.at).magnitude > 420f))
                {
                    chosen.Add((f.at, f.down));
                }

                if (chosen.Count == count)
                {
                    break;
                }
            }
            Debug.Log($"ART {found.Count} open hillsides, {chosen.Count} used");
            return chosen;
        }

        static void OpenOn(Terrain t, List<(float score, Vector3 at, Vector3 down)> found)
        {
            Vector3 o = t.transform.position;
            Vector3 size = t.terrainData.size;
            if (size.x > WorldTile.Loaded.Select(w => w.Size).DefaultIfEmpty(2048f).Max() + 1f || t.terrainData.treeInstanceCount < 500)
            {
                return; // the squares themselves, not the far hills behind them
            }

            for (float x = Radius; x < size.x - Radius; x += 40f)
            {
                for (float z = Radius; z < size.z - Radius; z += 40f)
                {
                    float H(float dx, float dz) => t.terrainData.GetInterpolatedHeight((x + dx) / size.x, (z + dz) / size.z);
                    float r = Radius * 0.7f;
                    float h = H(0f, 0f);
                    Vector2 g = new Vector2(H(r, 0f) - H(-r, 0f), H(0f, r) - H(0f, -r)) / (2f * r);
                    float slope = g.magnitude;
                    if (slope is < 0.30f or > 0.62f)
                    {
                        continue;
                    }

                    float bend = 0f;
                    for (int k = 0; k < 12; k++)
                    {
                        float a = k * Mathf.PI / 6f;
                        float dx = Mathf.Cos(a) * r;
                        float dz = Mathf.Sin(a) * r;
                        bend = Mathf.Max(bend, Mathf.Abs(H(dx, dz) - (h + g.x * dx + g.y * dz)));
                    }
                    if (bend > 13f)
                    {
                        continue;
                    }

                    Vector3 at = new Vector3(o.x + x, o.y + h, o.z + z);
                    Vector3 down = new Vector3(-g.x, 0f, -g.y).normalized;
                    Vector3 eye = at + down * 235f;
                    float below = Ground.Height(eye, float.MinValue);
                    if (below < -1e6f || below > at.y + 20f)
                    {
                        continue;
                    }

                    if (Physics.OverlapSphere(at, Radius, ~0, QueryTriggerInteraction.Ignore).Any(c => !(c is TerrainCollider)))
                    {
                        continue;
                    }

                    found.Add((bend - slope * 10f, at, down));
                }
            }
        }

        static void Clear(Vector3 at)
        {
            foreach (Terrain t in Terrain.activeTerrains)
            {
                Vector3 o = t.transform.position;
                Vector3 s = t.terrainData.size;
                if (at.x < o.x - Radius || at.x > o.x + s.x + Radius || at.z < o.z - Radius || at.z > o.z + s.z + Radius)
                {
                    continue;
                }

                TerrainData copy = Object.Instantiate(t.terrainData);
                copy.SetTreeInstances(
                    copy.treeInstances.Where(i =>
                            new Vector2(o.x + i.position.x * s.x - at.x, o.z + i.position.z * s.z - at.z).magnitude > Radius + 5f
                        )
                        .ToArray(),
                    false
                );
                t.terrainData = copy; // a copy: the asset stays as it is
            }
        }

        // Clipped rows of bushes along the hill, like tea; each bush takes the colour of the pattern where it stands. Up in the picture is up the hill.
        static void Plant(Vector3 at, Vector3 down, Material m)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var uv = new List<Vector2>();
            var tri = new List<int>();
            Vector3 side = Vector3.Cross(Vector3.up, down);
            var dice = new System.Random(7);
            const float step = 1.1f;
            float[] across = { -0.62f, -0.48f, 0f, 0.48f, 0.62f };
            float[] high = { 0f, 0.72f, 0.95f, 0.72f, 0f };
            for (float up = -Radius; up <= Radius; up += RowEvery)
            {
                float half = Mathf.Sqrt(Mathf.Max(0f, Radius * Radius - up * up));
                int count = Mathf.FloorToInt(half * 2f / step);
                if (count < 2)
                {
                    continue;
                }

                int start = v.Count;
                for (int i = 0; i <= count; i++)
                {
                    float along = -half + i * step;
                    for (int k = 0; k < across.Length; k++)
                    {
                        float a = up + across[k] + ((float)dice.NextDouble() - 0.5f) * 0.12f;
                        Vector3 p = at + side * -along - down * a;
                        p.y = Ground.Height(p, at.y) + high[k] * (0.82f + 0.36f * (float)dice.NextDouble());
                        v.Add(p);
                        n.Add((Vector3.up * 1.3f - down * across[k] * 1.8f + Random.insideUnitSphere * 0.55f).normalized);
                        uv.Add(new Vector2(0.5f + along / Radius * 0.5f, 0.5f + up / Radius * 0.5f));
                    }
                }
                for (int i = 0; i < count; i++)
                {
                    for (int k = 0; k < across.Length - 1; k++)
                    {
                        int a = start + i * across.Length + k;
                        int b = a + across.Length;
                        tri.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                    }
                }
            }
            var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            var go = new GameObject("Planted pattern");
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            m.SetFloat("_Cull", 0f);
            r.sharedMaterial = m;
        }
    }
}
