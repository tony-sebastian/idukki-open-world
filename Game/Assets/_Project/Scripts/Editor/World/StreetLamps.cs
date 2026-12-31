using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Idukki.Editor.World
{
    /// <summary>Street lamps: a concrete pole, an arm over the road and a flat lamp at its end, along the main road through every village and town and one at
    /// each larger junction near it. World/NightLights makes them burn.</summary>
    public static class StreetLamps
    {
        const float High = 6.4f;
        const float Out = 1.05f;
        const float Arm = 1.5f;
        const float Apart = 32f;
        const float VillageReach = 150f;

        /// <summary>The glass of the lamps, one material for all.</summary>
        public static Material Glass() => MaterialLibrary.Plain("M_Street_Lamp", new Color(0.80f, 0.80f, 0.76f), 0.6f, 0f, Color.black);

        public static void Create(WorldBuild build)
        {
            var places = new List<(Vector3 foot, Vector3 towards)>();
            Physics.SyncTransforms();
            foreach (var village in build.Plan.Villages)
            {
                Vector2 middle = build.Local(village.at);
                float reach = Mathf.Min(village.reach, VillageReach);
                foreach (Run road in build.Roads)
                {
                    if (!WorldBuild.Paved(road) || road.Way.width < 4.4f)
                    {
                        continue;
                    }

                    int at = -1;
                    float near = reach;
                    for (int i = 2; i < road.Count - 2; i++)
                    {
                        float d = Vector2.Distance(road.P[i], middle);
                        if (d < near && road.Inside[i])
                        {
                            near = d;
                            at = i;
                        }
                    }
                    if (at < 0)
                    {
                        continue;
                    }

                    int n = 0;
                    for (float s = -reach; s <= reach; s += Apart, n++)
                    {
                        foreach (float shift in new[] { 0f, 4f, -4f, 8f })
                        {
                            if (
                                Try(build, road, at, s + shift, n % 2 == 0 ? 1 : -1, middle, reach, places)
                                || Try(build, road, at, s + shift, n % 2 == 0 ? -1 : 1, middle, reach, places)
                            )
                            {
                                break;
                            }
                        }
                    }
                }
            }
            if (places.Count == 0)
            {
                return;
            }

            Mesh mesh = Shape();
            build.Meshes.Add(mesh, "Street Lamp");
            Material[] look =
            {
                MaterialLibrary.Pbr("M_Concrete_Worn", "WornConcrete", 2.5f, new Color(0.80f, 0.79f, 0.76f)),
                MaterialLibrary.Plain("M_Street_Lamp_Arm", new Color(0.36f, 0.37f, 0.38f), 0.4f, 0.6f),
                Glass(),
            };
            Transform root = new GameObject("Street Lamps").transform;
            foreach ((Vector3 foot, Vector3 towards) in places)
            {
                var go = new GameObject("Street Lamp");
                go.transform.SetParent(root, false);
                go.transform.SetPositionAndRotation(foot, Quaternion.LookRotation(towards));
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var draw = go.AddComponent<MeshRenderer>();
                draw.sharedMaterials = look;
                draw.shadowCastingMode = ShadowCastingMode.On;
                var c = go.AddComponent<CapsuleCollider>();
                c.center = Vector3.up * High * 0.5f;
                c.height = High;
                c.radius = 0.13f;
                go.AddComponent<StreetLamp>().Configure(new Vector3(0f, High - 0.02f, Arm + 0.1f));
                var lod = go.AddComponent<LODGroup>();
                lod.SetLODs(new[] { new LOD(0.012f, new Renderer[] { draw }) });
                lod.RecalculateBounds();
            }
            Debug.Log($"IDUKKI_LAMPS {build.SceneName}: {places.Count} street lamps");
        }

        static bool Try(
            WorldBuild build,
            Run road,
            int at,
            float along,
            int side,
            Vector2 middle,
            float reach,
            List<(Vector3 foot, Vector3 towards)> places
        )
        {
            if (!FestivalGround.Along(road, at, along, out Vector2 p, out float h, out Vector2 way) || Vector2.Distance(p, middle) > reach)
            {
                return false;
            }

            if (along < 0f)
            {
                way = -way;
            }

            Vector2 o = new Vector2(way.y, -way.x) * side;
            Vector2 q = p + o * (road.Way.width * 0.5f + Out);
            if (!build.Owns(q) || places.Any(k => (new Vector2(k.foot.x, k.foot.z) - q).sqrMagnitude < 23f * 23f))
            {
                return false;
            }

            if (
                !FestivalGround.Floor(q, h, out Vector3 foot)
                || Mathf.Abs(foot.y - h) > 0.6f
                || !FestivalGround.Clear(foot, 0.25f, High - 0.2f)
                || Roadside.Beside(build, build.Roads.IndexOf(road), q, 0.5f)
                || build.WaterNear.Distance(q) < 6f
                || build.SignNear.Distance(q) < 2f
                || InAGateway(build, q)
            )
            {
                return false;
            }

            places.Add((new Vector3(q.x, foot.y, q.y), new Vector3(-o.x, 0f, -o.y)));
            return true;
        }

        /// <summary>Whether a place is before the gateway of a house with a yard, where a vehicle comes out. (One stood in the middle of his own: PROBLEMS
        /// P-0050.)</summary>
        static bool InAGateway(WorldBuild build, Vector2 q)
        {
            foreach (BuildingFactory.Site site in build.Sites)
            {
                if (!site.Home.HasValue)
                {
                    continue;
                }

                Vector3 at = Quaternion.Euler(0f, -site.Yaw, 0f) * new Vector3(q.x - site.P.x, 0f, q.y - site.P.y);
                if (Mathf.Abs(at.x) < HomeFactory.HalfWidth - 0.5f && at.z > HomeFactory.Gate - 1f && at.z < HomeFactory.Gate + 8f)
                {
                    return true;
                }
            }

            return false;
        }

        static Mesh Shape()
        {
            var v = new List<Vector3>();
            var uv = new List<Vector2>();
            var t = new[] { new List<int>(), new List<int>(), new List<int>() };
            void Quad(int m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 out_)
            {
                int o = v.Count;
                v.AddRange(new[] { a, b, c, d });
                float w = Vector3.Distance(a, d);
                float h = Vector3.Distance(a, b);
                uv.AddRange(new[] { Vector2.zero, new Vector2(0f, h), new Vector2(w, h), new Vector2(w, 0f) });
                t[m]
                    .AddRange(
                        Vector3.Dot(Vector3.Cross(b - a, c - a), out_) > 0f
                            ? new[] { o, o + 1, o + 2, o, o + 2, o + 3 }
                            : new[] { o, o + 2, o + 1, o, o + 3, o + 2 }
                    );
            }
            void Tube(int m, Vector3 a, Vector3 b, float ra, float rb, int sides)
            {
                Vector3 d = (b - a).normalized;
                Vector3 x = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 y = Vector3.Cross(d, x);
                for (int i = 0; i < sides; i++)
                {
                    float p = 2f * Mathf.PI * i / sides;
                    float q = 2f * Mathf.PI * (i + 1) / sides;
                    Vector3 u = x * Mathf.Cos(p) + y * Mathf.Sin(p);
                    Vector3 w = x * Mathf.Cos(q) + y * Mathf.Sin(q);
                    Quad(m, a + u * ra, b + u * rb, b + w * rb, a + w * ra, u + w);
                }
            }
            Tube(0, Vector3.down * 0.7f, Vector3.up * (High + 0.35f), 0.125f, 0.080f, 8);
            Quad(
                0,
                new Vector3(-.057f, High + .35f, -.057f),
                new Vector3(-.057f, High + .35f, .057f),
                new Vector3(.057f, High + .35f, .057f),
                new Vector3(.057f, High + .35f, -.057f),
                Vector3.up
            );
            Tube(1, new Vector3(0f, High - 0.35f, 0.05f), new Vector3(0f, High + 0.02f, Arm * 0.75f), 0.022f, 0.022f, 6);
            Tube(1, new Vector3(0f, High + 0.02f, Arm * 0.75f), new Vector3(0f, High + 0.05f, Arm), 0.022f, 0.022f, 6);
            // The lamp: a flat housing with its glass underneath.
            Vector3 lo = new Vector3(-0.12f, High, Arm - 0.18f),
                hi = new Vector3(0.12f, High + 0.07f, Arm + 0.38f);
            Vector3 P(int x, int y, int z) => new Vector3(x == 0 ? lo.x : hi.x, y == 0 ? lo.y : hi.y, z == 0 ? lo.z : hi.z);
            Quad(1, P(0, 1, 0), P(0, 1, 1), P(1, 1, 1), P(1, 1, 0), Vector3.up);
            Quad(1, P(0, 0, 0), P(0, 1, 0), P(1, 1, 0), P(1, 0, 0), Vector3.back);
            Quad(1, P(0, 0, 1), P(0, 1, 1), P(1, 1, 1), P(1, 0, 1), Vector3.forward);
            Quad(1, P(0, 0, 0), P(0, 1, 0), P(0, 1, 1), P(0, 0, 1), Vector3.left);
            Quad(1, P(1, 0, 0), P(1, 1, 0), P(1, 1, 1), P(1, 0, 1), Vector3.right);
            Quad(1, P(0, 0, 0), P(0, 0, 1), P(1, 0, 1), P(1, 0, 0), Vector3.down);
            float y = High - 0.012f;
            Quad(
                2,
                new Vector3(-0.10f, y, Arm - 0.13f),
                new Vector3(-0.10f, y, Arm + 0.35f),
                new Vector3(0.10f, y, Arm + 0.35f),
                new Vector3(0.10f, y, Arm - 0.13f),
                Vector3.down
            );
            var m_ = new Mesh();
            m_.SetVertices(v);
            m_.SetUVs(0, uv);
            m_.subMeshCount = 3;
            for (int i = 0; i < 3; i++)
            {
                m_.SetTriangles(t[i], i);
            }

            m_.RecalculateNormals();
            m_.RecalculateTangents();
            m_.RecalculateBounds();
            return m_;
        }
    }
}
