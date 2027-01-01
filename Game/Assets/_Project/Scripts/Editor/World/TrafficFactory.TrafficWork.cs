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
    public static partial class TrafficFactory
    {
        sealed class TrafficWork
        {
            readonly WorldPlan _plan;
            readonly string _gen;
            List<GameObject> _made;

            public TrafficWork(WorldPlan plan, string gen)
            {
                _plan = plan;
                _gen = gen;
            }

            public void Run()
            {
                MakeCars();
                SendThemOut();
            }

            void MakeCars()
            {
                if (!AssetDatabase.IsValidFolder(_gen + "/Traffic"))
                {
                    AssetDatabase.CreateFolder(_gen, "Traffic");
                }

                BuildGraph(_plan, _gen);
                var jeep = AssetDatabase.LoadAssetAtPath<GameObject>(_gen + "/Vehicles/PF_Vehicle_Jeep_A.prefab");
                var auto = AssetDatabase.LoadAssetAtPath<GameObject>(_gen + "/Vehicles/PF_Vehicle_Auto_A.prefab");
                _made = new List<GameObject>();
                // (vehicle, who drives, cruising speed, paint or null for its own)
                GameObject red = BusFactory.Create(
                    _gen,
                    "Red",
                    new Color(0.42f, 0.03f, 0.05f),
                    new Color(0.90f, 0.84f, 0.66f),
                    new Color(0.92f, 0.58f, 0.08f),
                    "Kunnimanikkavu"
                );
                GameObject blue = BusFactory.Create(
                    _gen,
                    "Blue",
                    new Color(0.05f, 0.20f, 0.42f),
                    new Color(0.92f, 0.92f, 0.90f),
                    new Color(0.93f, 0.76f, 0.10f),
                    "Elathottam"
                );
                GameObject white = BusFactory.Create(
                    _gen,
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
                    MakeCar(vehicle, name, jeep, ref plate, paint, who, kmh);
                }
            }

            void MakeCar(GameObject vehicle, string name, GameObject jeep, ref int plate, Color? paint, string who, float kmh)
            {
                var car = (GameObject)PrefabUtility.InstantiatePrefab(vehicle);
                car.name = "PF_Traffic_" + name;
                bool isJeep = vehicle == jeep;
                bool isBus = name.StartsWith("Bus", StringComparison.Ordinal);
                plate = GivePlates(plate, car, isJeep); // 1 is the player's own
                // one for the whole car: made anew for every part it wrote over itself, and the parts painted before lost theirs and stood there in pink
                Material dyed = null;
                dyed = Paint(name, paint, car, dyed);
                if (isJeep)
                {
                    VehicleShadow.Give(car, _gen); // the player's own keeps the shadow of every part: he walks round it
                }

                GameObject person,
                    driver;
                SeatDriver(who, car, out person, out driver);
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
                    BusFactory.Fill(car.transform, _gen, 6, name.Length);
                }
                if (name == "Police")
                {
                    Beacon(car.transform, _gen);
                }

                GameObject saved = PrefabUtility.SaveAsPrefabAsset(car, $"{_gen}/Traffic/{car.name}.prefab");
                Object.DestroyImmediate(car);
                if (name != "Police")
                {
                    _made.Add(saved);
                    return;
                }
                // The police are built and tested, and switched on only where Features.Police says so.
                Law law = new GameObject("Law").AddComponent<Law>();
                law.Configure(
                    saved,
                    sourceArray.Select(k => AssetDatabase.LoadAssetAtPath<GameObject>($"{_gen}/Characters/PF_Person_{k}.prefab")).ToArray()
                );
                law.enabled = Idukki.Rules.Features.Police;
            }

            static int GivePlates(int plate, GameObject car, bool isJeep)
            {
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
                }

                return plate;
            }

            void SeatDriver(string who, GameObject car, out GameObject person, out GameObject driver)
            {
                person = AssetDatabase.LoadAssetAtPath<GameObject>($"{_gen}/Characters/PF_Person_{who}.prefab");
                driver = (GameObject)Object.Instantiate(person);
                driver.name = "Driver";
                SimplerFarOff.Let(driver, SimplerFarOff.InAVehicle);
                SimplerFarOff.WithoutInnerwear(driver);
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
                foreach (Renderer part in driver.GetComponentsInChildren<Renderer>(true))
                {
                    part.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // he sits in the shade of the roof
                }

                driver.AddComponent<SeatedDriver>();
                driver.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullCompletely;
            }

            Material Paint(string name, Color? paint, GameObject car, Material dyed)
            {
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
                                    AssetDatabase.CreateAsset(dyed, $"{_gen}/Traffic/{dyed.name}.mat");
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

                return dyed;
            }

            void SendThemOut()
            {
                new GameObject("Traffic").AddComponent<Traffic>().Configure(_made.ToArray());
                GameObject[] walkers = Walkers.Select(P).Where(g => g).ToArray();
                if (walkers.Length < 8)
                {
                    Debug.LogWarning($"IDUKKI_WARN only {walkers.Length} kinds of passers-by");
                }
                new GameObject("Passers-by")
                    .AddComponent<Passersby>()
                    .Configure(
                        walkers,
                        (
                            new[]
                            {
                                Cloth("Black"),
                                Cloth("Black"),
                                Cloth("Black"),
                                Cloth("Navy"),
                                Cloth("Maroon"),
                                Cloth("Green"),
                                Cloth("Grey_Check"),
                                Cloth("Blue_Check"),
                                Cloth("Flowers"),
                            },
                            new[] { Cloth("Rainbow"), Cloth("Dots"), Cloth("Navy") }
                        ),
                        Art.MaterialLibrary.Plain("M_Umbrella_Steel", new Color(0.42f, 0.43f, 0.45f), 0.55f, 0.85f),
                        Art.MaterialLibrary.Plain("M_Umbrella_Handle", new Color(0.17f, 0.050f, 0.022f), 0.62f)
                    );
            }

            GameObject P(string who) => AssetDatabase.LoadAssetAtPath<GameObject>($"{_gen}/Characters/PF_Person_{who}.prefab");

            static Material Cloth(string name)
            {
                Material m = Art.MaterialLibrary.Plain("M_Umbrella_" + name, Color.white, 0.32f); // thin and taut, a little shiny
                m.SetTexture(
                    "_BaseMap",
                    Art.MaterialLibrary.Load<Texture2D>("Assets/_Project/Art/Props/Umbrella/T_Umbrella_" + name + ".png")
                );
                return Art.WornCloth.Creased(m, Vector2.one, 0.10f);
            }
        }
    }
}
