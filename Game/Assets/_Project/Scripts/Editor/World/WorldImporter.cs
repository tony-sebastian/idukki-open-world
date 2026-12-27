using System.Collections.Generic;
using Idukki.Cameras;
using Idukki.DevTools;
using Idukki.Editor.Art;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Builds the playable region scene from WorldData: detailed terrain from real elevation, rivers that only run downhill,
    /// roads joined at their junctions, forest placed from satellite land cover, buildings, sky and lighting, a wide backdrop
    /// of the surrounding hills, and the player vehicle. Deterministic: same data in, same scene out. Output: Assets/_Project/Generated.
    /// Menu: Idukki > World > Import Perinjamkutty.   Batch: -executeMethod Idukki.Editor.World.WorldImporter.ImportPerinjamkutty (needs a graphics device).
    /// </summary>
    public static class WorldImporter
    {
        const string Gen = "Assets/_Project/Generated";
        const float RoadBed = 0.12f;      // terrain sits this far under the road surface
        const int JunctionGroup = 1000000;   // carve groups: roads are 1..n, junctions start here
        const float BackdropDrop = 1.5f;  // the low-detail surrounding terrain is lowered slightly so it never fights the detailed one

        [MenuItem("Idukki/World/Import Perinjamkutty")]
        public static void ImportPerinjamkutty()
        {
            try { Import("perinjamkutty", "highrange", "Perinjamkutty"); if (Application.isBatchMode) EditorApplication.Exit(0); }
            catch (System.Exception e) { Debug.LogError("IDUKKI_FAIL " + e); if (Application.isBatchMode) EditorApplication.Exit(3); else throw; }
        }

        public static void Import(string region, string backdropRegion, string sceneName)
        {
            AssetImportRules.EnsureAll();
            WorldData data = WorldData.Load(region), back = WorldData.Load(backdropRegion);
            if (AssetDatabase.IsValidFolder(Gen)) AssetDatabase.DeleteAsset(Gen);
            AssetDatabase.CreateFolder("Assets/_Project", "Generated");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            MaterialLibrary.Begin(Gen);
            Light sun = SkyAndLighting.Apply(Gen);
            List<VegetationFactory.Prototype> veg = VegetationFactory.Build(Gen, sun);
            BuildingFactory.Begin(Gen);

            // ------------------------------------------------------------ heights
            var hf = new HeightField(data.ReadHeights(), data.sizeX, data.sizeZ); int res = hf.Res; byte[,] lc = data.ReadLandCover();
            AddGroundDetail(hf);
            var original = (float[,])hf.H.Clone();

            var roads = new List<Run>(); foreach (Way w in data.roads) { Run r = RoadNetwork.Resample(w, hf); RoadNetwork.Smooth(r, 15, 2); roads.Add(r); }
            var waters = new List<Run>(); foreach (Way w in data.waterways) { Run r = RoadNetwork.Resample(w, hf); RoadNetwork.MakeFlowDownhill(r); waters.Add(r); }
            // Where a road passes over water it becomes a bridge: the deck is lifted clear of the water, no ground is built under it, and
            // a deck, parapets, abutments and piers are added. Decks are raised before and after junction pinning, which can pull them down.
            List<Crossing> crossings = RoadNetwork.FindCrossings(roads, waters, w => BedHalf(w) + BankReach(w));
            RoadNetwork.RaiseDecks(roads, crossings);
            List<Junction> junctions = RoadNetwork.JoinAtJunctions(roads);
            RoadNetwork.RaiseDecks(roads, crossings);
            RoadNetwork.ConformOverlaps(roads, crossings);     // road surfaces that overlap on the map are one surface: the lesser road meets the greater flush
            RoadNetwork.LevelEndsOnTheRoadTheyJoin(roads);     // a side road leaves the main road from its edge, not from its middle
            RoadNetwork.CloseSteps(roads, junctions);          // a raised approach must not leave a step where it meets the next road
            bool[][] overWater = RoadNetwork.OverWater(roads, crossings);
            // Junctions: each one surface through the cut-back ends of its roads. From here on a junction's ground is shaped from that
            // surface, and the road samples inside it belong to the junction, not to the road.
            List<JunctionPatch> patches = RoadNetwork.BuildJunctions(roads, junctions, overWater, 0f, out bool[][] inJunction);
            // patchOf: the surface a junction is drawn by, kept under the first junction it covers; absorbed: the others it covers.
            var patchOf = new Dictionary<int, JunctionPatch>(); var absorbed = new HashSet<int>();
            foreach (JunctionPatch patch in patches) { patchOf[patch.Members[0]] = patch; for (int m = 1; m < patch.Members.Count; m++) absorbed.Add(patch.Members[m]); }
            var discOf = new Dictionary<int, Mesh>();
            for (int j = 0; j < junctions.Count; j++) if (!patchOf.ContainsKey(j) && !absorbed.Contains(j)) discOf[j] = RoadNetwork.Disc(junctions[j], roads, 0.012f);
            // The ground under a junction, cell by cell. A junction on a hill is not level, and ground cut to the height of the nearest
            // of a handful of points stands above the tarmac on the downhill side of each. Every terrain cell under the surface, and
            // one cell beyond its rim (the terrain between two cells is a blend of both), is put below the lowest the surface gets
            // within a cell of it.
            void StampUnder(Mesh surface, float falloff, int group)
            {
                Vector3[] fan = surface.vertices; float[] angles = RoadNetwork.FanAngles(fan); Bounds b = surface.bounds; float beyond = Mathf.Sqrt(hf.Cx * hf.Cx + hf.Cz * hf.Cz);
                int x0 = Mathf.FloorToInt((b.min.x - beyond) / hf.Cx), x1 = Mathf.CeilToInt((b.max.x + beyond) / hf.Cx), z0 = Mathf.FloorToInt((b.min.z - beyond) / hf.Cz), z1 = Mathf.CeilToInt((b.max.z + beyond) / hf.Cz);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                {
                    var cell = new Vector2(x * hf.Cx, z * hf.Cz); if (!RoadNetwork.HeightOnFan(fan, angles, cell, beyond, out float lowest)) continue;
                    for (int dz = -2; dz <= 2; dz++) for (int dx = -2; dx <= 2; dx++)
                        if (RoadNetwork.HeightOnFan(fan, angles, cell + new Vector2(dx * 0.5f * hf.Cx, dz * 0.5f * hf.Cz), beyond, out float h)) lowest = Mathf.Min(lowest, h);
                    hf.StampCell(x, z, lowest - RoadBed, falloff, group);
                }
            }
            void StampJunctions(float flatDisc, float flatPoint, float falloff)
            {
                for (int j = 0; j < junctions.Count; j++)
                    if (patchOf.TryGetValue(j, out JunctionPatch patch)) { foreach ((Vector2 p, float h) in patch.Ground) hf.Stamp(p, h - RoadBed, flatPoint, falloff, JunctionGroup + j); StampUnder(patch.Surface, falloff, JunctionGroup + j); }
                    else if (discOf.TryGetValue(j, out Mesh disc)) { hf.Stamp(junctions[j].P, junctions[j].H - RoadBed, junctions[j].Width * 0.62f + flatDisc, falloff, JunctionGroup + j); StampUnder(disc, falloff, JunctionGroup + j); }
            }

            var waterNear = new ProximityGrid(hf.SizeX, hf.SizeZ); var roadNear = new ProximityGrid(hf.SizeX, hf.SizeZ); var houseNear = new ProximityGrid(hf.SizeX, hf.SizeZ);
            // Water: first a low bank on both sides (raise only), so a stream that crosses a slope is held in by ground and never hangs in the air,
            // then the channel cut into it (lower only). The water surface is wider than the channel and its edges are buried in the bank,
            // so the shoreline is wherever the ground meets the water, not a ruled line.
            float BedHalf(Run r) => r.Way.cls == "river" ? r.Way.width * 0.5f : Mathf.Max(r.Way.width * 0.5f - 0.4f, 0.8f);
            float BankReach(Run r) => r.Way.cls == "river" ? 6f : 2.2f;
            hf.BeginCarve();
            foreach (Run r in waters) for (int i = 0; i < r.Count; i++) if (r.Inside[i]) hf.Stamp(r.P[i], r.H[i] + 0.25f, BedHalf(r) + BankReach(r) + 0.3f, BankReach(r) + 1f);
            hf.EndCarve(false, true);
            hf.BeginCarve();
            foreach (Run r in waters)
                for (int i = 0; i < r.Count; i++) if (r.Inside[i]) { hf.Stamp(r.P[i], r.H[i] - (r.Way.cls == "river" ? 1.4f : 0.55f), BedHalf(r), BankReach(r)); waterNear.Stamp(r.P[i], 60f); }
            hf.EndCarve(true);
            float[,] waterDist = hf.Dist, waterFlat = hf.Flat;
            hf.BeginCarve();
            foreach (Run r in roads)
                for (int i = 0; i < r.Count; i++) if (r.Inside[i]) { roadNear.Stamp(r.P[i], 80f); if (!overWater[roads.IndexOf(r)][i] && !inJunction[roads.IndexOf(r)][i]) hf.Stamp(r.P[i], r.H[i] - RoadBed, r.Way.width * 0.5f + 0.9f, 4.5f, roads.IndexOf(r) + 1); }
            StampJunctions(0.9f, 1.9f, 4.5f);
            hf.EndCarve(false);
            float[,] roadDist = hf.Dist, roadFlat = hf.Flat;

            Vector2 hamlet = new Vector2(hf.SizeX * 0.5f, hf.SizeZ * 0.5f);
            foreach (Place p in data.places) if (p.kind == "hamlet" && p.name == sceneName) hamlet = new Vector2(p.x, p.z);
            List<BuildingFactory.Site> sites = BuildingFactory.ChooseSites(roads, hf, roadDist, roadFlat, waterNear, hamlet, 20261226);
            hf.BeginCarve();
            foreach (var s in sites) { hf.Stamp(s.P, s.PadHeight, s.Shop ? 5.5f : 8f, 6f); houseNear.Stamp(s.P, 60f); }
            float[,] padDist = hf.Dist, padFlat = hf.Flat;
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++)       // a building pad must never bury or undercut a road
                if (roadDist[z, x] != float.MaxValue && roadDist[z, x] < roadFlat[z, x] + 0.6f) padDist[z, x] = float.MaxValue;
            hf.EndCarve(false);

            // Cut faces and embankments: beside a road the ground rises at most 1 in 1 (a laterite cutting stands that steep) and falls
            // at most 1 in 1.5 (loose fill does not hold more), starting a verge's width from the tarmac. This removes the heaps and
            // steps the blended stamps leave between close roads. Stream channels, their banks and building pads are left as shaped.
            var roadEdges = new List<(Vector2, float, float)>();
            foreach (Run r in roads) for (int i = 0; i < r.Count; i++) if (r.Inside[i] && !overWater[roads.IndexOf(r)][i] && !inJunction[roads.IndexOf(r)][i]) roadEdges.Add((r.P[i], r.H[i] - RoadBed, r.Way.width * 0.5f + 0.9f));
            for (int j = 0; j < junctions.Count; j++)
                if (patchOf.TryGetValue(j, out JunctionPatch patch)) foreach ((Vector2 p, float h) in patch.Ground) roadEdges.Add((p, h - RoadBed, 1.9f));
                else if (!absorbed.Contains(j)) roadEdges.Add((junctions[j].P, junctions[j].H - RoadBed, junctions[j].Width * 0.62f + 0.9f));
            hf.LimitSlopes(roadEdges, 1f, 1f / 1.5f, 30f, (x, z) => (waterDist[z, x] != float.MaxValue && waterDist[z, x] <= waterFlat[z, x] + 2.5f) || (padDist[z, x] != float.MaxValue && padDist[z, x] <= padFlat[z, x]));

            // Last word on the ground: nothing may stand on a road. Whatever banks, pads or a neighbouring road left there is cut down
            // to just below the road surface, across its width. (Checked by the WorldRules tests.)
            hf.BeginCarve();
            foreach (Run r in roads)
                for (int i = 0; i < r.Count; i++) if (r.Inside[i] && !overWater[roads.IndexOf(r)][i] && !inJunction[roads.IndexOf(r)][i]) hf.Stamp(r.P[i], r.H[i] - RoadBed, r.Way.width * 0.5f + 0.4f, 2.2f, roads.IndexOf(r) + 1);
            // A road on a gradient is not a staircase: between two samples the ground follows the tarmac's own slope, across the road
            // and its verge. Ground cut to the height of the nearest sample stands above the tarmac on the downhill side of each one
            // (2% of the road surface had earth showing through it before this). Each cell takes the stretch of road it is squarely
            // beside and nearest to: never the lowest of several, which on the inside of a hairpin is the leg two metres below, and
            // never a stretch it is merely past the end of, which on a hill is at the wrong height by the gradient times the distance.
            var nearest = new Dictionary<(int, int), (float lateral, float target)>();
            for (int ri = 0; ri < roads.Count; ri++)
            {
                Run r = roads[ri]; float reach = r.Way.width * 0.5f + 0.9f; nearest.Clear();
                for (int s = 0; s + 1 < r.Count; s++)
                {
                    if (!r.Inside[s] || !r.Inside[s + 1] || overWater[ri][s] || overWater[ri][s + 1] || inJunction[ri][s] || inJunction[ri][s + 1]) continue;
                    Vector2 a = r.P[s], ab = r.P[s + 1] - a; float length2 = ab.sqrMagnitude; if (length2 < 1e-6f) continue;
                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, a.x + ab.x) - reach) / hf.Cx), x1 = Mathf.CeilToInt((Mathf.Max(a.x, a.x + ab.x) + reach) / hf.Cx), z0 = Mathf.FloorToInt((Mathf.Min(a.y, a.y + ab.y) - reach) / hf.Cz), z1 = Mathf.CeilToInt((Mathf.Max(a.y, a.y + ab.y) + reach) / hf.Cz);
                    for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                    {
                        var cell = new Vector2(x * hf.Cx, z * hf.Cz); float t = Vector2.Dot(cell - a, ab) / length2; if (t < 0f || t > 1f) continue;
                        float lateral = (a + ab * t - cell).magnitude; if (lateral > reach || (nearest.TryGetValue((x, z), out var had) && had.lateral <= lateral)) continue;
                        nearest[(x, z)] = (lateral, Mathf.Lerp(r.H[s], r.H[s + 1], t) - RoadBed);
                    }
                }
                foreach (var cell in nearest) hf.StampCell(cell.Key.Item1, cell.Key.Item2, cell.Value.target, 2.2f, ri + 1);
            }
            StampJunctions(0.4f, 1.5f, 2.2f);
            // Under a bridge the ground is left alone, except where it would poke through the deck: that is cut to below the slab.
            foreach (Crossing c in crossings)
                for (int i = c.Start; i <= c.End; i++) hf.Stamp(roads[c.Run].P[i], roads[c.Run].H[i] - 0.75f, roads[c.Run].Way.width * 0.5f + 0.6f, 2.2f, c.Run + 1);
            hf.EndCarve(true);
            // And then exactly, against the tarmac itself. The cuts above work cell by cell from the road's centre line; what is drawn is
            // triangles of tarmac over triangles of ground, and on a bend, at a strip's end or at the map's edge a corner of ground can
            // still come through. Every road strip and junction is laid over the ground point by point and the ground lowered wherever
            // it comes within 4 cm (it was 55 points of 218,000 before this, up to half a metre).
            var strips = new List<(Run road, Mesh mesh)>(); int groundLowered = 0;
            for (int ri = 0; ri < roads.Count; ri++) foreach (var (a, b) in RoadNetwork.Spans(roads[ri], inJunction[ri])) strips.Add((roads[ri], RoadNetwork.Ribbon(roads[ri], a, b, roads[ri].Way.width, 0f)));
            void KeepGroundUnder(Mesh mesh) { Vector3[] v = mesh.vertices; int[] t = mesh.triangles; for (int i = 0; i < t.Length; i += 3) groundLowered += hf.KeepBelow(v[t[i]], v[t[i + 1]], v[t[i + 2]], 0.04f); }
            foreach (var strip in strips) KeepGroundUnder(strip.mesh);
            foreach (JunctionPatch patch in patches) KeepGroundUnder(patch.Surface);
            foreach (Mesh disc in discOf.Values) KeepGroundUnder(disc);
            Debug.Log($"IDUKKI_ROAD_GROUND lowered at {groundLowered} points under {strips.Count} road strips and {patches.Count + discOf.Count} junctions");
            // One number for the shape of the ground and of every road, to the millimetre. A change that is meant to alter nothing
            // (tidying this file, say) must leave it as it was; compare the line before and after on the same machine.
            ulong terrainPrint = 14695981039346656037UL, roadPrint = 14695981039346656037UL;
            void Mix(ref ulong print, float metres)
            {
                print ^= (ulong)(long)Mathf.RoundToInt(metres * 1000f);
                print *= 1099511628211UL;
            }
            for (int z = 0; z < res; z++)
                for (int x = 0; x < res; x++)
                    Mix(ref terrainPrint, hf.H[z, x]);
            var roadMeshesToPrint = new List<Mesh>();
            foreach (var strip in strips) roadMeshesToPrint.Add(strip.mesh);
            foreach (JunctionPatch patch in patches) roadMeshesToPrint.Add(patch.Surface);
            foreach (Mesh disc in discOf.Values) roadMeshesToPrint.Add(disc);
            foreach (Mesh mesh in roadMeshesToPrint)
                foreach (Vector3 vertex in mesh.vertices)
                {
                    Mix(ref roadPrint, vertex.x);
                    Mix(ref roadPrint, vertex.y);
                    Mix(ref roadPrint, vertex.z);
                }
            Debug.Log($"IDUKKI_FINGERPRINT terrain {terrainPrint:x16} roads {roadPrint:x16}");

            // A building needs level ground under it. Where the last cuts took a bite out of a pad, that site is given up.
            sites.RemoveAll(s =>
            {
                float lo = float.MaxValue, hi = float.MinValue;
                foreach (var o in new[] { new Vector2(2.5f, 2.5f), new Vector2(-2.5f, 2.5f), new Vector2(2.5f, -2.5f), new Vector2(-2.5f, -2.5f) }) { float g = hf.Sample(s.P + o); lo = Mathf.Min(lo, g); hi = Mathf.Max(hi, g); }
                return hi - lo > 0.45f;
            });

            // ------------------------------------------------------------ terrain
            float range = data.maxHeight - data.minHeight;
            var td = new TerrainData { heightmapResolution = res }; td.size = new Vector3(data.sizeX, range, data.sizeZ); td.alphamapResolution = res - 1; td.baseMapResolution = 1024;
            AssetDatabase.CreateAsset(td, Gen + "/Terrain_" + sceneName + ".asset");
            var h01 = new float[res, res]; for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) h01[z, x] = Mathf.Clamp01(hf.H[z, x] / range);
            td.SetHeights(0, 0, h01);
            td.terrainLayers = new[]
            {
                Layer("TL_LeafLitter", "LeafLitter", 2.1f, new Color(0.92f, 0.86f, 0.74f)), Layer("TL_MudSeedlings", "MudSeedlings", 2.7f, new Color(0.74f, 0.80f, 0.62f)),
                Layer("TL_GrassGround", "GrassGround", 3.3f, new Color(0.46f, 0.60f, 0.34f)), Layer("TL_Laterite", "Laterite", 3.0f, new Color(0.52f, 0.50f, 0.47f)),
            };
            PaintTerrain(td, hf, original, lc, roadDist, roadFlat, padDist, padFlat, waterDist, waterFlat);
            Material terrainMat = TerrainMaterial("M_Terrain_" + sceneName);
            var terrainGo = Terrain.CreateTerrainGameObject(td); terrainGo.name = "Terrain"; terrainGo.isStatic = true;
            var terrain = terrainGo.GetComponent<Terrain>(); terrain.materialTemplate = terrainMat; terrain.drawInstanced = true; terrain.heightmapPixelError = 4; terrain.basemapDistance = 350;
            terrain.shadowCastingMode = ShadowCastingMode.On; terrain.treeDistance = 5000; terrain.treeCrossFadeLength = 0; terrain.detailObjectDistance = 85; terrain.detailObjectDensity = 1f;

            // ------------------------------------------------------------ roads and water
            Material asphalt = MaterialLibrary.Pbr("M_Road_Asphalt", "Asphalt", 4f, new Color(0.78f, 0.78f, 0.78f)); Material dirt = MaterialLibrary.Pbr("M_Road_Dirt", "DirtRoad", 3f, new Color(0.92f, 0.82f, 0.74f));
            Material water = MaterialLibrary.Water("M_Water_River", MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Water_Ripples_Normal.png"), 6f);
            var store = new MeshStore(Gen + "/RoadAndWaterMeshes.asset"); var roadsRoot = new GameObject("Roads").transform; int roadMeshes = 0;
            GameObject Spawn(Transform parent, string name, Mesh mesh, Material mat, bool collide)
            {
                var go = new GameObject(name) { isStatic = true }; go.transform.SetParent(parent, false); store.Add(mesh, name);
                go.AddComponent<MeshFilter>().sharedMesh = mesh; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
                if (collide) go.AddComponent<MeshCollider>().sharedMesh = mesh; return go;
            }
            static bool Paved(Run r) => r.Way.cls is "primary" or "secondary" or "tertiary" or "unclassified" or "residential";
            foreach ((Run r, Mesh mesh) in strips) { Spawn(roadsRoot, string.IsNullOrEmpty(r.Way.name) ? "Road " + r.Way.id : r.Way.name, mesh, Paved(r) ? asphalt : dirt, true); roadMeshes++; }
            // Where the ground falls away beside a junction, what shows under its edge is a bank of laterite, as beside any hill road.
            var skirtsRoot = new GameObject("Junction Skirts").transform; Material bank = MaterialLibrary.Pbr("M_Road_Bank", "Laterite", 3f, new Color(0.52f, 0.50f, 0.47f));
            for (int j = 0; j < junctions.Count; j++)
                // A junction is tarmac if any road at it is; where two earth tracks meet it is earth.
                if (patchOf.TryGetValue(j, out JunctionPatch patch)) { Material surface = patch.Roads.Exists(ri => Paved(roads[ri])) ? asphalt : dirt; Spawn(roadsRoot, "Junction", patch.Surface, surface, true); if (patch.Skirt) Spawn(skirtsRoot, "Skirt", patch.Skirt, bank, false); }
                else if (discOf.TryGetValue(j, out Mesh disc)) Spawn(roadsRoot, "Junction (disc)", disc, junctions[j].Nodes.Exists(node => Paved(roads[node.run])) ? asphalt : dirt, true);
            Debug.Log($"IDUKKI_JUNCTIONS {patches.Count} of {junctions.Count} built as one surface");
            // Where every road runs, kept with the roads: the test that the tarmac has no holes reads it.
            var centreLine = new List<Vector3>();
            for (int ri = 0; ri < roads.Count; ri++) for (int i = 0; i < roads[ri].Count; i++) if (roads[ri].Inside[i] && !overWater[ri][i]) centreLine.Add(new Vector3(roads[ri].P[i].x, roads[ri].H[i], roads[ri].P[i].y));
            roadsRoot.gameObject.AddComponent<Idukki.World.RoadSamples>().Configure(centreLine.ToArray());
            // Paint, on the main road only (village lanes in Idukki have none): a broken white centre line (3 m marks, 4.5 m gaps) and a
            // solid line near each edge. Lines stop at junctions.
            Material paint = MaterialLibrary.Plain("M_Road_Paint", new Color(0.80f, 0.80f, 0.76f), 0.30f); var markingsRoot = new GameObject("Road Markings").transform; int marked = 0;
            // Where another road's surface lies over this one (a side road joining at an angle), there is no paint: found with a grid of
            // every road's points, eight metres to a cell.
            const float Cell = 8f; var nearby = new Dictionary<(int, int), List<(Vector2 p, int road, float half)>>();
            for (int ri = 0; ri < roads.Count; ri++)
                for (int i = 0; i < roads[ri].Count; i++)
                {
                    var key = (Mathf.FloorToInt(roads[ri].P[i].x / Cell), Mathf.FloorToInt(roads[ri].P[i].y / Cell));
                    if (!nearby.TryGetValue(key, out var list)) nearby[key] = list = new List<(Vector2, int, float)>(); list.Add((roads[ri].P[i], ri, roads[ri].Way.width * 0.5f));
                }
            int painting = -1;
            bool InJunction(Vector2 p)
            {
                for (int j = 0; j < junctions.Count; j++)
                {
                    if (patchOf.TryGetValue(j, out JunctionPatch patch) && (patch.Centre - p).sqrMagnitude < (patch.Reach + 0.5f) * (patch.Reach + 0.5f)) return true;
                    float clear = junctions[j].Width * 0.87f; if ((junctions[j].P - p).sqrMagnitude < clear * clear) return true;
                }
                int cx = Mathf.FloorToInt(p.x / Cell), cy = Mathf.FloorToInt(p.y / Cell);
                for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++)
                    if (nearby.TryGetValue((cx + dx, cy + dy), out var list))
                        foreach ((Vector2 q, int road, float half) in list) if (road != painting && (q - p).sqrMagnitude < (half + 4f) * (half + 4f)) return true;
                return false;
            }
            foreach (Run r in roads)
            {
                if (r.Way.cls is not ("primary" or "secondary") || r.Way.width < 6f) continue;
                painting = roads.IndexOf(r);
                foreach (var (a, b) in RoadNetwork.Spans(r, inJunction[painting]))
                {
                    float edge = r.Way.width * 0.5f - 0.22f;
                    foreach (Mesh line in new[] { RoadNetwork.Stripe(r, a, b, 0f, 0.10f, 3f, 4.5f, 0.02f, InJunction), RoadNetwork.Stripe(r, a, b, edge, 0.10f, 1f, 0f, 0.02f, InJunction), RoadNetwork.Stripe(r, a, b, -edge, 0.10f, 1f, 0f, 0.02f, InJunction) })
                        if (line != null) { Spawn(markingsRoot, "Markings " + r.Way.id, line, paint, false); marked++; }
                }
            }
            Debug.Log($"IDUKKI_MARKINGS {marked} line meshes");
            var waterRoot = new GameObject("Water").transform;
            foreach (Run r in waters) foreach (var (a, b) in RoadNetwork.InsideSpans(r)) Spawn(waterRoot, string.IsNullOrEmpty(r.Way.name) ? r.Way.cls + " " + r.Way.id : r.Way.name, RoadNetwork.Ribbon(r, a, b, 2f * (BedHalf(r) + BankReach(r)), 0f), water, false);
            var bridgesRoot = new GameObject("Bridges").transform; Material concrete = MaterialLibrary.Pbr("M_Bridge_Concrete", "WornConcrete", 2.5f, new Color(0.86f, 0.85f, 0.82f));
            foreach (Crossing c in crossings)
            {
                GameObject bridge = Spawn(bridgesRoot, (c.River ? "Bridge " : "Culvert ") + roads[c.Run].Way.id, RoadNetwork.Bridge(roads[c.Run], c, hf), concrete, true);
                bridge.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On;
            }

            // ------------------------------------------------------------ buildings, places, vegetation, backdrop
            var buildingsRoot = new GameObject("Buildings (procedural placement)").transform; foreach (var s in sites) BuildingFactory.Create(s, buildingsRoot);
            var placesRoot = new GameObject("Places").transform;
            foreach (Place p in data.places)
            {
                if (p.x < 0 || p.z < 0 || p.x > data.sizeX || p.z > data.sizeZ) continue;
                var go = new GameObject(p.name); go.transform.SetParent(placesRoot, false); go.transform.position = new Vector3(p.x, hf.Sample(new Vector2(p.x, p.z)), p.z);
                var wp = go.AddComponent<WorldPlace>(); wp.DisplayName = p.name; wp.Kind = p.kind;
            }
            int trees = PlantVegetation(td, hf, lc, veg, roadDist, roadFlat, roadNear, waterNear, houseNear);
            PlantGroundCover(td, hf, lc, roadDist, roadFlat, padDist, padFlat, waterDist, waterFlat);
            terrain.Flush();
            BuildBackdrop(data, back, sceneName);

            // ------------------------------------------------------------ player, camera, atmosphere
            (Vector3 pos, Vector3 dir) spawn = FindSpawn(roads, hamlet);
            var jeep = (GameObject)PrefabUtility.InstantiatePrefab(VehicleFactory.CreateJeep(Gen));
            jeep.transform.SetPositionAndRotation(spawn.pos + Vector3.up * 0.75f, Quaternion.LookRotation(spawn.dir, Vector3.up));
            int autos = ParkAutos(roads, junctions, spawn.pos, spawn.dir);
            var cam = new GameObject("Main Camera") { tag = "MainCamera" }; var camera = cam.AddComponent<Camera>(); camera.farClipPlane = 14000f; camera.nearClipPlane = 0.3f; camera.fieldOfView = 58f;
            var camData = cam.AddComponent<UniversalAdditionalCameraData>(); camData.renderPostProcessing = true; camData.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; camData.antialiasingQuality = AntialiasingQuality.High;
            cam.AddComponent<AudioListener>(); cam.transform.position = jeep.transform.position - jeep.transform.forward * 7.5f + Vector3.up * 2.8f; cam.transform.LookAt(jeep.transform.position + Vector3.up);
            var follow = cam.AddComponent<FollowCamera>(); follow.SetTarget(jeep.transform); cam.AddComponent<GodMode>().Configure(follow, jeep.GetComponent<VehicleController>());
            // The player is the jeep's driver until walking is built, so health lives on the jeep for now.
            Texture2D map = MapBaker.Bake(Gen + "/Map/T_Map.png", hf, lc, roads, waters, sites, BedHalf);
            // The player: a person who starts at the wheel and can get out and walk. No body is drawn yet, so on foot the view is first person.
            var player = new GameObject("Player"); var body = player.AddComponent<CharacterController>(); body.height = 1.75f; body.radius = 0.26f; body.center = new Vector3(0f, 0.875f, 0f); body.stepOffset = 0.32f; body.slopeLimit = 46f; body.skinWidth = 0.03f; body.enabled = false;
            var walker = player.AddComponent<Idukki.Player.PlayerWalker>(); var health = player.AddComponent<Idukki.Player.PlayerHealth>();
            var footCamera = cam.AddComponent<OnFootCamera>(); footCamera.Configure(walker); footCamera.enabled = false;
            var steps = player.AddComponent<AudioSource>(); steps.outputAudioMixerGroup = Audio.AudioAssets.Group("SFX"); player.AddComponent<Idukki.Audio.FootstepAudio>().Configure(walker);
            var session = player.AddComponent<Idukki.Player.PlayerSession>(); session.Configure(jeep.GetComponent<VehicleController>(), follow, footCamera);
            // The body everyone sees: seated at the wheel to begin with (posed here so that edit-mode previews show a driver).
            GameObject human = CharacterFactory.CreateHuman(Gen, out CharacterFactory.Gait gait); var person = (GameObject)PrefabUtility.InstantiatePrefab(human); person.name = "Player Body";
            person.transform.SetPositionAndRotation(jeep.transform.TransformPoint(jeep.GetComponent<VehicleCabin>().BodySeat), jeep.transform.rotation); CharacterFactory.Pose(person, "Drive");
            person.AddComponent<Idukki.Player.PlayerBody>().Configure(session, walker, follow, footCamera, gait.Walk, gait.Run);
            // Everybody else, and the means of speaking to them.
            PeopleFactory.Populate(Gen, human, gait.Walk, sites); player.AddComponent<Idukki.People.Talk>();
            UI.UiAssets.AddScreen<Hud>("HUD", "Assets/_Project/UI/Hud/Hud.uxml", 0).Configure(session, health, map, new Vector2(data.sizeX, data.sizeZ), data.minHeight);
            UI.UiAssets.AddScreen<PauseMenu>("Menu", "Assets/_Project/UI/Menu/PauseMenu.uxml", 10);
            new GameObject("Game Audio").AddComponent<Idukki.Audio.GameAudio>().Configure(Audio.AudioAssets.Mixer(), Audio.AudioAssets.Group("UI"));
            new GameObject("Bird Song").AddComponent<Idukki.Audio.BirdSong>().Configure(Audio.AudioAssets.Group("Ambience"));
            new GameObject("Bird Life").AddComponent<Idukki.Nature.BirdLife>().Configure(BirdFactory.CreateAll(Gen));
            SkyAndLighting.EnableHaze(3600f);

            foreach (Terrain t in Terrain.activeTerrains)        // the build leaves out the shader for a fifth ground layer (Build/ShaderStripping)
                if (t.terrainData.terrainLayers.Length > Build.ShaderStripping.MaxTerrainLayers) throw new System.InvalidOperationException($"{t.name} has {t.terrainData.terrainLayers.Length} ground layers; the limit is {Build.ShaderStripping.MaxTerrainLayers}. Raise it in ShaderStripping and stop stripping the terrain Add Pass first.");
            store.Save(); AssetDatabase.SaveAssets();
            string scenePath = "Assets/_Project/Scenes/" + sceneName + ".unity"; EditorSceneManager.SaveScene(scene, scenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(scenePath, true) };
            Debug.Log($"IDUKKI_IMPORT_OK {region}: {data.sizeX:0}x{data.sizeZ:0} m, {roadMeshes} road meshes, {junctions.Count} junctions, {sites.Count} buildings, {trees} plants, spawn {spawn.pos}");
        }

        // ------------------------------------------------------------------ steps

        /// <summary>The 30 m elevation source is smooth; real hillsides are not. Adds fine relief (stronger on steep ground), fading to nothing at the region edge.</summary>
        static void AddGroundDetail(HeightField hf)
        {
            int res = hf.Res; var delta = new float[res, res];
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++)
            {
                float wx = x * hf.Cx, wz = z * hf.Cz, n = 0;
                n += (Mathf.PerlinNoise(wx / 90f + 13.1f, wz / 90f + 7.7f) - 0.5f) * 2f; n += (Mathf.PerlinNoise(wx / 37f + 3.3f, wz / 37f + 51.2f) - 0.5f);
                n += (Mathf.PerlinNoise(wx / 15f + 81.4f, wz / 15f + 2.9f) - 0.5f) * 0.5f; n += (Mathf.PerlinNoise(wx / 6f + 9.5f, wz / 6f + 33.8f) - 0.5f) * 0.22f;
                float amp = Mathf.Lerp(0.22f, 2.0f, Mathf.InverseLerp(8f, 40f, hf.SlopeDegrees(x, z)));
                float edge = Mathf.Clamp01(Mathf.Min(Mathf.Min(wx, hf.SizeX - wx), Mathf.Min(wz, hf.SizeZ - wz)) / 120f);
                delta[z, x] = n * amp * edge;
            }
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) hf.H[z, x] += delta[z, x];
        }

        static TerrainLayer Layer(string name, string set, float tile, Color tint)
        {
            string b = MaterialLibrary.PolyHaven + set + "/T_" + set;
            var layer = new TerrainLayer
            {
                diffuseTexture = MaterialLibrary.Load<Texture2D>(b + "_Albedo.jpg"), normalMapTexture = MaterialLibrary.Load<Texture2D>(b + "_Normal.jpg"), maskMapTexture = MaterialLibrary.Load<Texture2D>(b + "_Mask.png"),
                tileSize = new Vector2(tile, tile), normalScale = 1f, diffuseRemapMax = new Vector4(tint.r, tint.g, tint.b, 1f),
            };
            AssetDatabase.CreateAsset(layer, Gen + "/" + name + ".terrainlayer"); return layer;
        }

        static Material TerrainMaterial(string name)
        {
            var m = new Material(Shader.Find("Universal Render Pipeline/Terrain/Lit")); m.SetFloat("_EnableHeightBlend", 1f); m.EnableKeyword("_TERRAIN_BLEND_HEIGHT"); m.SetFloat("_HeightTransition", 0.18f);
            m.SetFloat("_EnableInstancedPerPixelNormal", 1f); m.enableInstancing = true; AssetDatabase.CreateAsset(m, Gen + "/" + name + ".mat"); return m;
        }

        static float Fbm(float wx, float wz, float scale, float seed)
            => (Mathf.PerlinNoise(wx / scale + seed, wz / scale + seed * 1.7f) * 0.6f + Mathf.PerlinNoise(wx / (scale * 0.37f) + seed * 2.3f, wz / (scale * 0.37f) + seed) * 0.4f);

        /// <summary>
        /// Layers: 0 leaf litter, 1 wet earth with seedlings, 2 grass, 3 laterite (road verges, cut slopes, yards, very steep ground).
        /// Under trees the ground is litter broken by patches of seedlings and grass; open land is mostly grass. Mixing by noise at several
        /// scales is what stops a tiled texture from reading as rows on a hillside.
        /// </summary>
        static void PaintTerrain(TerrainData td, HeightField hf, float[,] original, byte[,] lc, float[,] roadDist, float[,] roadFlat, float[,] padDist, float[,] padFlat, float[,] waterDist, float[,] waterFlat)
        {
            int n = td.alphamapResolution, lcn = lc?.GetLength(0) ?? 0; var a = new float[n, n, 4];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                float slope = hf.SlopeDegrees(x, z), wx = x * hf.Cx, wz = z * hf.Cz;
                byte cls = lcn > 0 ? lc[Mathf.Min(lcn - 1, z * lcn / n), Mathf.Min(lcn - 1, x * lcn / n)] : (byte)10;
                float earth = 0f, verge = 0f;
                if (roadDist[z, x] != float.MaxValue)
                {
                    earth = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(roadFlat[z, x] - 0.7f, roadFlat[z, x] + 0.1f + 0.9f * Mathf.PerlinNoise(wx / 5f + 41f, wz / 5f + 3f), roadDist[z, x]));       // ragged verge, not a ruled stripe
                    earth = Mathf.Max(earth, 0.9f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.7f, 2.2f, Mathf.Abs(original[z, x] - hf.H[z, x]))));       // cut and fill faces show bare laterite
                    verge = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(roadFlat[z, x] + 2f, roadFlat[z, x] + 9f, roadDist[z, x]));        // sunlit roadsides grow grass
                }
                if (padDist[z, x] != float.MaxValue) earth = Mathf.Max(earth, 0.8f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(padFlat[z, x], padFlat[z, x] + 2.5f, padDist[z, x])));
                earth = Mathf.Max(earth, 0.85f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(43f, 56f, slope + (Fbm(wx, wz, 9f, 61f) - 0.5f) * 10f)));
                float bank = waterDist[z, x] == float.MaxValue ? 0f : Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(waterFlat[z, x] + 2.4f, waterFlat[z, x] + 4.2f + 3.5f * Fbm(wx, wz, 6f, 47f), waterDist[z, x]));   // stream beds and banks are wet earth, not lawn
                float open = cls == 10 ? 0f : cls == 50 ? 0.55f : 1f;
                float grass = Mathf.Clamp01(Mathf.Max(open * 0.85f, verge * 0.8f) + Mathf.SmoothStep(0.56f, 0.74f, Fbm(wx, wz, 31f, 5f)) * 0.75f + (Fbm(wx, wz, 5.5f, 23f) - 0.5f) * 0.5f);
                float seedlings = Mathf.Clamp01(Mathf.SmoothStep(0.40f, 0.62f, Fbm(wx, wz, 14f, 37f)) * 0.9f + (Fbm(wx, wz, 4.2f, 71f) - 0.5f) * 0.6f) * (1f - grass);
                grass *= 1f - bank; seedlings = Mathf.Clamp01(seedlings * (1f - bank) + bank * 0.92f);
                float rest = 1f - earth;
                a[z, x, 0] = rest * (1f - grass - seedlings); a[z, x, 1] = rest * seedlings; a[z, x, 2] = rest * grass; a[z, x, 3] = earth;
            }
            td.SetAlphamaps(0, 0, a); EditorUtility.SetDirty(td);
        }

        /// <summary>
        /// Grass tufts as terrain details, so bare ground texture is not what the player looks at up close.
        /// Thick on sunlit verges and open land, in patches under the trees, none on roads, yards, water, laterite cuts or very steep ground.
        /// </summary>
        static void PlantGroundCover(TerrainData td, HeightField hf, byte[,] lc, float[,] roadDist, float[,] roadFlat, float[,] padDist, float[,] padFlat, float[,] waterDist, float[,] waterFlat)
        {
            const int n = 2048; td.SetDetailResolution(n, 32); td.SetDetailScatterMode(DetailScatterMode.InstanceCountMode);
            Texture2D Tex(string name) => MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Vegetation/Textures/" + name);
            DetailPrototype Proto(string tex, float wMin, float wMax, float hMin, float hMax, Color healthy, Color dry) => new DetailPrototype
            {
                usePrototypeMesh = false, prototypeTexture = Tex(tex), renderMode = DetailRenderMode.Grass, minWidth = wMin, maxWidth = wMax, minHeight = hMin, maxHeight = hMax,
                healthyColor = healthy, dryColor = dry, noiseSpread = 0.35f, alignToGround = 0f, useInstancing = false,
            };
            td.detailPrototypes = new[]
            {
                Proto("T_Grass_Strip_Albedo.png", 1.0f, 1.7f, 0.24f, 0.58f, new Color(0.86f, 0.94f, 0.72f), new Color(0.80f, 0.82f, 0.56f)),
            };
            td.wavingGrassStrength = 0.35f; td.wavingGrassSpeed = 0.35f; td.wavingGrassAmount = 0.22f; td.wavingGrassTint = new Color(0.72f, 0.72f, 0.72f);
            int lcn = lc?.GetLength(0) ?? 0, hr = hf.Res; var grass = new int[n, n]; var rnd = new System.Random(977);
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                float wx = (x + 0.5f) * hf.SizeX / n, wz = (z + 0.5f) * hf.SizeZ / n; int hx = Mathf.Min(hr - 1, (int)(wx / hf.Cx + 0.5f)), hz = Mathf.Min(hr - 1, (int)(wz / hf.Cz + 0.5f));
                float rd = roadDist[hz, hx], verge = 0f;
                if (rd != float.MaxValue) { if (rd < roadFlat[hz, hx] + 0.9f) continue; verge = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(roadFlat[hz, hx] + 2f, roadFlat[hz, hx] + 10f, rd)); }
                if (padDist[hz, hx] != float.MaxValue && padDist[hz, hx] < padFlat[hz, hx] + 1.2f) continue;
                if ((waterDist[hz, hx] != float.MaxValue && waterDist[hz, hx] < waterFlat[hz, hx] + 3.6f) || hf.SlopeDegrees(hx, hz) > 46f) continue;
                byte cls = lcn > 0 ? lc[Mathf.Min(lcn - 1, (int)(wz / hf.SizeZ * lcn)), Mathf.Min(lcn - 1, (int)(wx / hf.SizeX * lcn))] : (byte)10;
                float open = cls == 10 ? 0f : cls == 50 ? 0.55f : 1f;
                float g = Mathf.Clamp01(Mathf.Max(open * 0.85f, verge * 0.9f) + Mathf.SmoothStep(0.56f, 0.74f, Fbm(wx, wz, 31f, 5f)) * 0.75f) * Mathf.Lerp(0.55f, 1f, Fbm(wx, wz, 3.1f, 88f));
                if (g < 0.22f) continue;          // grass grows in patches; a lone tuft on bare ground looks planted
                float gc = g * 9f;                // metre-wide strips of blades per 1.5 m cell
                grass[z, x] = Mathf.Min(16, (int)gc + (rnd.NextDouble() < gc - (int)gc ? 1 : 0));
            }
            td.SetDetailLayer(0, 0, 0, grass); EditorUtility.SetDirty(td);
        }

        /// <summary>Forest from satellite land cover: closed canopy on tree-cover cells, coconut palms near homes, cardamom undergrowth along the roads.</summary>
        static int PlantVegetation(TerrainData td, HeightField hf, byte[,] lc, List<VegetationFactory.Prototype> veg, float[,] roadDist, float[,] roadFlat, ProximityGrid roadNear, ProximityGrid waterNear, ProximityGrid houseNear)
        {
            var protos = new List<TreePrototype>(); var index = new Dictionary<string, int>();
            foreach (var p in veg)
            {
                index[p.Name] = protos.Count; protos.Add(new TreePrototype { prefab = p.Prefab });
                if (p.SolidPrefab) { index[p.Name + "_Solid"] = protos.Count; protos.Add(new TreePrototype { prefab = p.SolidPrefab }); }
            }
            td.treePrototypes = protos.ToArray(); var rnd = new System.Random(4711); var list = new List<TreeInstance>(); int lcn = lc?.GetLength(0) ?? 0;
            float R() => (float)rnd.NextDouble();
            byte Cover(Vector2 p) => lcn > 0 ? lc[Mathf.Clamp((int)(p.y / hf.SizeZ * lcn), 0, lcn - 1), Mathf.Clamp((int)(p.x / hf.SizeX * lcn), 0, lcn - 1)] : (byte)10;
            bool OnRoad(Vector2 p, float clearance)
            {
                int x = Mathf.Clamp(Mathf.RoundToInt(p.x / hf.Cx), 0, hf.Res - 1), z = Mathf.Clamp(Mathf.RoundToInt(p.y / hf.Cz), 0, hf.Res - 1);
                return roadDist[z, x] != float.MaxValue && roadDist[z, x] < roadFlat[z, x] + clearance;
            }
            void Add(string proto, Vector2 p, float scaleMin, float scaleMax)
            {
                float s = Mathf.Lerp(scaleMin, scaleMax, R());
                list.Add(new TreeInstance { position = new Vector3(p.x / hf.SizeX, 0, p.y / hf.SizeZ), prototypeIndex = index[proto], widthScale = s * Mathf.Lerp(0.9f, 1.1f, R()), heightScale = s, rotation = R() * Mathf.PI * 2f, color = Color.white, lightmapColor = Color.white });
            }
            const float cell = 7.5f;
            for (float z = cell * 0.5f; z < hf.SizeZ; z += cell) for (float x = cell * 0.5f; x < hf.SizeX; x += cell)
            {
                var p = new Vector2(x + (R() - 0.5f) * cell * 0.9f, z + (R() - 0.5f) * cell * 0.9f); byte c = Cover(p);
                if (R() > (c == 10 ? 0.66f : c == 50 ? 0.16f : 0.08f)) continue;
                if (OnRoad(p, 2.4f) || waterNear.Distance(p) < 5.5f || houseNear.Distance(p) < 11f || hf.SlopeDegrees(p) > 56f) continue;
                bool settled = houseNear.Distance(p) < 45f; float pick = R();
                string name = settled && pick < 0.30f ? "Tree_Coconut_A" : pick < 0.60f ? "Tree_Broadleaf_A" : pick < 0.82f ? "Tree_Broadleaf_B" : "Tree_Broadleaf_C";
                Add(roadNear.Distance(p) < 16f ? name + "_Solid" : name, p, 0.80f, 1.30f);
            }
            const float shrubCell = 3.6f;
            for (float z = shrubCell * 0.5f; z < hf.SizeZ; z += shrubCell) for (float x = shrubCell * 0.5f; x < hf.SizeX; x += shrubCell)
            {
                var p = new Vector2(x + (R() - 0.5f) * shrubCell, z + (R() - 0.5f) * shrubCell);
                if (roadNear.Distance(p) > 34f || R() > 0.55f || OnRoad(p, 1.3f) || waterNear.Distance(p) < 4f || houseNear.Distance(p) < 9f || hf.SlopeDegrees(p) > 50f) continue;
                Add("Shrub_Cardamom_A", p, 0.65f, 1.15f);
            }
            td.SetTreeInstances(list.ToArray(), true); return list.Count;
        }

        /// <summary>The wider hills around the detailed area, at low detail and without collision, so every view ends in real ridgelines.</summary>
        static void BuildBackdrop(WorldData near, WorldData far, string sceneName)
        {
            float[,] h = far.ReadHeights(); int res = far.res; byte[,] lc = far.ReadLandCover(); float range = far.maxHeight - far.minHeight;
            float mx = near.sizeX / (float)(near.bbox.east - near.bbox.west), mz = near.sizeZ / (float)(near.bbox.north - near.bbox.south);
            float ox = (float)(far.bbox.west - near.bbox.west) * mx, oz = (float)(far.bbox.south - near.bbox.south) * mz;
            for (int z = 0; z < res; z++) for (int x = 0; x < res; x++)       // sink the part hidden under the detailed terrain
            {
                float wx = ox + x * far.sizeX / (res - 1), wz = oz + z * far.sizeZ / (res - 1);
                float inside = Mathf.Min(Mathf.Min(wx, near.sizeX - wx), Mathf.Min(wz, near.sizeZ - wz));
                if (inside > 0) h[z, x] = Mathf.Max(0f, h[z, x] - 30f * Mathf.SmoothStep(0f, 1f, inside / 45f));
            }
            var td = new TerrainData { heightmapResolution = res }; td.size = new Vector3(far.sizeX, range, far.sizeZ); td.alphamapResolution = 1024; td.baseMapResolution = 1024;
            AssetDatabase.CreateAsset(td, Gen + "/Terrain_" + sceneName + "_Backdrop.asset");
            var h01 = new float[res, res]; for (int z = 0; z < res; z++) for (int x = 0; x < res; x++) h01[z, x] = Mathf.Clamp01(h[z, x] / range);
            td.SetHeights(0, 0, h01);
            var canopy = new TerrainLayer
            {
                diffuseTexture = MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Canopy_Aerial_Albedo.png"), normalMapTexture = MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Environment/T_Canopy_Aerial_Normal.png"),
                tileSize = new Vector2(85, 85), normalScale = 1.4f, smoothness = 0.05f,
            };
            AssetDatabase.CreateAsset(canopy, Gen + "/TL_Canopy_Aerial.terrainlayer");
            td.terrainLayers = new[] { canopy, Layer("TL_Backdrop_Grass", "GrassGround", 14f, new Color(0.66f, 0.80f, 0.56f)), Layer("TL_Backdrop_Rock", "RockFace", 30f, new Color(0.78f, 0.76f, 0.72f)) };
            int n = td.alphamapResolution, lcn = lc?.GetLength(0) ?? 0; var a = new float[n, n, 3];
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++)
            {
                byte cls = lcn > 0 ? lc[Mathf.Min(lcn - 1, z * lcn / n), Mathf.Min(lcn - 1, x * lcn / n)] : (byte)10;
                float rock = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(44f, 58f, td.GetSteepness(x / (n - 1f), z / (n - 1f)))), tree = cls == 10 ? 1f : 0.1f;
                a[z, x, 0] = (1 - rock) * tree; a[z, x, 1] = (1 - rock) * (1 - tree); a[z, x, 2] = rock;
            }
            td.SetAlphamaps(0, 0, a); EditorUtility.SetDirty(td);
            var go = Terrain.CreateTerrainGameObject(td); go.name = "Backdrop Terrain"; go.isStatic = true; go.transform.position = new Vector3(ox, far.minHeight - near.minHeight - BackdropDrop, oz);
            Object.DestroyImmediate(go.GetComponent<TerrainCollider>());
            var t = go.GetComponent<Terrain>(); t.materialTemplate = TerrainMaterial("M_Terrain_" + sceneName + "_Backdrop"); t.drawInstanced = true; t.heightmapPixelError = 7; t.basemapDistance = 2000; t.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Start on the widest road, a short walk from the hamlet centre, facing it.</summary>
        /// <summary>
        /// Auto rickshaws: one a few steps up the road from where the player starts, and a stand of three at each of the busiest
        /// junctions, parked nose to tail at the edge of the carriageway on the left, facing the junction, as they wait in any Kerala town.
        /// </summary>
        static int ParkAutos(List<Run> roads, List<Junction> junctions, Vector3 spawn, Vector3 spawnDir)
        {
            GameObject prefab = VehicleFactory.CreateAuto(Gen); Transform root = new GameObject("Auto Stands").transform; int parked = 0;
            // A point a given distance along a road from one of its points, if the road runs that far on open ground.
            bool Along(Run r, int from, int step, float metres, out Vector2 p, out float h, out Vector2 dir)
            {
                float left = metres;
                for (int i = from; i + step >= 1 && i + step < r.Count - 1; i += step)
                {
                    float seg = Vector2.Distance(r.P[i], r.P[i + step]);
                    if (seg >= left) { float t = left / seg; p = Vector2.Lerp(r.P[i], r.P[i + step], t); h = Mathf.Lerp(r.H[i], r.H[i + step], t); dir = (r.P[i + step] - r.P[i]).normalized; return r.Inside[i] && r.Inside[i + step]; }
                    left -= seg;
                }
                p = default; h = 0f; dir = default; return false;
            }
            void Park(Transform parent, string name, Vector2 p, float h, Vector2 heading, float roadWidth)
            {
                Vector2 kerb = new Vector2(-heading.y, heading.x) * Mathf.Max(0.9f, roadWidth * 0.5f - 0.85f);         // to the left of the way it faces
                var auto = (GameObject)PrefabUtility.InstantiatePrefab(prefab); auto.name = name; auto.transform.SetParent(parent, true);
                auto.transform.SetPositionAndRotation(new Vector3(p.x + kerb.x, h + 0.47f, p.y + kerb.y), Quaternion.LookRotation(new Vector3(heading.x, 0f, heading.y), Vector3.up)); parked++;
            }
            (Run run, int index) Nearest(Vector2 p, float within)
            {
                Run best = null; int at = -1; float bestScore = float.MaxValue;
                foreach (Run r in roads)
                {
                    if (r.Way.bridge || r.Way.width < 4.5f) continue;
                    for (int i = 2; i < r.Count - 2; i++) { float d = Vector2.Distance(r.P[i], p); if (d > within) continue; float score = d - r.Way.width * 3f; if (score < bestScore) { bestScore = score; best = r; at = i; } }
                }
                return (best, at);
            }
            // Beside the start: ten metres ahead of the jeep, so the first thing a player can do is walk over and take it.
            var here = Nearest(new Vector2(spawn.x, spawn.z), 6f);
            if (here.run != null)
            {
                Vector2 ahead = new Vector2(spawnDir.x, spawnDir.z); int step = Vector2.Dot(here.run.P[here.index + 1] - here.run.P[here.index], ahead) >= 0f ? 1 : -1;
                if (Along(here.run, here.index, step, 14f, out Vector2 p, out float h, out Vector2 dir)) Park(root, "Auto (start)", p, h, dir, here.run.Way.width);
            }
            // Stands: widest junctions first, well apart, away from the start.
            var chosen = new List<Vector2>(); var order = new List<Junction>(junctions); order.Sort((a, b) => b.Width.CompareTo(a.Width));
            foreach (Junction j in order)
            {
                if (chosen.Count >= 4) break;
                if (Vector2.Distance(j.P, new Vector2(spawn.x, spawn.z)) < 120f) continue;
                bool crowded = false; foreach (Vector2 c in chosen) if (Vector2.Distance(c, j.P) < 300f) crowded = true;
                if (crowded) continue;
                var near = Nearest(j.P, j.Width * 0.9f); if (near.run == null) continue;
                foreach (int step in new[] { 1, -1 })
                {
                    var spots = new List<(Vector2 p, float h, Vector2 dir)>();
                    for (int k = 0; k < 3; k++) if (Along(near.run, near.index, step, j.Width * 0.6f + 6f + k * 3.5f, out Vector2 p, out float h, out Vector2 dir)) spots.Add((p, h, dir));
                    if (spots.Count < 3) continue;
                    bool clear = true; foreach (var s in spots) foreach (Junction other in junctions) if (!other.P.Equals(j.P) && Vector2.Distance(other.P, s.p) < other.Width + 3f) clear = false;
                    if (!clear) continue;
                    Transform stand = new GameObject("Stand " + (chosen.Count + 1)).transform; stand.SetParent(root, false); stand.position = new Vector3(j.P.x, j.H, j.P.y);
                    for (int k = 0; k < 3; k++) Park(stand, "Auto " + (k + 1), spots[k].p, spots[k].h, -spots[k].dir, near.run.Way.width);
                    chosen.Add(j.P); break;
                }
            }
            Debug.Log($"IDUKKI_AUTOS {parked} parked, {chosen.Count} stands");
            return parked;
        }

        static (Vector3, Vector3) FindSpawn(List<Run> roads, Vector2 hamlet)
        {
            float best = float.MaxValue; Vector3 pos = new Vector3(hamlet.x, 0, hamlet.y), dir = Vector3.forward;
            foreach (Run r in roads)
                for (int i = 3; i < r.Count - 3; i++)
                {
                    if (!r.Inside[i] || r.Way.bridge) continue;
                    float d = Vector2.Distance(r.P[i], hamlet), score = Mathf.Abs(d - 170f) - r.Way.width * 60f; if (score >= best) continue;
                    best = score; pos = new Vector3(r.P[i].x, r.H[i], r.P[i].y); Vector2 along = (r.P[i + 2] - r.P[i - 2]).normalized;
                    if (Vector2.Dot(along, hamlet - r.P[i]) < 0) along = -along;
                    dir = new Vector3(along.x, 0, along.y);
                }
            return (pos, dir);
        }

        /// <summary>Keeps generated meshes in one asset file instead of bloating the scene.</summary>
        sealed class MeshStore
        {
            readonly string _path; Object _host; int _count;
            public MeshStore(string path) { _path = path; }
            public void Add(Mesh m, string name) { m.name = name + "_" + _count++; if (_host == null) { AssetDatabase.CreateAsset(m, _path); _host = m; } else AssetDatabase.AddObjectToAsset(m, _host); }
            public void Save() { if (_host != null) EditorUtility.SetDirty(_host); }
        }
    }
}
