using System.Collections.Generic;
using Idukki.Editor.Art;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Boulders: eight shapes made from a sphere, pushed in and out by noise and cut by a few flat breaks as weathered gneiss is, in two levels of detail. They lie in the rapids of
    /// rivers, in steep streams and along the off-road track, and are gathered into one mesh for each 64 metres.
    /// </summary>
    public static class Boulders
    {
        const int Kinds = 8; const float Patch = 64f; static Mesh[] _fine, _coarse, _pebble; const float Small = 0.32f;          // a stone smaller than this has a simple shape, is not seen from afar and is driven over as part of the ground

        public readonly struct Boulder { public readonly Vector3 At; public readonly Vector3 Size; public readonly Quaternion Turn; public readonly int Kind; public Boulder(Vector3 at, Vector3 size, Quaternion turn, int kind) { At = at; Size = size; Turn = turn; Kind = kind; } }

        static void Shapes() { if (_fine != null && _fine[0]) return; _fine = new Mesh[Kinds]; _coarse = new Mesh[Kinds]; _pebble = new Mesh[Kinds]; for (int k = 0; k < Kinds; k++) { _fine[k] = Stone(k, 9); _coarse[k] = Stone(k, 4); _pebble[k] = Stone(k, 3); } }

        static Mesh Stone(int seed, int n)
        {
            var rnd = new System.Random(seed * 977 + 5); var cut = new Vector4[7]; for (int i = 0; i < cut.Length; i++) { Vector3 d = new Vector3((float)rnd.NextDouble() - 0.5f, ((float)rnd.NextDouble() - 0.4f) * 0.9f, (float)rnd.NextDouble() - 0.5f).normalized; cut[i] = new Vector4(d.x, d.y, d.z, 0.62f + 0.28f * (float)rnd.NextDouble()); }
            float o = (float)rnd.NextDouble() * 50f; var v = new List<Vector3>(); var t = new List<int>(); Vector3[] face = { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };
            foreach (Vector3 up in face)            // a cube blown up to a sphere: even triangles, no poles
            {
                var x = new Vector3(up.y, up.z, up.x); Vector3 z = Vector3.Cross(up, x); int at = v.Count;
                for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++)
                {
                    Vector3 p = (up + (i * 2f / n - 1f) * x + (j * 2f / n - 1f) * z).normalized; float r = 1f + 0.24f * (Mathf.PerlinNoise(p.x * 1.3f + o, p.y * 1.3f + p.z * 1.1f + o) - 0.5f) * 2f + 0.07f * (Mathf.PerlinNoise(p.x * 4f + o, p.z * 4f + p.y * 3f + o) - 0.5f) * 2f; p *= r;
                    foreach (Vector4 c in cut) { float over = Vector3.Dot(p, c) - c.w; if (over > 0f) p -= (Vector3)c * (over * 0.88f); } v.Add(p * 0.5f); if (i < n && j < n) { int a = at + j * (n + 1) + i; t.AddRange(new[] { a, a + 1, a + n + 1, a + 1, a + n + 2, a + n + 1 }); }
                }
            }
            for (int i = 0; i < t.Count; i += 3) { Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); Vector3[] nrm = m.normals; var same = new Dictionary<Vector3Int, Vector3>(); Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 2000f); for (int i = 0; i < nrm.Length; i++) { same.TryGetValue(Key(v[i]), out Vector3 s); same[Key(v[i])] = s + nrm[i]; } for (int i = 0; i < nrm.Length; i++) nrm[i] = same[Key(v[i])].normalized; m.normals = nrm; return m;          // no seams between the six faces
        }

        /// <summary>One at a place: sunk a third into the ground.</summary>
        public static Boulder On(WorldBuild build, Vector2 p, float size, System.Random rnd) { float R() => (float)rnd.NextDouble(); var s = new Vector3(size * (0.8f + 0.5f * R()), size * (0.55f + 0.35f * R()), size * (0.8f + 0.5f * R())); return new Boulder(new Vector3(p.x, build.Ground.Sample(p) + s.y * (0.05f + 0.22f * R()), p.y), s, Quaternion.Euler((R() - 0.5f) * 30f, R() * 360f, (R() - 0.5f) * 30f), rnd.Next(Kinds)); }

        /// <summary>In the rapids and along the banks of the rivers, and in streams that fall steeply. None on a road or under a bridge's deck.</summary>
        public static List<Boulder> InTheWater(WorldBuild build)
        {
            var all = new List<Boulder>();
            foreach (Run w in build.Waters)
            {
                bool river = w.Way.cls == "river"; for (int i = 4; i + 4 < w.Count; i++)
                {
                    float half = WorldBuild.BedHalf(w, i); if (half <= 0f || !build.Owns(w.P[i])) continue; Vector2 world = w.P[i] + build.Shift; var rnd = new System.Random(unchecked(Mathf.RoundToInt(world.x) * 92821 ^ Mathf.RoundToInt(world.y) * 68917)); float fall = (w.H[i - 4] - w.H[i + 4]) / 16f, many = river ? 0.18f + 5.0f * Mathf.Clamp01(fall * 9f) : Mathf.Clamp01((fall - 0.05f) * 6f) * 1.3f; Vector2 along = (w.P[i + 1] - w.P[i - 1]).normalized, side = new Vector2(-along.y, along.x);
                    for (float k = (float)rnd.NextDouble(); k < many; k++)
                    {
                        float u = ((float)rnd.NextDouble() * 2f - 1f); u = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 0.7f); Vector2 p = w.P[i] + side * (u * (half + WorldBuild.BankReach(w) * 0.55f)) + along * ((float)rnd.NextDouble() - 0.5f) * 3f; float size = river ? 0.5f + 2.4f * Mathf.Pow((float)rnd.NextDouble(), 2.2f) : 0.25f + 0.9f * Mathf.Pow((float)rnd.NextDouble(), 2f);
                        if (build.RoadNear.Distance(p) < 7f + size || build.HouseNear.Distance(p) < 8f) continue; if (river && Mathf.Abs(u) < 0.75f) size = Mathf.Max(size, 1.1f); all.Add(On(build, p, size, rnd));
                    }
                }
            }
            return all;
        }

        public static void Create(WorldBuild build, List<Boulder> stones, string name)
        {
            if (stones.Count == 0) return; Debug.Log($"IDUKKI_BOULDERS {name} {build.SceneName}: {stones.Count}"); Shapes(); Material rock = MaterialLibrary.Pbr("M_Boulder", "RockFace", 1.7f, new Color(0.60f, 0.57f, 0.52f)); Transform root = new GameObject(name).transform; var patches = new Dictionary<(int, int), List<Boulder>>();
            foreach (Boulder b in stones) { var k = (Mathf.FloorToInt(b.At.x / Patch), Mathf.FloorToInt(b.At.z / Patch)); if (!patches.TryGetValue(k, out var l)) patches[k] = l = new List<Boulder>(); l.Add(b); }
            foreach (var patch in patches.Values)
            {
                Vector3 middle = Vector3.zero; foreach (Boulder b in patch) middle += b.At / patch.Count; var go = new GameObject("Boulders") { isStatic = true }; go.transform.SetParent(root, false); go.transform.position = middle; var levels = new List<LOD>(); Mesh solid = null;
                foreach ((Mesh[] from, float until) in new[] { (_fine, 0.22f), (_coarse, 0.035f) })
                {
                    var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
                    foreach (Boulder b in patch)
                    {
                        bool little = Mathf.Max(b.Size.x, b.Size.z) < Small; if (little && levels.Count > 0) continue; Mesh m = little ? _pebble[b.Kind] : from[b.Kind]; int o = v.Count; Vector3[] mv = m.vertices, mn = m.normals; Matrix4x4 at = Matrix4x4.TRS(b.At - middle, b.Turn, b.Size), turn = at.inverse.transpose; for (int i = 0; i < mv.Length; i++) { Vector3 p = at.MultiplyPoint3x4(mv[i]), q = turn.MultiplyVector(mn[i]).normalized, l = Vector3.Scale(mv[i], b.Size); v.Add(p); n.Add(q); Vector3 a = new Vector3(Mathf.Abs(mn[i].x), Mathf.Abs(mn[i].y), Mathf.Abs(mn[i].z)); uv.Add(a.y > a.x && a.y > a.z ? new Vector2(l.x, l.z) : a.x > a.z ? new Vector2(l.z, l.y) : new Vector2(l.x, l.y)); }
                        foreach (int i in m.triangles) t.Add(o + i);
                    }
                    if (v.Count == 0) continue; var mesh = new Mesh { indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); build.Meshes.Add(mesh, name); solid = mesh;
                    var level = new GameObject("LOD" + levels.Count) { isStatic = true }; level.transform.SetParent(go.transform, false); level.AddComponent<MeshFilter>().sharedMesh = mesh; var draw = level.AddComponent<MeshRenderer>(); draw.sharedMaterial = rock; draw.shadowCastingMode = levels.Count == 0 ? ShadowCastingMode.On : ShadowCastingMode.Off; levels.Add(new LOD(until, new Renderer[] { draw }));
                }
                var group = go.AddComponent<LODGroup>(); group.SetLODs(levels.ToArray()); group.RecalculateBounds(); if (levels.Count > 1) go.AddComponent<MeshCollider>().sharedMesh = solid;
            }
        }
    }
}
