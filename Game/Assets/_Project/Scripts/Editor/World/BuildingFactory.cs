using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Procedural Kerala hill-country buildings: tiled-roof houses with a front verandah, and roadside shops with shutters
    /// and a tin awning. Positions chosen here are plausible, not surveyed - real buildings replace them as they are mapped.
    /// Local space: +Z is the front (faces the road), origin on the ground at the centre of the building.
    /// </summary>
    public static class BuildingFactory
    {
        public struct Site { public Vector2 P; public float Yaw, PadHeight, Width, Depth; public bool Shop; public int Seed; public HomeFactory.Wanted? Home; }

        const int Plaster = 0, Roof = 1, Wood = 2, Glass = 3, Concrete = 4, Iron = 5;
        static Material[] _plaster; static Material _tiles, _wood, _glass, _concrete, _iron; static Object _meshHost; static string _gen;

        public static void Begin(string gen)
        {
            _gen = gen; _meshHost = null;
            Color[] tints = { new(0.95f, 0.93f, 0.88f), new(0.94f, 0.87f, 0.70f), new(0.95f, 0.84f, 0.52f), new(0.92f, 0.72f, 0.70f), new(0.74f, 0.88f, 0.74f), new(0.70f, 0.82f, 0.92f), new(0.86f, 0.64f, 0.40f) };
            _plaster = new Material[tints.Length];
            for (int i = 0; i < tints.Length; i++) _plaster[i] = MaterialLibrary.Pbr("M_Plaster_Tint" + i, "PaintedPlaster", 2.5f, tints[i], 0.7f);
            _tiles = MaterialLibrary.Pbr("M_Roof_ClayTiles", "ClayRoofTiles", 1.6f, new Color(0.92f, 0.82f, 0.78f));
            _wood = MaterialLibrary.Pbr("M_Wood_Door", "WoodDoor", 1.1f, new Color(0.62f, 0.50f, 0.40f));
            _glass = MaterialLibrary.Plain("M_Window_Dark", new Color(0.05f, 0.07f, 0.08f), 0.9f);
            _concrete = MaterialLibrary.Pbr("M_Concrete_Worn", "WornConcrete", 2.5f, new Color(0.80f, 0.79f, 0.76f));
            _iron = MaterialLibrary.Pbr("M_Iron_Corrugated", "CorrugatedIron", 1.2f, new Color(0.72f, 0.74f, 0.76f));
        }

        /// <summary>Walks the roads and proposes building sites: a shop row at the hamlet centre and homesteads along the lanes.</summary>
        public static List<Site> ChooseSites(List<Run> roads, HeightField hf, float[,] roadDist, float[,] roadFlat, ProximityGrid water, Vector2 hamlet, int seed, List<Site> homes)
        {
            var rnd = new System.Random(seed); var sites = new List<Site>(homes);
            bool Free(Vector2 p, float clearance)
            {
                if (p.x < 40 || p.y < 40 || p.x > hf.SizeX - 40 || p.y > hf.SizeZ - 40) return false;
                int x = Mathf.RoundToInt(p.x / hf.Cx), z = Mathf.RoundToInt(p.y / hf.Cz);
                if (roadDist[z, x] != float.MaxValue && roadDist[z, x] < roadFlat[z, x] + 1.5f) return false;
                if (water.Distance(p) < 14f || hf.SlopeDegrees(p) > 21f) return false;
                foreach (var s in sites) if (Vector2.Distance(s.P, p) < (s.Home.HasValue ? Mathf.Max(clearance, 24f) : clearance)) return false;
                return true;
            }
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            foreach (Run r in roads)
            {
                if (r.Way.bridge || r.Way.cls is "path" or "steps" or "track") continue;
                float next = R(10, 40), dist = 0;
                for (int i = 2; i < r.Count - 2; i++)
                {
                    dist += RoadNetwork.Step; if (dist < next || !r.Inside[i]) continue;
                    float toHamlet = Vector2.Distance(r.P[i], hamlet); bool shop = toHamlet < 150f; Vector2 dir = (r.P[i + 1] - r.P[i - 1]).normalized, normal = new Vector2(-dir.y, dir.x);
                    for (int sideIndex = 0; sideIndex < (shop ? 2 : 1); sideIndex++)
                    {
                        float side = shop ? (sideIndex == 0 ? 1 : -1) : (rnd.Next(2) == 0 ? 1 : -1);
                        float width = shop ? R(6.5f, 10.5f) : R(7.5f, 11f), depth = shop ? 5f : R(6f, 8f), setback = r.Way.width * 0.5f + (shop ? 2.2f : R(6f, 12f)) + depth * 0.5f + (shop ? 0f : 2.4f);
                        Vector2 p = r.P[i] + normal * side * setback; float ground = hf.Sample(p);
                        if (!Free(p, shop ? width * 0.5f + 5.5f : 20f) || Mathf.Abs(ground - r.H[i]) > (shop ? 2.2f : 4.5f)) continue;
                        Vector2 face = -normal * side;
                        sites.Add(new Site { P = p, Yaw = Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg, PadHeight = r.H[i] + Mathf.Clamp(ground - r.H[i], shop ? -0.1f : -0.8f, shop ? 0.25f : 1.8f), Width = width, Depth = depth, Shop = shop, Seed = rnd.Next() });
                    }
                    dist = 0; next = shop ? R(9, 13) : (toHamlet < 450f ? R(28, 55) : R(60, 150));
                }
            }
            return sites;
        }

        public static GameObject Create(Site s, Transform parent)
        {
            var rnd = new System.Random(s.Seed); var mb = new MeshBuilder(6);
            if (s.Shop) Shop(mb, s.Width, s.Depth, rnd); else House(mb, s.Width, s.Depth, rnd);
            Mesh mesh = mb.Build((s.Shop ? "SM_Building_Shop_" : "SM_Building_House_") + s.Seed);
            if (_meshHost == null) { AssetDatabase.CreateAsset(mesh, _gen + "/BuildingMeshes.asset"); _meshHost = mesh; } else AssetDatabase.AddObjectToAsset(mesh, _meshHost);
            var go = new GameObject(s.Shop ? "Shop" : "House") { isStatic = true }; go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(s.P.x, s.PadHeight, s.P.y), Quaternion.Euler(0, s.Yaw, 0));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { _plaster[rnd.Next(_plaster.Length)], _tiles, _wood, _glass, _concrete, _iron };
            go.AddComponent<MeshCollider>().sharedMesh = mesh; return go;
        }

        static void Wall(MeshBuilder mb, int sub, Vector3 bl, Vector3 br, float h) => mb.Quad(sub, bl, br, br + Vector3.up * h, bl + Vector3.up * h);

        static void House(MeshBuilder mb, float W, float D, System.Random rnd)
        {
            const float y0 = 0.5f, wallH = 3.0f, over = 0.65f, vd = 2.3f; float y1 = y0 + wallH, hw = W / 2, hd = D / 2, pitch = Mathf.Tan(27f * Mathf.Deg2Rad);
            mb.Box(Concrete, new Vector3(0, y0 - 0.9f, 0), new Vector3(W + 0.5f, 1.8f, D + 0.5f)); mb.Box(Concrete, new Vector3(0, y0 - 0.9f, hd + vd / 2), new Vector3(W + 0.5f, 1.8f, vd));
            mb.Box(Concrete, new Vector3(0, y0 - 1.1f, hd + vd + 0.35f), new Vector3(1.6f, 1.4f, 0.5f));      // front step
            Wall(mb, Plaster, new Vector3(hw, y0, hd), new Vector3(-hw, y0, hd), wallH); Wall(mb, Plaster, new Vector3(-hw, y0, -hd), new Vector3(hw, y0, -hd), wallH);
            Wall(mb, Plaster, new Vector3(hw, y0, -hd), new Vector3(hw, y0, hd), wallH); Wall(mb, Plaster, new Vector3(-hw, y0, hd), new Vector3(-hw, y0, -hd), wallH);
            float eave = y1 - over * pitch, ridge = y1 + hd * pitch, ex = hw + 0.45f, ez = hd + over;
            Vector3 fa = new(ex, eave, ez), fb = new(-ex, eave, ez), fc = new(-ex, ridge, 0), fd = new(ex, ridge, 0), ba = new(-ex, eave, -ez), bb = new(ex, eave, -ez);
            mb.Quad(Roof, fa, fb, fc, fd); mb.Quad(Roof, ba, bb, fd, fc); Vector3 dn = Vector3.down * 0.09f;
            mb.Quad(Wood, fb + dn, fa + dn, fd + dn, fc + dn); mb.Quad(Wood, bb + dn, ba + dn, fc + dn, fd + dn);
            mb.Tri(Plaster, new Vector3(hw, y1, -hd), new Vector3(hw, y1, hd), new Vector3(hw, ridge - 0.05f, 0)); mb.Tri(Plaster, new Vector3(-hw, y1, hd), new Vector3(-hw, y1, -hd), new Vector3(-hw, ridge - 0.05f, 0));
            // verandah: lean-to roof on square pillars
            float vh = y1 - 0.25f, vl = vh - 0.80f, vz = hd + vd + 0.45f; Vector3 va = new(ex, vl, vz), vb = new(-ex, vl, vz), vc = new(-ex, vh, hd), vdd = new(ex, vh, hd);
            mb.Quad(Roof, va, vb, vc, vdd); mb.Quad(Wood, vb + dn, va + dn, vdd + dn, vc + dn);
            int pillars = W > 9f ? 4 : 3; float pz = hd + vd - 0.2f, ptop = Mathf.Lerp(vh, vl, (pz - hd) / (vz - hd)) - 0.08f;
            for (int i = 0; i < pillars; i++) { float x = Mathf.Lerp(-hw + 0.25f, hw - 0.25f, i / (float)(pillars - 1)); mb.Box(Plaster, new Vector3(x, (y0 + ptop) / 2, pz), new Vector3(0.26f, ptop - y0, 0.26f)); }
            float doorX = (rnd.Next(3) - 1) * W * 0.12f; mb.Box(Wood, new Vector3(doorX, y0 + 1.05f, hd + 0.03f), new Vector3(1.0f, 2.1f, 0.07f));
            foreach (float s in new[] { -1f, 1f })
            {
                float wx = s * W * 0.31f; mb.Box(Wood, new Vector3(wx, y0 + 1.6f, hd + 0.03f), new Vector3(1.25f, 1.3f, 0.07f)); mb.Box(Glass, new Vector3(wx, y0 + 1.6f, hd + 0.05f), new Vector3(1.03f, 1.08f, 0.06f));
                mb.Box(Wood, new Vector3(s * (hw + 0.03f), y0 + 1.6f, 0), new Vector3(0.07f, 1.3f, 1.25f)); mb.Box(Glass, new Vector3(s * (hw + 0.05f), y0 + 1.6f, 0), new Vector3(0.06f, 1.08f, 1.03f));
            }
        }

        static void Shop(MeshBuilder mb, float W, float D, System.Random rnd)
        {
            const float y0 = 0.3f, wallH = 3.2f; float hw = W / 2, hd = D / 2, y1 = y0 + wallH;
            mb.Box(Concrete, new Vector3(0, y0 - 0.9f, 0.6f), new Vector3(W + 0.4f, 1.8f, D + 1.6f));
            Wall(mb, Plaster, new Vector3(-hw, y0, -hd), new Vector3(hw, y0, -hd), wallH); Wall(mb, Plaster, new Vector3(hw, y0, -hd), new Vector3(hw, y0, hd), wallH); Wall(mb, Plaster, new Vector3(-hw, y0, hd), new Vector3(-hw, y0, -hd), wallH);
            mb.Box(Concrete, new Vector3(0, y1 + 0.09f, 0), new Vector3(W + 0.5f, 0.18f, D + 0.5f)); mb.Box(Plaster, new Vector3(0, y1 - 0.28f, hd + 0.04f), new Vector3(W, 0.56f, 0.1f));
            int bays = Mathf.Max(2, Mathf.RoundToInt(W / 3.2f)); float bw = W / bays; int open = rnd.Next(bays);
            for (int i = 0; i <= bays; i++) mb.Box(Plaster, new Vector3(-hw + i * bw, y0 + wallH / 2, hd - 0.05f), new Vector3(0.3f, wallH, 0.3f));
            for (int i = 0; i < bays; i++)
            {
                float xc = -hw + (i + 0.5f) * bw, sh = i == open ? 0.9f : 2.64f;
                mb.Box(Iron, new Vector3(xc, y1 - 0.56f - sh / 2, hd - 0.06f), new Vector3(bw - 0.3f, sh, 0.05f));
                if (i == open) mb.Box(Glass, new Vector3(xc, y0 + 0.9f, hd - 1.6f), new Vector3(bw - 0.3f, 1.8f, 0.05f));
            }
            float ya = y1 - 0.62f, za = hd + 2.1f; Vector3 a = new(hw + 0.2f, ya - 0.5f, za), b = new(-hw - 0.2f, ya - 0.5f, za), c = new(-hw - 0.2f, ya, hd), d = new(hw + 0.2f, ya, hd), dn = Vector3.down * 0.03f;
            mb.Quad(Iron, a, b, c, d); mb.Quad(Iron, b + dn, a + dn, d + dn, c + dn);
            for (int i = 0; i <= bays; i++) mb.Box(Iron, new Vector3(-hw + i * bw, (y0 + ya - 0.5f) / 2 - 0.3f, za - 0.12f), new Vector3(0.07f, ya - 0.5f - y0 + 0.6f, 0.07f));
        }
    }
}
