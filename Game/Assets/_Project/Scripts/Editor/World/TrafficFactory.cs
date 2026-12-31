using System.Collections.Generic;
using System.Linq;
using Idukki.People;
using Idukki.Vehicles;
using Idukki.World;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The vehicles other people drive: the same jeep and auto as the player's, in other colours, each with somebody at the controls, and the
    /// roads as they see them. As here, most of what one meets is autos and jeeps.
    /// </summary>
    public static class TrafficFactory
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

        private static readonly string[] sourceArray = new[] { "Man_Police", "Woman_Police" };

        public static void Create(WorldPlan plan, string gen)
        {
            if (!AssetDatabase.IsValidFolder(gen + "/Traffic"))
            {
                AssetDatabase.CreateFolder(gen, "Traffic");
            }

            BuildGraph(plan, gen);
            var jeep = AssetDatabase.LoadAssetAtPath<GameObject>(gen + "/Vehicles/PF_Vehicle_Jeep_A.prefab");
            var auto = AssetDatabase.LoadAssetAtPath<GameObject>(gen + "/Vehicles/PF_Vehicle_Auto_A.prefab");
            var made = new List<GameObject>();
            // (vehicle, who drives, cruising speed, paint or null for its own)
            GameObject red = BusFactory.Create(
                    gen,
                    "Red",
                    new Color(0.42f, 0.03f, 0.05f),
                    new Color(0.90f, 0.84f, 0.66f),
                    new Color(0.92f, 0.58f, 0.08f),
                    "Kunnimanikkavu"
                ),
                blue = BusFactory.Create(
                    gen,
                    "Blue",
                    new Color(0.05f, 0.20f, 0.42f),
                    new Color(0.92f, 0.92f, 0.90f),
                    new Color(0.93f, 0.76f, 0.10f),
                    "Elathottam"
                ),
                white = BusFactory.Create(
                    gen,
                    "White",
                    new Color(0.86f, 0.85f, 0.80f),
                    new Color(0.06f, 0.32f, 0.20f),
                    new Color(0.80f, 0.16f, 0.08f),
                    "Vadakkumala"
                );
            int plate = 1;
            foreach (
                (string name, GameObject vehicle, string who, float kmh, Color? paint) in new[]
                {
                    ("Auto_1", auto, "D", 31f, (Color?)null),
                    ("Jeep_Green", jeep, "B", 38f, new Color(0.10f, 0.25f, 0.16f)),
                    ("Auto_2", auto, "A", 28f, null),
                    ("Bus_Red", red, "Man_Mundu", 30f, null),
                    ("Jeep_Maroon", jeep, "C", 34f, new Color(0.36f, 0.05f, 0.06f)),
                    ("Auto_3", auto, "E", 33f, null),
                    ("Jeep_White", jeep, "D", 41f, new Color(0.86f, 0.86f, 0.83f)),
                    ("Bus_Blue", blue, "B", 31f, null),
                    ("Bus_White", white, "C", 29f, null),
                    ("Jeep_Blue", jeep, "A", 36f, new Color(0.10f, 0.24f, 0.44f)),
                    ("Police", jeep, "Man_Police", 40f, new Color(0.80f, 0.80f, 0.78f)),
                }
            )
            {
                var car = (GameObject)PrefabUtility.InstantiatePrefab(vehicle);
                car.name = "PF_Traffic_" + name;
                bool isJeep = vehicle == jeep;
                bool isBus = name.StartsWith("Bus", StringComparison.Ordinal);
                if (isJeep)
                {
                    plate++;
                    foreach (MeshRenderer part in car.GetComponentsInChildren<MeshRenderer>())
                    {
                        if (part.name.StartsWith("Plate", StringComparison.Ordinal))
                        {
                            part.sharedMaterial = VehicleFactory.PlateNumber(plate, part.name == "PlateBack");
                        }
                    }
                } // 1 is the player's own
                // one for the whole car: made anew for every part it wrote over itself, and the parts painted before lost theirs and stood there in pink
                Material dyed = null;
                if (paint.HasValue)
                {
                    foreach (MeshRenderer part in car.GetComponentsInChildren<MeshRenderer>())
                    {
                        Material[] slots = part.sharedMaterials;
                        bool any = false;
                        for (int i = 0; i < slots.Length; i++)
                        {
                            if (slots[i] && slots[i].name == "M_Jeep_Paint")
                            {
                                if (!dyed)
                                {
                                    dyed = new Material(slots[i]) { name = "M_Traffic_" + name };
                                    dyed.SetColor("_BaseColor", paint.Value);
                                    AssetDatabase.CreateAsset(dyed, $"{gen}/Traffic/{dyed.name}.mat");
                                }
                                slots[i] = dyed;
                                any = true;
                            }
                        }

                        if (any)
                        {
                            part.sharedMaterials = slots;
                        }
                    }
                }

                var person = AssetDatabase.LoadAssetAtPath<GameObject>($"{gen}/Characters/PF_Person_{who}.prefab");
                var driver = (GameObject)Object.Instantiate(person);
                driver.name = "Driver";
                foreach (
                    System.Type extra in new[]
                    {
                        typeof(VillageMundu),
                        typeof(Person),
                        typeof(FootPlacement),
                        typeof(CapsuleCollider),
                        typeof(Rigidbody),
                    }
                )
                {
                    Component c = driver.GetComponent(extra);
                    if (c)
                    {
                        Object.DestroyImmediate(c);
                    }
                }
                driver.transform.SetParent(car.transform, false);
                driver.AddComponent<SeatedDriver>();
                driver.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullCompletely;
                car.GetComponent<VehicleInput>().enabled = false;
                car.AddComponent<TrafficDriver>()
                    .Configure(
                        driver,
                        person,
                        kmh,
                        isBus ? 4.35f
                            : isJeep ? 1.95f
                            : 1.35f,
                        isBus ? 1.22f
                            : isJeep ? 0.86f
                            : 0.65f
                    );
                if (isBus)
                {
                    car.GetComponent<TrafficDriver>().MakeBus();
                    BusFactory.Fill(car.transform, gen, 6, name.Length);
                }
                if (name == "Police")
                {
                    Beacon(car.transform, gen);
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(car, $"{gen}/Traffic/{car.name}.prefab");
                Object.DestroyImmediate(car);
                if (name != "Police")
                {
                    made.Add(saved);
                    continue;
                }
                // The police are built and tested, and switched on only where Features.Police says so.
                Law law = new GameObject("Law").AddComponent<Law>();
                law.Configure(
                    saved,
                    sourceArray.Select(k => AssetDatabase.LoadAssetAtPath<GameObject>($"{gen}/Characters/PF_Person_{k}.prefab")).ToArray()
                );
                law.enabled = Idukki.Rules.Features.Police;
            }
            new GameObject("Traffic").AddComponent<Traffic>().Configure(made.ToArray());
            GameObject P(string who) => AssetDatabase.LoadAssetAtPath<GameObject>($"{gen}/Characters/PF_Person_{who}.prefab");
            GameObject[] walkers = Walkers.Select(P).Where(g => g).ToArray();
            if (walkers.Length < 8)
            {
                Debug.LogWarning($"IDUKKI_WARN only {walkers.Length} kinds of passers-by");
            }

            Material Cloth(string name, Color c)
            {
                Material m = Art.MaterialLibrary.Plain("M_Umbrella_" + name, c, 0.35f);
                return m;
            }
            new GameObject("Passers-by")
                .AddComponent<Passersby>()
                .Configure(
                    walkers,
                    new[]
                    {
                        Cloth("Black", new Color(0.03f, 0.03f, 0.035f)),
                        Cloth("Black", new Color(0.03f, 0.03f, 0.035f)),
                        Cloth("Navy", new Color(0.05f, 0.08f, 0.20f)),
                        Cloth("Maroon", new Color(0.28f, 0.04f, 0.07f)),
                        Cloth("Green", new Color(0.05f, 0.20f, 0.12f)),
                    }
                );
        }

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
                m.EnableKeyword("_EMISSION");
                m.SetFloat("_Smoothness", 0.8f);
                AssetDatabase.CreateAsset(m, $"{gen}/Traffic/{m.name}.mat");
                part.GetComponent<MeshRenderer>().sharedMaterial = m;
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

            string path = gen + "/Traffic/Roads.bytes";
            System.IO.File.WriteAllBytes(path, RoadGraph.Pack(points.ToArray(), half.ToArray(), road.ToArray(), links.ToArray()));
            AssetDatabase.ImportAsset(path);
            new GameObject("Road Graph").AddComponent<RoadGraph>().Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(path));
            Debug.Log($"IDUKKI_TRAFFIC {points.Count} road points, {links.Count / 2} links");
        }
    }
}
