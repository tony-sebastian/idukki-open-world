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
    public static partial class StreetLamps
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
            ChoosePlaces(build, places);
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

        static void ChoosePlaces(WorldBuild build, List<(Vector3 foot, Vector3 towards)> places)
        {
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

        static Mesh Shape() => new LampShape().Run();
    }
}
