using System.Collections.Generic;
using System.IO;
using Idukki.Cameras;
using Idukki.DevTools;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Turns WorldData/&lt;region&gt; (real elevation + OpenStreetMap) into a playable scene: terrain, carved roads,
    /// road and water meshes, placeholder buildings and named places. Deterministic: same data in, same scene out.
    /// Menu: Idukki > World > Import Perinjamkutty. Batch: -executeMethod Idukki.Editor.World.WorldImporter.ImportPerinjamkutty
    /// </summary>
    public static class WorldImporter
    {
        const float SampleStep = 2f;          // metres between road samples
        const float RoadBed = 0.30f;          // terrain is carved this far below the road surface so it never pokes through
        const int AlphaRes = 2048;

        struct RoadSample { public Vector2 P; public float H; public bool Inside; }
        struct SpawnCandidate { public Vector3 Pos; public Vector3 Dir; public float Width; }

        [MenuItem("Idukki/World/Import Perinjamkutty")]
        public static void ImportPerinjamkutty() => Run(() => Import("perinjamkutty", "Perinjamkutty"));

        static void Run(System.Action action)
        {
            try { action(); if (Application.isBatchMode) EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogError("IDUKKI_FAIL " + e); if (Application.isBatchMode) EditorApplication.Exit(3); else throw; }
        }

        public static string RepoRoot => Path.GetFullPath(Path.Combine(Application.dataPath, "..", ".."));

        public static void Import(string region, string sceneName)
        {
            string dataDir = Path.Combine(RepoRoot, "WorldData", region);
            var data = JsonUtility.FromJson<WorldData>(File.ReadAllText(Path.Combine(dataDir, "world.json")));
            string gen = "Assets/_Project/Generated/" + sceneName;
            if (AssetDatabase.IsValidFolder(gen)) AssetDatabase.DeleteAsset(gen);
            AssetDatabase.CreateFolder("Assets/_Project/Generated", sceneName);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            int res = data.res; float range = data.maxHeight - data.minHeight;

            // ---- heights (metres above minHeight); row 0 = south, column 0 = west
            byte[] raw = File.ReadAllBytes(Path.Combine(dataDir, "heightmap_r16.raw"));
            var h = new float[res, res];
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) { int i = (z * res + x) * 2; h[z, x] = (raw[i] | (raw[i + 1] << 8)) / 65535f * range; }

            // ---- roads: resample, smooth the profile, carve the terrain
            var roadRuns = new List<(Way way, List<RoadSample> samples)>();
            foreach (var w in data.roads) { var s = Resample(w.pts, data, h, res); SmoothProfile(s, 15, 2); roadRuns.Add((w, s)); }
            // ---- water: flow must never run uphill. Order each way from its high end to its low end, then clamp
            //      the water level to a running minimum and carve a bed below it.
            var waterRuns = new List<(Way way, List<RoadSample> samples)>();
            foreach (var w in data.waterways) { var s = Resample(w.pts, data, h, res); MakeFlowDownhill(s); waterRuns.Add((w, s)); }
            float cx = data.sizeX / (res - 1), cz = data.sizeZ / (res - 1);
            var carveD = new float[res, res]; var carveTarget = new float[res, res]; var carveFlat = new float[res, res];
            void Carve(List<RoadSample> samples, float flat, float falloff, float offset, bool lowerOnly)
            {
                float outer = flat + falloff;
                foreach (var s in samples)
                {
                    if (!s.Inside) continue;
                    int x0 = Mathf.Max(0, Mathf.FloorToInt((s.P.x - outer) / cx)), x1 = Mathf.Min(res - 1, Mathf.CeilToInt((s.P.x + outer) / cx));
                    int z0 = Mathf.Max(0, Mathf.FloorToInt((s.P.y - outer) / cz)), z1 = Mathf.Min(res - 1, Mathf.CeilToInt((s.P.y + outer) / cz));
                    for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x * cx, z * cz), s.P);
                        if (d < outer && d < carveD[z, x]) { carveD[z, x] = d; carveTarget[z, x] = s.H + offset; carveFlat[z, x] = flat; }
                    }
                }
            }
            void Apply(float falloff, bool lowerOnly)
            {
                for (int z = 0; z < res; z++) for (int x = 0; x < res; x++)
                {
                    if (carveD[z, x] == float.MaxValue) continue;
                    float wgt = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(carveFlat[z, x], carveFlat[z, x] + falloff, carveD[z, x]));
                    float v = Mathf.Lerp(h[z, x], carveTarget[z, x], wgt);
                    h[z, x] = lowerOnly ? Mathf.Min(h[z, x], v) : v;
                }
            }
            void ResetCarve() { for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) carveD[z, x] = float.MaxValue; }

            ResetCarve();
            foreach (var (way, samples) in waterRuns) Carve(samples, Mathf.Max(way.width * 0.5f + 1f, 4.5f), 7f, way.cls == "river" ? -1.6f : -0.7f, true);
            Apply(7f, true);

            // ---- roads: carve after water so a road crossing a stream becomes a causeway (bridges are skipped)
            ResetCarve();
            foreach (var (way, samples) in roadRuns) if (!way.bridge) Carve(samples, way.width * 0.5f + 4f, 10f, -RoadBed, false);
            Apply(10f, false);
            var bestD = carveD; var flatR = carveFlat;

            // ---- terrain asset
            var td = new TerrainData { heightmapResolution = res };
            td.size = new Vector3(data.sizeX, range, data.sizeZ);
            td.alphamapResolution = AlphaRes;
            AssetDatabase.CreateAsset(td, gen + "/Terrain_" + sceneName + ".asset");
            var h01 = new float[res, res];
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) h01[z, x] = Mathf.Clamp01(h[z, x] / range);
            td.SetHeights(0, 0, h01);
            PaintTerrain(td, gen, bestD, flatR, res);
            var terrainGo = Terrain.CreateTerrainGameObject(td); terrainGo.name = "Terrain"; terrainGo.isStatic = true;
            var terrain = terrainGo.GetComponent<Terrain>();
            terrain.heightmapPixelError = 2; terrain.basemapDistance = 900; terrain.shadowCastingMode = ShadowCastingMode.On;
            if (GraphicsSettings.currentRenderPipeline != null) terrain.materialTemplate = GraphicsSettings.currentRenderPipeline.defaultTerrainMaterial;

            // ---- materials (placeholders until the art pass; see docs/standards/ART.md)
            Material roadMat = Lit(gen, "M_Road_Asphalt_Placeholder", new Color(0.17f, 0.17f, 0.18f), 0.2f);
            Material laneMat = Lit(gen, "M_Road_Unpaved_Placeholder", new Color(0.42f, 0.33f, 0.24f), 0.05f);
            Material waterMat = Lit(gen, "M_Water_Placeholder", new Color(0.16f, 0.36f, 0.42f), 0.55f);
            Material wallMat = Lit(gen, "M_Wall_Placeholder", new Color(0.92f, 0.89f, 0.80f), 0.1f);
            Material roofMat = Lit(gen, "M_RoofTile_Placeholder", new Color(0.60f, 0.21f, 0.13f), 0.15f);

            // ---- road meshes
            var roadsRoot = new GameObject("Roads").transform; var spawns = new List<SpawnCandidate>(); Object meshHost = null; int meshCount = 0;
            foreach (var (way, samples) in roadRuns)
            {
                bool paved = way.cls is "primary" or "secondary" or "tertiary" or "unclassified";
                foreach (var run in InsideRuns(samples))
                {
                    var mesh = Ribbon(run, way.width, terrain, 0f, true);
                    mesh.name = "Road_" + way.id + "_" + meshCount++;
                    if (meshHost == null) { AssetDatabase.CreateAsset(mesh, gen + "/RoadMeshes_" + sceneName + ".asset"); meshHost = mesh; } else AssetDatabase.AddObjectToAsset(mesh, meshHost);
                    var go = new GameObject(string.IsNullOrEmpty(way.name) ? "Road " + way.id : way.name) { isStatic = true };
                    go.transform.SetParent(roadsRoot, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = paved ? roadMat : laneMat;
                    go.AddComponent<MeshCollider>().sharedMesh = mesh;
                    for (int i = 5; i < run.Count - 5; i += 10)
                    {
                        Vector2 d = (run[i + 1].P - run[i - 1].P).normalized;
                        var p = new Vector3(run[i].P.x, 0, run[i].P.y); p.y = run[i].H;
                        spawns.Add(new SpawnCandidate { Pos = p, Dir = new Vector3(d.x, 0, d.y), Width = way.width });
                    }
                }
            }

            // ---- water meshes
            var waterRoot = new GameObject("Water").transform; Object waterHost = null; int wc = 0;
            foreach (var (w, samples) in waterRuns)
            {
                foreach (var run in InsideRuns(samples))
                {
                    var mesh = Ribbon(run, w.width + 1.5f, terrain, 0f, true); mesh.name = "Water_" + w.id + "_" + wc++;
                    if (waterHost == null) { AssetDatabase.CreateAsset(mesh, gen + "/WaterMeshes_" + sceneName + ".asset"); waterHost = mesh; } else AssetDatabase.AddObjectToAsset(mesh, waterHost);
                    var go = new GameObject(string.IsNullOrEmpty(w.name) ? w.cls + " " + w.id : w.name) { isStatic = true };
                    go.transform.SetParent(waterRoot, false);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = waterMat;
                }
            }

            // ---- buildings (oriented placeholder blocks on real OSM footprints)
            var buildingsRoot = new GameObject("Buildings (placeholder)").transform;
            foreach (var b in data.buildings) PlaceBuilding(b, terrain, buildingsRoot, wallMat, roofMat, data);

            // ---- named places
            var placesRoot = new GameObject("Places").transform;
            foreach (var p in data.places)
            {
                if (p.x < 0 || p.z < 0 || p.x > data.sizeX || p.z > data.sizeZ) continue;
                var go = new GameObject(p.name); go.transform.SetParent(placesRoot, false);
                var pos = new Vector3(p.x, 0, p.z); pos.y = terrain.SampleHeight(pos); go.transform.position = pos;
                var wp = go.AddComponent<WorldPlace>(); wp.DisplayName = p.name; wp.Kind = p.kind;
            }

            // ---- lighting and atmosphere
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.25f; sun.color = new Color(1f, 0.96f, 0.88f);
            sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(38f, 140f, 0f);
            RenderSettings.sun = sun; RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.60f, 0.70f, 0.82f);
            RenderSettings.ambientEquatorColor = new Color(0.50f, 0.56f, 0.54f); RenderSettings.ambientGroundColor = new Color(0.24f, 0.28f, 0.22f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.72f, 0.80f, 0.86f); RenderSettings.fogDensity = 0.00022f;
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
            if (profile) { var vol = new GameObject("Global Volume").AddComponent<Volume>(); vol.isGlobal = true; vol.sharedProfile = profile; }

            // ---- player vehicle at Perinjamkutty, on the widest nearby road
            Vector3 home = new Vector3(data.sizeX * 0.5f, 0, data.sizeZ * 0.5f);
            foreach (var p in data.places) if (p.kind == "hamlet" && p.name == sceneName) home = new Vector3(p.x, 0, p.z);
            SpawnCandidate best = default; float bestScore = float.MaxValue;
            foreach (var c in spawns)
            {
                float score = Vector2.Distance(new Vector2(c.Pos.x, c.Pos.z), new Vector2(home.x, home.z)) - c.Width * 40f;
                if (score < bestScore) { bestScore = score; best = c; }
            }
            var prefab = VehiclePlaceholderFactory.CreateJeepPrefab(gen);
            var jeep = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            jeep.transform.SetPositionAndRotation(best.Pos + Vector3.up * 1.3f, Quaternion.LookRotation(best.Dir, Vector3.up));

            var cam = new GameObject("Main Camera") { tag = "MainCamera" }; var camera = cam.AddComponent<Camera>(); camera.farClipPlane = 16000f; camera.nearClipPlane = 0.3f; camera.fieldOfView = 62f;
            cam.AddComponent<AudioListener>(); cam.transform.position = jeep.transform.position - jeep.transform.forward * 8.5f + Vector3.up * 3.4f; cam.transform.LookAt(jeep.transform.position + Vector3.up);
            var follow = cam.AddComponent<FollowCamera>(); follow.SetTarget(jeep.transform);
            cam.AddComponent<GodMode>().Configure(follow, jeep.GetComponent<VehicleController>());
            new GameObject("Dev HUD").AddComponent<DevHud>().Configure(jeep.GetComponent<VehicleController>(), data.minHeight);

            AssetDatabase.SaveAssets();
            string scenePath = "Assets/_Project/Scenes/" + sceneName + ".unity";
            EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            Debug.Log($"IDUKKI_IMPORT_OK {region}: {data.sizeX:0}x{data.sizeZ:0} m, {meshCount} road meshes, {wc} water meshes, {data.buildings.Length} buildings, spawn {best.Pos}");
        }

        // ------------------------------------------------------------------ helpers

        static float Bilinear(float[,] h, int res, WorldData d, Vector2 p)
        {
            float fx = Mathf.Clamp(p.x / d.sizeX * (res - 1), 0, res - 1.001f), fz = Mathf.Clamp(p.y / d.sizeZ * (res - 1), 0, res - 1.001f);
            int x = (int)fx, z = (int)fz; float tx = fx - x, tz = fz - z;
            return Mathf.Lerp(Mathf.Lerp(h[z, x], h[z, x + 1], tx), Mathf.Lerp(h[z + 1, x], h[z + 1, x + 1], tx), tz);
        }

        static List<RoadSample> Resample(float[] pts, WorldData d, float[,] h, int res)
        {
            var list = new List<RoadSample>();
            for (int i = 0; i + 3 < pts.Length; i += 2)
            {
                var a = new Vector2(pts[i], pts[i + 1]); var b = new Vector2(pts[i + 2], pts[i + 3]);
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / SampleStep));
                for (int k = 0; k < n; k++) Add(Vector2.Lerp(a, b, k / (float)n));
                if (i + 4 >= pts.Length) Add(b);
            }
            return list;
            void Add(Vector2 p)
            {
                bool inside = p.x > 3 && p.y > 3 && p.x < d.sizeX - 3 && p.y < d.sizeZ - 3;
                list.Add(new RoadSample { P = p, H = Bilinear(h, res, d, p), Inside = inside });
            }
        }

        static void SmoothProfile(List<RoadSample> s, int window, int passes)
        {
            for (int pass = 0; pass < passes; pass++)
            {
                var src = new float[s.Count]; for (int i = 0; i < s.Count; i++) src[i] = s[i].H;
                for (int i = 0; i < s.Count; i++)
                {
                    float sum = 0; int n = 0;
                    for (int k = Mathf.Max(0, i - window); k <= Mathf.Min(s.Count - 1, i + window); k++) { sum += src[k]; n++; }
                    var v = s[i]; v.H = sum / n; s[i] = v;
                }
            }
        }

        /// <summary>Orders samples from the high end to the low end and forces the level to never rise downstream.</summary>
        static void MakeFlowDownhill(List<RoadSample> s)
        {
            if (s.Count < 2) return;
            int k = Mathf.Max(1, s.Count / 10); float head = 0, tail = 0;
            for (int i = 0; i < k; i++) { head += s[i].H; tail += s[s.Count - 1 - i].H; }
            if (tail > head) s.Reverse();
            SmoothProfile(s, 4, 1);
            for (int i = 1; i < s.Count; i++) if (s[i].H > s[i - 1].H) { var v = s[i]; v.H = s[i - 1].H; s[i] = v; }
        }

        static IEnumerable<List<RoadSample>> InsideRuns(List<RoadSample> s)
        {
            var run = new List<RoadSample>();
            foreach (var p in s)
            {
                if (p.Inside) run.Add(p);
                else { if (run.Count >= 3) yield return run; run = new List<RoadSample>(); }
            }
            if (run.Count >= 3) yield return run;
        }

        static Mesh Ribbon(List<RoadSample> run, float width, Terrain terrain, float lift, bool useProfileHeight)
        {
            int n = run.Count; var v = new Vector3[n * 2]; var uv = new Vector2[n * 2]; var tri = new int[(n - 1) * 6]; float dist = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 dir = (run[Mathf.Min(n - 1, i + 1)].P - run[Mathf.Max(0, i - 1)].P).normalized; var side = new Vector2(-dir.y, dir.x) * (width * 0.5f);
                Vector2 l = run[i].P + side, r = run[i].P - side;
                float y = useProfileHeight ? run[i].H : Mathf.Max(Sample(terrain, run[i].P), Mathf.Max(Sample(terrain, l), Sample(terrain, r)));
                v[i * 2] = new Vector3(l.x, y + lift, l.y); v[i * 2 + 1] = new Vector3(r.x, y + lift, r.y);
                if (i > 0) dist += Vector2.Distance(run[i].P, run[i - 1].P);
                uv[i * 2] = new Vector2(0, dist / width); uv[i * 2 + 1] = new Vector2(1, dist / width);
                if (i < n - 1) { int t = i * 6, a = i * 2; tri[t] = a; tri[t + 1] = a + 2; tri[t + 2] = a + 1; tri[t + 3] = a + 1; tri[t + 4] = a + 2; tri[t + 5] = a + 3; }
            }
            var m = new Mesh { indexFormat = n * 2 > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, vertices = v, uv = uv, triangles = tri };
            m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        static float Sample(Terrain t, Vector2 p) => t.SampleHeight(new Vector3(p.x, 0, p.y));

        static void PaintTerrain(TerrainData td, string gen, float[,] roadDist, float[,] flatR, int res)
        {
            var layers = new[]
            {
                Layer(gen, "TL_Grass_Placeholder", new Color(0.16f, 0.36f, 0.12f), new Color(0.28f, 0.50f, 0.18f), 11, 7f),
                Layer(gen, "TL_Forest_Placeholder", new Color(0.05f, 0.20f, 0.07f), new Color(0.11f, 0.31f, 0.11f), 23, 9f),
                Layer(gen, "TL_Rock_Placeholder", new Color(0.33f, 0.31f, 0.28f), new Color(0.50f, 0.48f, 0.44f), 37, 12f),
                Layer(gen, "TL_Earth_Placeholder", new Color(0.36f, 0.26f, 0.17f), new Color(0.48f, 0.37f, 0.25f), 41, 6f),
            };
            td.terrainLayers = layers;
            var a = new float[AlphaRes, AlphaRes, 4];
            for (int z = 0; z < AlphaRes; z++) for (int x = 0; x < AlphaRes; x++)
            {
                float nx = x / (AlphaRes - 1f), nz = z / (AlphaRes - 1f);
                float steep = td.GetSteepness(nx, nz);
                float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(36f, 50f, steep));
                float forest = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.62f, Mathf.PerlinNoise(nx * 14f + 3f, nz * 19f + 8f) * 0.7f + steep / 90f));
                int hx = Mathf.Min(res - 1, Mathf.RoundToInt(nx * (res - 1))), hz = Mathf.Min(res - 1, Mathf.RoundToInt(nz * (res - 1)));
                float earth = roadDist[hz, hx] == float.MaxValue ? 0f : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(flatR[hz, hx] - 2f, flatR[hz, hx] + 4f, roadDist[hz, hx]));
                float rest = (1 - rock) * (1 - earth);
                a[z, x, 2] = rock * (1 - earth); a[z, x, 3] = earth; a[z, x, 1] = rest * forest; a[z, x, 0] = rest * (1 - forest);
            }
            td.SetAlphamaps(0, 0, a); EditorUtility.SetDirty(td);
        }

        static TerrainLayer Layer(string gen, string name, Color c0, Color c1, int seed, float tile)
        {
            const int n = 256; var t = new Texture2D(n, n, TextureFormat.RGB24, false); var rnd = new System.Random(seed);
            for (int y = 0; y < n; y++) for (int x = 0; x < n; x++)
            {
                float u = x / (float)n * Mathf.PI * 2, v = y / (float)n * Mathf.PI * 2;   // tileable noise from wrapped sines + grain
                float f = 0.5f + 0.2f * Mathf.Sin(u * 3 + seed) * Mathf.Cos(v * 2 + seed) + 0.15f * Mathf.Sin(u * 7 + v * 5) + 0.3f * ((float)rnd.NextDouble() - 0.5f);
                t.SetPixel(x, y, Color.Lerp(c0, c1, Mathf.Clamp01(f)));
            }
            t.Apply(); string path = gen + "/" + name + ".png"; File.WriteAllBytes(path, t.EncodeToPNG()); AssetDatabase.ImportAsset(path);
            var layer = new TerrainLayer { diffuseTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(path), tileSize = new Vector2(tile, tile), smoothness = 0.05f };
            AssetDatabase.CreateAsset(layer, gen + "/" + name + ".terrainlayer"); return layer;
        }

        public static Material Lit(string gen, string name, Color color, float smoothness)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit"); var m = new Material(shader);
            m.SetColor("_BaseColor", color); m.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(m, gen + "/" + name + ".mat"); return m;
        }

        static void PlaceBuilding(Building b, Terrain terrain, Transform parent, Material wall, Material roof, WorldData d)
        {
            int n = b.pts.Length / 2; Vector2 c = Vector2.zero;
            for (int i = 0; i < n; i++) c += new Vector2(b.pts[i * 2], b.pts[i * 2 + 1]); c /= n;
            if (c.x < 5 || c.y < 5 || c.x > d.sizeX - 5 || c.y > d.sizeZ - 5) return;
            float sxx = 0, sxy = 0, syy = 0;
            for (int i = 0; i < n; i++) { var p = new Vector2(b.pts[i * 2], b.pts[i * 2 + 1]) - c; sxx += p.x * p.x; sxy += p.x * p.y; syy += p.y * p.y; }
            float ang = 0.5f * Mathf.Atan2(2 * sxy, sxx - syy); var ax = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)); var ay = new Vector2(-ax.y, ax.x);
            float minA = float.MaxValue, maxA = float.MinValue, minB = float.MaxValue, maxB = float.MinValue;
            for (int i = 0; i < n; i++) { var p = new Vector2(b.pts[i * 2], b.pts[i * 2 + 1]) - c; float pa = Vector2.Dot(p, ax), pb = Vector2.Dot(p, ay); minA = Mathf.Min(minA, pa); maxA = Mathf.Max(maxA, pa); minB = Mathf.Min(minB, pb); maxB = Mathf.Max(maxB, pb); }
            float len = Mathf.Max(3f, maxA - minA), wid = Mathf.Max(3f, maxB - minB), height = 3.2f * Mathf.Max(1, b.levels);
            Vector2 centre = c + ax * (minA + maxA) * 0.5f + ay * (minB + maxB) * 0.5f;
            var root = new GameObject(string.IsNullOrEmpty(b.name) ? b.kind + " " + b.id : b.name) { isStatic = true }.transform; root.SetParent(parent, false);
            var pos = new Vector3(centre.x, 0, centre.y); pos.y = terrain.SampleHeight(pos) - 0.4f;
            root.SetPositionAndRotation(pos, Quaternion.Euler(0, -ang * Mathf.Rad2Deg, 0));
            Box(root, "Walls", new Vector3(0, height * 0.5f + 0.2f, 0), new Vector3(len, height + 0.8f, wid), wall, true);
            float pitch = 26f, slab = wid * 0.5f / Mathf.Cos(pitch * Mathf.Deg2Rad) + 0.7f, rise = Mathf.Tan(pitch * Mathf.Deg2Rad) * wid * 0.25f;
            Box(root, "RoofA", new Vector3(0, height + 0.6f + rise, wid * 0.25f), new Vector3(len + 1.2f, 0.18f, slab), roof, false).localRotation = Quaternion.Euler(pitch, 0, 0);
            Box(root, "RoofB", new Vector3(0, height + 0.6f + rise, -wid * 0.25f), new Vector3(len + 1.2f, 0.18f, slab), roof, false).localRotation = Quaternion.Euler(-pitch, 0, 0);
        }

        public static Transform Box(Transform parent, string name, Vector3 localPos, Vector3 scale, Material m, bool collider, PrimitiveType type = PrimitiveType.Cube)
        {
            var g = GameObject.CreatePrimitive(type); g.name = name; g.transform.SetParent(parent, false); g.transform.localPosition = localPos; g.transform.localScale = scale;
            g.GetComponent<Renderer>().sharedMaterial = m; if (!collider) Object.DestroyImmediate(g.GetComponent<Collider>()); g.isStatic = parent.gameObject.isStatic; return g.transform;
        }
    }
}
