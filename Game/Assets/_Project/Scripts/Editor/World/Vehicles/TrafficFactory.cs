using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Planning;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The vehicles other people drive: the same jeep and auto as the player's, in other colours, each with somebody at the controls, and the
    /// roads as they see them. As here, most of what one meets is autos and jeeps.
    /// </summary>
    public static partial class TrafficFactory
    {
        // Those who walk the roads: as many women as men, a schoolchild now and then.
        static readonly string[] Walkers =
        {
            "Man_Mundu",
            "Woman_Saree",
            "Man_Young",
            "Woman_Churidar",
            "Man_Stout",
            "Woman_Young",
            "Man_Thin",
            "Woman_Stout",
            "Girl_School",
            "Boy_School",
            "Man_Old",
            "Woman_SetMundu",
            "Man_Mundu_B8F2D9",
            "Woman_Saree_8CBFFF",
            "Man_Young_99CCFF",
            "Woman_Churidar_9EF2CC",
        };

        static readonly string[] sourceArray = new[] { "Man_Police", "Woman_Police" };

        public static void Create(WorldPlan plan, string gen) => new TrafficWork(plan, gen).Run();

        // A blue and a red lamp on the roof that flash in turn (Vehicles/Beacon).
        static void Beacon(Transform car, string gen)
        {
            var root = new GameObject("Beacon");
            root.transform.SetParent(car, false);
            Bounds b = new Bounds();
            bool any = false;
            foreach (MeshRenderer r in car.GetComponentsInChildren<MeshRenderer>())
            {
                if (!any)
                {
                    b = r.bounds;
                    any = true;
                }
                else
                {
                    b.Encapsulate(r.bounds);
                }
            }
            root.transform.position = new Vector3(b.center.x, b.max.y + 0.05f, b.center.z + b.extents.z * 0.15f);
            var lamps = new List<Renderer>();
            for (int i = 0; i < 3; i++)
            {
                var part = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.DestroyImmediate(part.GetComponent<Collider>());
                part.transform.SetParent(root.transform, false);
                part.transform.localPosition = new Vector3((i - 1) * 0.30f, i == 1 ? -0.02f : 0.03f, 0f);
                part.transform.localScale = i == 1 ? new Vector3(0.95f, 0.05f, 0.16f) : new Vector3(0.28f, 0.11f, 0.14f);
                var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "M_Beacon_" + i };
                m.SetColor(
                    "_BaseColor",
                    i == 0 ? new Color(0.7f, 0.03f, 0.03f)
                        : i == 1 ? new Color(0.12f, 0.12f, 0.13f)
                        : new Color(0.03f, 0.08f, 0.75f)
                );
                MaterialLibrary.Shines(m, Color.black);
                m.SetFloat("_Smoothness", 0.8f);
                AssetDatabase.CreateAsset(m, $"{gen}/Traffic/{m.name}.mat");
                part.GetComponent<MeshRenderer>().sharedMaterial = m;
                part.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // the car's one shape casts it
                if (i != 1)
                {
                    lamps.Add(part.GetComponent<MeshRenderer>());
                }
            }
            root.AddComponent<Beacon>()
                .Configure(
                    lamps.ToArray(),
                    Art.MaterialLibrary.Load<AudioClip>("Assets/_Project/Audio/Vehicles/SFX_Siren_Wail.wav"),
                    Audio.AudioAssets.Group("SFX")
                );
        }

        // Every second point of every road, a point every four metres, and every point round a junction.
        static void BuildGraph(WorldPlan plan, string gen)
        {
            var points = new List<Vector3>();
            var half = new List<float>();
            var road = new List<int>();
            var links = new List<int>();
            var index = new Dictionary<(int, int), int>();
            var meets = new HashSet<(int, int)>();
            foreach (Junction j in plan.Junctions)
            {
                foreach ((int run, int idx) in j.Nodes)
                {
                    for (int k = -8; k <= 8; k++)
                    {
                        meets.Add((run, idx + k)); // closer together round a junction, where a driver turns
                    }
                }
            }

            for (int r = 0; r < plan.Roads.Count; r++)
            {
                Run run = plan.Roads[r];
                if (run.Way.width < 3f)
                {
                    continue;
                }

                for (int i = 0; i < run.Count; i++)
                {
                    if (i % 2 == 0 || i == run.Count - 1 || meets.Contains((r, i)))
                    {
                        index[(r, i)] = points.Count;
                        points.Add(plan.ToScene(run.P[i], run.H[i]));
                        half.Add(run.Way.width * 0.5f);
                        road.Add(r);
                    }
                }
            }
            LinkJunctions(plan, links, index);

            string path = gen + "/Traffic/Roads.bytes";
            System.IO.File.WriteAllBytes(path, RoadGraph.Pack(points.ToArray(), half.ToArray(), road.ToArray(), links.ToArray()));
            AssetDatabase.ImportAsset(path);
            new GameObject("Road Graph").AddComponent<RoadGraph>().Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(path));
            Debug.Log($"IDUKKI_TRAFFIC {points.Count} road points, {links.Count / 2} links");
        }

        static void LinkJunctions(WorldPlan plan, List<int> links, Dictionary<(int, int), int> index)
        {
            foreach (Junction junction in plan.Junctions)
            {
                for (int a = 0; a < junction.Nodes.Count; a++)
                {
                    for (int b = a + 1; b < junction.Nodes.Count; b++)
                    {
                        if (
                            index.TryGetValue(junction.Nodes[a], out int from)
                            && index.TryGetValue(junction.Nodes[b], out int to)
                            && from != to
                        )
                        {
                            links.Add(from);
                            links.Add(to);
                        }
                    }
                }
            }
        }
    }
}
