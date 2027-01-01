using System.Collections.Generic;
using System.IO;
using Idukki.People;
using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    public static partial class PeopleFactory
    {
        sealed partial class Population
        {
            readonly string _gen;
            readonly GameObject _human;
            readonly float _walkClipSpeed;
            readonly List<BuildingFactory.Site> _sites;
            Color32[] _cloth;
            int _size;
            List<GameObject> _prefabs;
            List<GameObject> _abroad;
            List<GameObject> _keepersOf;
            List<GameObject> _atHome;
            Transform _root;
            int _count;
            int _seed;
            int _keepers;

            public Population(string gen, GameObject human, float walkClipSpeed, List<BuildingFactory.Site> sites)
            {
                _gen = gen;
                _human = human;
                _walkClipSpeed = walkClipSpeed;
                _sites = sites;
            }

            public int Run()
            {
                DressTheFirst();
                ChooseFolk();
                PlaceDrivers();
                PlaceShopkeepers();
                PlaceSitters();
                return PlaceNeighbours();
            }

            void DressTheFirst()
            {
                // Shirt: ground colour and stripe colour (null keeps the model's own maroon stripe).
                var looks = new (string name, Color skin, Color? shirt, Color stripe, float height)[]
                {
                    ("A", Color.white, new Color(0.88f, 0.88f, 0.85f), new Color(0.55f, 0.65f, 0.85f), 1.00f),
                    ("B", new Color(0.86f, 0.80f, 0.76f), new Color(0.72f, 0.60f, 0.40f), new Color(0.70f, 0.58f, 0.38f), 1.03f),
                    ("C", new Color(1.00f, 0.95f, 0.90f), new Color(0.74f, 0.62f, 0.42f), new Color(0.72f, 0.60f, 0.40f), 0.97f),
                    ("D", new Color(0.80f, 0.74f, 0.70f), new Color(0.25f, 0.45f, 0.30f), new Color(0.72f, 0.82f, 0.72f), 1.01f),
                    ("E", new Color(0.92f, 0.86f, 0.80f), null, Color.black, 0.95f),
                };
                // The model's clothes are one picture: blue jeans and a dark striped shirt. The two are told apart by colour and each is
                // dyed, keeping the cloth's own light and shade (trousers) or its stripes (shirt), at half size: nobody inspects a passer-by's seams.
                var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                source.LoadImage(File.ReadAllBytes(Cast.Picture(Cast.Village, "Clothes", "Albedo")));
                _cloth = source.GetPixels32();
                _size = source.width;
                Object.DestroyImmediate(source);
                _prefabs = new List<GameObject>();
                foreach (var look in looks)
                {
                    DressOne(look);
                }
            }

            void DressOne((string name, Color skin, Color? shirt, Color stripe, float height) look)
            {
                var made = AssetDatabase.LoadAssetAtPath<GameObject>($"{_gen}/Characters/PF_Person_{look.name}.prefab");
                if (made)
                {
                    _prefabs.Add(made);
                    return;
                } // made for an earlier square
                var person = (GameObject)Object.Instantiate(_human);
                person.name = "PF_Person_" + look.name;
                person.transform.localScale = Vector3.one * look.height;
                SimplerFarOff.Let(person, SimplerFarOff.ForVillagers);
                RoomToWalk.Give(_gen, person);
                var dyedCloth = (Material)null;
                // also the parts not worn just now: the shirt is there twice
                foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                {
                    bool skin =
                        part.name.StartsWith("Body", StringComparison.Ordinal) || part.name.StartsWith("Legs", StringComparison.Ordinal);
                    bool clothes = part.name.StartsWith("Clothes", StringComparison.Ordinal);
                    if (!skin && !clothes)
                    {
                        continue;
                    }

                    if (clothes && dyedCloth)
                    {
                        part.sharedMaterial = dyedCloth;
                        continue;
                    }
                    var material = new Material(part.sharedMaterial)
                    {
                        name =
                            $"M_Person_{look.name}_{(skin ? part.name.StartsWith("Legs", StringComparison.Ordinal) ? "Legs" : "Skin" : "Clothes")}",
                    };
                    if (skin)
                    {
                        material.SetColor("_BaseColor", look.skin);
                    }
                    else
                    {
                        material.SetTexture("_BaseMap", Dyed(look.name, look.shirt, look.stripe));
                    }

                    AssetDatabase.CreateAsset(material, $"{_gen}/Characters/{material.name}.mat");
                    part.sharedMaterial = material;
                    if (clothes)
                    {
                        dyedCloth = material;
                    }
                }
                _prefabs.Add(Finish(person, _gen));
            }

            void ChooseFolk()
            {
                Color w = Color.white;
                _abroad = Folk(
                    ("Man_Mundu", w),
                    ("Woman_Saree", w),
                    ("Man_Young", w),
                    ("Woman_Churidar", w),
                    ("Man_Old", w),
                    ("Woman_Stout", w),
                    ("Man_Thin", w),
                    ("Woman_Young", w),
                    ("Man_Stout", w),
                    ("Woman_Saree", D(0.55f, 0.75f, 1f)),
                    ("Man_Mundu", D(0.72f, 0.95f, 0.85f)),
                    ("Woman_SetMundu", w),
                    ("Boy_School", w),
                    ("Woman_Churidar", D(0.62f, 0.95f, 0.80f)),
                    ("Girl_School", w),
                    ("Man_Young", D(0.60f, 0.80f, 1f))
                );
                _keepersOf = Folk(
                    ("Man_Mundu", w),
                    ("Woman_Churidar", w),
                    ("Man_Stout", w),
                    ("Woman_Stout", w),
                    ("Man_Young", D(0.60f, 0.80f, 1f)),
                    ("Woman_Saree", D(0.55f, 0.75f, 1f)),
                    ("Man_Mundu", D(0.72f, 0.95f, 0.85f))
                );
                _atHome = Folk(
                    ("Woman_Nightie", w),
                    ("Man_Lungi_Home", w),
                    ("Man_Old", w),
                    ("Woman_Nightie", D(1f, 0.70f, 0.60f)),
                    ("Woman_SetMundu", w),
                    ("Man_Lungi_Home", D(1f, 0.75f, 0.60f))
                );

                // nobody of them stands about: the law sends them (World/Law)
                Folk(("Man_Police", w), ("Woman_Police", w), ("Man_Drummer", w), ("Man_Drummer_Old", w));
            }

            void PlaceDrivers()
            {
                _root = new GameObject("People").transform;
                _count = 0;
                _seed = prefabsSeed++;
                Physics.SyncTransforms();
                GameObject stands = GameObject.Find("Auto Stands");
                if (stands)
                {
                    foreach (VehicleController auto in stands.GetComponentsInChildren<VehicleController>())
                    {
                        PlaceDriver(auto);
                    }
                }
            }

            const float BehindTheAutos = -1.45f; // metres from the middle of an auto: they stand with their left wheels at the edge of the tar

            void PlaceDriver(VehicleController auto)
            {
                bool first = auto.name.EndsWith(" 1", StringComparison.Ordinal);
                bool start = auto.name.Contains("start");
                if (!first && !start)
                {
                    return;
                }

                Transform t = auto.transform;
                string where = start ? "start" : auto.transform.parent.name;
                // The driver stands in front of his auto, off the carriageway, looking across the road for a fare.
                Place(
                    $"Auto driver ({where})",
                    Person.Role.AutoDriver,
                    _prefabs.GetRange(1, 2),
                    t.TransformPoint(new Vector3(-0.1f, -0.4f, 2.0f)),
                    t.eulerAngles.y + 90f,
                    false,
                    Vector3.zero
                );
                // Another driver has come over for a talk while they wait.
                if (first)
                {
                    Place(
                        $"Auto driver 2 ({where})",
                        Person.Role.AutoDriver,
                        _prefabs.GetRange(1, 2),
                        t.TransformPoint(new Vector3(-1.15f, -0.4f, 2.1f)),
                        t.eulerAngles.y + 90f,
                        false,
                        Vector3.zero
                    );
                    Transform a = _root.GetChild(_root.childCount - 2);
                    Transform b = _root.GetChild(_root.childCount - 1);
                    foreach (var (one, other) in new[] { (a, b), (b, a) })
                    {
                        Vector3 to = other.position - one.position;
                        to.y = 0f;
                        one.rotation = Quaternion.LookRotation(to);
                        one.GetComponent<Person>().SetHabit(Person.Habit.Chat);
                    }
                }
                // Someone walking past behind the stand and back, off the road: in front of it he walked in the lane, and every jeep of the police stood
                // before him where the road bends (P-0119).
                if (first)
                {
                    Place(
                        $"Walker ({where})",
                        Person.Role.Bystander,
                        _abroad,
                        t.TransformPoint(new Vector3(BehindTheAutos, -0.4f, 0.5f)),
                        t.eulerAngles.y + 180f,
                        true,
                        t.TransformPoint(new Vector3(BehindTheAutos, -0.4f, -15f))
                    );
                }
            }

            Texture2D Dyed(string name, Color? shirt, Color stripe) => Dye(_gen, _cloth, _size, name, shirt, stripe);

            // Everybody else: men in mundu and lungi, women in saree, churidar, nightie and set-mundu, schoolchildren. The cloth of some is dyed another
            // colour, so that two who meet are not twins.
            List<GameObject> Folk(params (string who, Color dye)[] list)
            {
                var made = new List<GameObject>();
                for (int i = 0; i < list.Length; i++)
                {
                    string look = list[i].dye == Color.white ? list[i].who : list[i].who + "_" + ColorUtility.ToHtmlStringRGB(list[i].dye);
                    var had = AssetDatabase.LoadAssetAtPath<GameObject>($"{_gen}/Characters/PF_Person_{look}.prefab");
                    made.Add(had ? had : Finish(Somebody(_gen, _human, list[i].who, look, list[i].dye), _gen));
                }
                return made;
            }

            static Color D(float r, float g, float b) => new Color(r, g, b);

            // Feet on whatever is really there: the road climbs away from the spot a position was worked out from.
            static Vector3 Grounded(Vector3 at)
            {
                float best = float.MinValue;
                foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 8f))
                {
                    if (
                        (hit.collider is TerrainCollider || hit.point.y < at.y + 1.4f)
                        && !hit.collider.attachedRigidbody
                        && !hit.collider.GetComponentInParent<Person>()
                    ) // under an awning, not on it
                    {
                        best = Mathf.Max(best, hit.point.y);
                    }
                }

                if (best > float.MinValue)
                {
                    at.y = best;
                }

                return at;
            }

            void Place(
                string name,
                Person.Role role,
                List<GameObject> from,
                Vector3 at,
                float yaw,
                bool walks,
                Vector3 beatEnd,
                float seenWithin = 150f
            )
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(from[(_count + _seed * 3) % from.Count]);
                go.name = name;
                go.transform.SetParent(_root, true);
                go.transform.SetPositionAndRotation(Grounded(at), Quaternion.Euler(0f, yaw, 0f));
                if (!walks)
                {
                    go.GetComponent<Person>()
                        .SetHabit(
                            role == Person.Role.Shopkeeper
                                ? Person.Habit.None
                                : (Person.Habit)(
                                    ((_count * 7 + _seed * 5) % 9) switch
                                    {
                                        0 or 5 => (int)Person.Habit.FoldArms,
                                        2 => (int)Person.Habit.Phone,
                                        _ => 0,
                                    }
                                )
                        );
                }

                go.GetComponent<Person>().Configure(role, _count, walks, beatEnd, _walkClipSpeed);
                go.GetComponent<Person>().SetSeenWithin(seenWithin);
                CharacterFactory.Pose(go, "Locomotion");
                _count++;
            }
        }
    }
}
