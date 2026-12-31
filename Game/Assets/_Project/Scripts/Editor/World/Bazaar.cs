using System.Collections.Generic;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Which shop is which. Every junction and village has its own order of trades, drawn from the place itself, so no two are alike: a tea shop, a bakery, a
    /// barber and a stationery shop are never far (one of the first two doors at any junction is a tea shop, and these four are always open), what else there
    /// is depends on whether it is a town or a hamlet, and each place has something it has more of.
    /// Where the map knows what a shop is, that is what stands there. The rooms are made by Tools/blender/make_shops.py; the boards by
    /// Tools/assets/make_shop_boards.py.
    /// </summary>
    public static class Bazaar
    {
        const string Dir = "Assets/_Project/Art/Buildings/Shops/";
        const int MostOpen = 60;
        const float NearJunction = 90f;
        const float OnTheMap = 16f;

        /// <summary>A trade: its place on the picture of boards is its number here.</summary>
        sealed class Trade
        {
            public string Name { get; set; }
            public string Room { get; set; }
            public string Sells { get; set; } = "";
            public string Said { get; set; } = "";
            public string Means { get; set; } = "";
            public int Price { get; set; }
            public float Heals { get; set; }
        }

        static Trade T(string name, string room, string sells = "", int price = 0, float heals = 0f, string said = "", string means = "") =>
            new Trade
            {
                Name = name,
                Room = room,
                Sells = sells,
                Price = price,
                Heals = heals,
                Said = said,
                Means = means,
            };

        static readonly Trade[] Trades =
        {
            T("Tea shop", "Tea", "Tea and parippuvada", 22, 25f, "Ithaa, nalla choodu chaya.", "Here, good hot tea."),
            T("Bakery", "Bakery", "Egg puffs", 25, 20f, "Ippo chuttathe ullu.", "Just out of the oven."),
            T("Provision store", "Provision", "Biscuits and a soda", 35, 15f, "Vere enthenkilum veno?", "Anything else?"),
            T("Stationery", "Stationery"),
            T("Barber shop", "Barber", "Haircut and shave", 120, 10f, "Kazhinju. Kannadi nokku.", "Done. Look in the mirror."),
            T("Textiles", "Textiles", "New clothes", 0, 0f, "Ithu nannayi cherum.", "This will suit you well."),
            T("Hotel and meals", "Meals", "Meals", 90, 60f, "Choru iniyum veno?", "Some more rice?"),
            T("Medicals", "Medicals", "First aid", 150, 100f, "Murivu nanayathe nokkanam.", "Keep the wound dry."),
            T(
                "Cardamom traders",
                "Sacks",
                "Cardamom, 100 g",
                280,
                5f,
                "Nalla pacha elakka. Manathu nokku.",
                "Good green cardamom. Smell it."
            ),
            T("Pepper and coffee", "Sacks", "Coffee powder, 250 g", 120, 5f, "Innu podichatha.", "Ground today."),
            T("Hardware", "Hardware"),
            T("Photo studio", "Counter"),
            T("Vegetables and fruits", "Vegetables", "Small bananas", 40, 20f, "Nadan pazhama.", "They are from here."),
            T("Fish stall", "Fish", "Dried fish", 80, 5f, "Unakka meen, nannayi varukkanam.", "Dried fish, fry it well."),
            T("Tailors", "Textiles"),
            T("Footwear", "Footwear"),
            T("Reading room", "Reading"),
            T("Cycle works", "Workshop"),
            T("Seeds and manure", "Sacks"),
            T("Jewellery", "Counter"),
            T("Cool bar", "CoolBar", "Lime juice", 25, 20f, "Uppo madhuramo?", "Salt or sweet?"),
            T("Auto works", "Workshop"),
            T("Vessels", "Vessels"),
            T("Fancy store", "Counter"),
            T("Thattukada", "Tea2", "Porotta and curry", 80, 55f, "Choodode kazhikku.", "Eat it while it is hot."),
            T("Rice and flour mill", "Sacks", "Rice, 1 kg", 55, 5f, "Ivide kuthiya ariya.", "Pounded here."),
            T("Books", "Stationery"),
            T("Electricals", "Counter"),
            T("Furniture", "Furniture"),
            T("Ayurveda", "Medicals"),
            T("Sweets and snacks", "Bakery", "Banana chips", 60, 15f, "Ippo varuthatha.", "Fried just now."),
            T("Mobile service", "Counter"),
        };
        static readonly int[] Always = { 0, 1, 4, 3 };
        static readonly int[] Often = { 2, 12, 6, 7, 20, 13, 10, 22, 15, 5, 31, 30 };
        static readonly int[] InTowns = { 19, 11, 23, 26, 27, 28, 21, 29, 14, 6, 5, 31 };
        static readonly int[] InVillages = { 8, 9, 18, 25, 16, 24, 17, 21 };
        static readonly int[] More = { 8, 9, 18, 13, 28, 22, 5, 25, 12, 30 };

        /// <summary>What a kind of place in OpenStreetMap sells. Only the kind is used, never the name of the business.</summary>
        static int Known(string kind) =>
            kind switch
            {
                "cafe" or "tea" or "coffee" => 0,
                "bakery" => 1,
                "grocery" or "GROCERY" or "convenience" or "supermarket" or "general" or "variety_store" => 2,
                "stationery" => 3,
                "hairdresser" or "beauty" => 4,
                "clothes" => 5,
                "restaurant" or "food_court" => 6,
                "pharmacy" or "medical_supply" => 7,
                "trade" => 8,
                "hardware" or "paint" or "doors" => 10,
                "photo" => 11,
                "greengrocer" => 12,
                "seafood" => 13,
                "tailor" => 14,
                "shoes" => 15,
                "library" => 16,
                "agrarian" => 18,
                "jewelry" => 19,
                "motorcycle_repair" or "car_repair" or "tyres" => 21,
                "houseware" => 22,
                "gift" or "toys" => 23,
                "fast_food" => 24,
                "books" => 26,
                "electronics" or "electrical" => 27,
                "furniture" or "bed" => 28,
                "mobile_phone" or "computer" => 31,
                _ => -1,
            };

        static Material _things;
        static Material _glass;

        public static void Begin()
        {
            _things = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            var mask = MaterialLibrary.Load<Texture2D>(Dir + "T_Shop_Things_Mask.png");
            _things.SetTexture("_BaseMap", MaterialLibrary.Load<Texture2D>(Dir + "T_Shop_Things_Albedo.png"));
            _things.SetTexture("_BumpMap", MaterialLibrary.Load<Texture2D>(Dir + "T_Shop_Things_Normal.png"));
            _things.EnableKeyword("_NORMALMAP");
            _things.SetTexture("_MetallicGlossMap", mask);
            _things.EnableKeyword("_METALLICSPECGLOSSMAP");
            _things.SetFloat("_Smoothness", 0.85f);
            _things.SetTexture("_OcclusionMap", mask);
            _things.EnableKeyword("_OCCLUSIONMAP");
            _things.SetTexture("_EmissionMap", _things.GetTexture("_BaseMap"));
            _things.SetColor("_EmissionColor", Color.black);
            _things.EnableKeyword("_EMISSION");
            _things.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            _things = MaterialLibrary.Save(_things, "M_Shop_Things");
            _glass = MaterialLibrary.Glass("M_Shop_Glass", new Color(0.80f, 0.90f, 0.92f, 0.10f));
        }

        public static Material Things => _things;

        public static int Units(float width) => Mathf.Clamp(Mathf.FloorToInt(width / 3.2f), 1, 4);

        /// <summary>Gives every shop of a square its trades, one for each door, and says which are open.</summary>
        public static void Assign(WorldBuild build)
        {
            var shops = Enumerable.Range(0, build.Sites.Count).Where(i => build.Sites[i].Shop).ToList();
            if (shops.Count == 0)
            {
                return;
            }

            int Seed(Vector2 at) => Mathf.RoundToInt(at.x) * 73856093 ^ Mathf.RoundToInt(at.y) * 19349663;
            (Vector2 at, float reach, string name) Village(Vector2 world) =>
                build.Plan.Villages.OrderBy(v => Vector2.Distance(v.at, world) / v.reach).First();
            // The junction a shop stands by, or the middle of its village.
            Vector2 Centre(Vector2 p)
            {
                Vector2 best = Village(p + build.Shift).at;
                float near = NearJunction;
                foreach (Junction j in build.Junctions)
                {
                    if (j.Nodes.Count > 0 && Vector2.Distance(j.P, p) is var d && d < near)
                    {
                        near = d;
                        best = j.P + build.Shift;
                    }
                }

                return new Vector2(Mathf.Round(best.x), Mathf.Round(best.y));
            }
            var known = new List<(Vector2 at, int trade)>();
            foreach (Place q in build.Plan.Region.places)
            {
                if (Known(q.kind) is var k && k >= 0)
                {
                    known.Add((build.Local(new Vector2(q.x, q.z)), k));
                }
            }

            foreach (var place in shops.GroupBy(i => Centre(build.Sites[i].P)).OrderBy(g => g.Key.x).ThenBy(g => g.Key.y))
            {
                var rnd = new System.Random(Seed(place.Key));
                var village = Village(place.Key);
                bool town = village.reach > 400f;
                int more = More[new System.Random(Seed(village.at)).Next(More.Length)];
                List<int> Shuffled(IEnumerable<int> of) => of.OrderBy(_ => rnd.Next()).ToList();
                List<int> Deal()
                {
                    List<int> first = Shuffled(Always);
                    List<int> rest = Shuffled(Often.Concat(town ? InTowns : InVillages).Distinct());
                    first.Remove(0);
                    first.InsertRange(rnd.Next(1, 3), rest.Take(2));
                    first.Insert(rnd.Next(2), 0);
                    rest = rest.Skip(2).ToList();
                    rest.Insert(rnd.Next(Mathf.Min(4, rest.Count)), more);
                    rest.Insert(rnd.Next(rest.Count), more);
                    return first.Concat(rest).ToList();
                }
                List<int> deck = Deal();
                int next = 0;
                int last = -1;
                foreach (int i in place.OrderBy(i => Vector2.Distance(build.Sites[i].P + build.Shift, place.Key)))
                {
                    BuildingFactory.Site s = build.Sites[i];
                    s.Trades = new int[Units(s.Width)];
                    for (int u = 0; u < s.Trades.Length; u++)
                    {
                        if (next >= deck.Count)
                        {
                            deck = Deal();
                            next = 0;
                        }
                        int t = deck[next++];
                        if (t == last && next < deck.Count)
                        {
                            (t, deck[next]) = (deck[next], t);
                        }

                        s.Trades[u] = last = t;
                    }
                    foreach (var (at, trade) in known)
                    {
                        if (Vector2.Distance(at, s.P) < OnTheMap && !s.Trades.Contains(trade))
                        {
                            s.Trades[0] = trade;
                            break;
                        }
                    }

                    build.Sites[i] = s;
                }
            }
            // Open: most of those near the middle. Every open shop has somebody in it, so there is a limit to how many there are in a square.
            int open = 0;
            foreach (
                int i in shops.OrderBy(i =>
                {
                    Vector2 w = build.Sites[i].P + build.Shift;
                    var v = Village(w);
                    return Vector2.Distance(v.at, w) / v.reach;
                })
            )
            {
                BuildingFactory.Site s = build.Sites[i];
                for (int u = 0; u < s.Trades.Length && open < MostOpen; u++)
                {
                    if (Always.Contains(s.Trades[u]) || new System.Random(s.Seed ^ (u * 7919)).Next(100) < 78)
                    {
                        s.Open |= 1 << u;
                        open++;
                    }
                }

                build.Sites[i] = s;
            }
        }

        static readonly string[] Landmarks = { "Shed", "TreeSeat", "PettyShop", "Lamp", "Well" };

        /// <summary>What stands at a junction, drawn from the place.</summary>
        public static string LandmarkOf(Vector2 world) =>
            Landmarks[
                new System.Random(Mathf.RoundToInt(world.x) * 73856093 ^ Mathf.RoundToInt(world.y) * 19349663 ^ 77).Next(Landmarks.Length)
            ];

        /// <summary>Puts a junction's landmark on its place.</summary>
        public static GameObject Stand(BuildingFactory.Site s, Transform parent)
        {
            var go = new GameObject("Landmark (" + s.Landmark + ")") { isStatic = true };
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(new Vector3(s.P.x, s.PadHeight, s.P.y), Quaternion.Euler(0f, s.Yaw, 0f));
            if (s.Landmark == "Shed")
            {
                go.AddComponent<BusStop>();
            }

            Benches(go.transform, s.Landmark);
            Renderer draw = Model(go.transform, s.Landmark);
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            var group = go.AddComponent<LODGroup>();
            group.SetLODs(new[] { new LOD(s.Landmark == "Lamp" ? 0.03f : 0.02f, new[] { draw }) });
            group.RecalculateBounds();
            if (s.Landmark == "TreeSeat")
            {
                var tree = (GameObject)
                    PrefabUtility.InstantiatePrefab(
                        MaterialLibrary.Load<GameObject>(
                            $"{WorldBuild.Gen}/Vegetation/PF_Tree_{(s.Seed % 3 == 0 ? "Gulmohar_A" : "Mango_A")}_Solid.prefab"
                        )
                    );
                tree.transform.SetParent(go.transform, false);
                tree.transform.localPosition = new Vector3(0f, 0.3f, 0f);
                tree.transform.localRotation = Quaternion.Euler(0f, s.Seed % 360, 0f);
            }
            return go;
        }

        // The places to sit in each room and on each landmark: x, how far out from the front, how high, and the way one looks. The measures are those of
        // make_shops.py.
        static readonly Dictionary<string, (float x, float z, float high, float yaw)[]> Sits = new Dictionary<
            string,
            (float, float, float, float)[]
        >
        {
            ["Tea"] = new[]
            {
                (-0.45f, 0.62f, 0.455f, 0f),
                (-1.10f, 0.62f, 0.455f, 0f),
                (-0.40f, -2.25f, 0.455f, 270f),
                (-1.27f, -1.70f, 0.455f, 90f),
            },
            ["Tea2"] = new[]
            {
                (0.45f, 0.62f, 0.455f, 0f),
                (1.10f, 0.62f, 0.455f, 0f),
                (0.40f, -2.25f, 0.455f, 90f),
                (1.27f, -1.70f, 0.455f, 270f),
            },
            ["Reading"] = new[] { (0.40f, 0.60f, 0.455f, 0f), (-0.75f, -1.40f, 0.455f, 90f), (0.75f, -2.10f, 0.455f, 270f) },
            ["Barber"] = new[] { (-1.18f, -1.20f, 0.46f, 90f) },
            ["Shed"] = new[] { (-1.45f, -0.62f, 0.62f, 0f), (-0.10f, -0.62f, 0.62f, 0f), (1.30f, -0.62f, 0.62f, 0f) },
            ["TreeSeat"] = new[] { (0.55f, 1.68f, 0.52f, 18f), (-0.75f, 1.60f, 0.52f, -25f), (1.75f, 0.35f, 0.52f, 78f) },
            ["PettyShop"] = new[] { (-1.75f, 0.20f, 0.455f, 270f) },
        };

        static void Benches(Transform parent, string name)
        {
            if (!Sits.TryGetValue(name, out var places))
            {
                return;
            }

            foreach (var (x, z, high, yaw) in places)
            {
                var seat = new GameObject("Seat").AddComponent<Seat>();
                seat.transform.SetParent(parent, false);
                seat.transform.localPosition = new Vector3(x, high, z);
                seat.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        // A model of make_shops.py as it stands in the scene, with the boxes one bumps into.
        internal static MeshRenderer Model(Transform parent, string name)
        {
            var model = MaterialLibrary.Load<GameObject>($"{Dir}SM_Shop_{name}.fbx");
            Mesh Part(string part) => model.GetComponentsInChildren<MeshFilter>().First(f => f.sharedMesh.name == part).sharedMesh;
            Mesh seen = Part("SM_Shop_" + name);
            var go = new GameObject("Room") { isStatic = true };
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // exported with its front towards -Z, like the houses
            go.AddComponent<MeshFilter>().sharedMesh = seen;
            var draw = go.AddComponent<MeshRenderer>();
            draw.sharedMaterials = seen.subMeshCount > 1 ? new[] { _things, _glass } : new[] { _things };
            go.AddComponent<MeshCollider>().sharedMesh = Part("SM_Shop_" + name + "_Solid");
            return draw;
        }

        /// <summary>A load of full sacks for the back of a jeep, as a prefab.</summary>
        public static GameObject Sacks(string gen)
        {
            if (!_things)
            {
                Begin();
            }

            var go = new GameObject("PF_Load_Sacks");
            go.transform.localRotation = Quaternion.identity;
            var model = MaterialLibrary.Load<GameObject>($"{Dir}SM_Shop_Load.fbx");
            go.AddComponent<MeshFilter>().sharedMesh = model
                .GetComponentsInChildren<MeshFilter>()
                .First(f => f.sharedMesh.name == "SM_Shop_Load")
                .sharedMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = _things;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(go, gen + "/PF_Load_Sacks.prefab");
            Object.DestroyImmediate(go);
            return saved;
        }

        public static string NameOf(int trade) => Trades[trade].Name;

        // Where the shopkeeper and the customer stand in each room (the SPOTS line of make_shops.py), as x and distance out from the shop front.
        static readonly Dictionary<string, (Vector2 keeper, Vector2 stand)> Spots = new Dictionary<string, (Vector2, Vector2)>
        {
            ["Tea"] = (new Vector2(0.7f, -1.35f), new Vector2(0.5f, 0.35f)),
            ["Tea2"] = (new Vector2(-0.7f, -1.35f), new Vector2(-0.5f, 0.35f)),
            ["Bakery"] = (new Vector2(0.4f, -1.45f), new Vector2(0.4f, 0.3f)),
            ["Barber"] = (new Vector2(-0.6f, -1.8f), new Vector2(-0.1f, 0.35f)),
            ["Stationery"] = (new Vector2(-0.3f, -1.5f), new Vector2(-0.3f, 0.3f)),
            ["Provision"] = (new Vector2(-0.1f, -1.6f), new Vector2(-0.1f, 0.75f)),
            ["Vegetables"] = (new Vector2(-0.1f, -0.95f), new Vector2(0f, 1.35f)),
            ["Meals"] = (new Vector2(0.85f, -1.45f), new Vector2(0.5f, 0.3f)),
            ["Medicals"] = (new Vector2(-0.2f, -1.35f), new Vector2(-0.2f, 0.3f)),
            ["Textiles"] = (new Vector2(-0.1f, -1.95f), new Vector2(0f, 0.3f)),
            ["Sacks"] = (new Vector2(0.05f, -1.5f), new Vector2(0.35f, 0.55f)),
            ["Hardware"] = (new Vector2(0.2f, -1.5f), new Vector2(0.1f, 0.4f)),
            ["Fish"] = (new Vector2(-0.2f, -1.0f), new Vector2(-0.2f, 0.7f)),
            ["Footwear"] = (new Vector2(0.0f, -0.95f), new Vector2(0f, 0.35f)),
            ["Reading"] = (new Vector2(-0.1f, -0.33f), new Vector2(-0.35f, 0.75f)),
            ["Workshop"] = (new Vector2(-0.3f, -0.75f), new Vector2(0.1f, 0.4f)),
            ["CoolBar"] = (new Vector2(-0.2f, -1.5f), new Vector2(0.35f, 0.35f)),
            ["Vessels"] = (new Vector2(-0.2f, -1.6f), new Vector2(-0.2f, 0.4f)),
            ["Counter"] = (new Vector2(-0.3f, -1.4f), new Vector2(0.45f, 0.3f)),
            ["Furniture"] = (new Vector2(0.3f, -0.5f), new Vector2(0.1f, 0.45f)),
        };

        /// <summary>Puts the room of a trade behind a shop's open front. Returns what is drawn of it.</summary>
        public static Renderer Fit(Transform shop, int trade, Vector3 front)
        {
            Trade t = Trades[trade];
            var room = new GameObject("Shop (" + t.Name + ")").transform;
            room.SetParent(shop, false);
            room.localPosition = front;
            MeshRenderer draw = Model(room, t.Room);
            draw.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            Transform Point(string name, Vector2 at, float yaw)
            {
                var p = new GameObject(name).transform;
                p.SetParent(room, false);
                p.localPosition = new Vector3(at.x, 0f, at.y);
                p.localRotation = Quaternion.Euler(0f, yaw, 0f);
                return p;
            }
            var (keeper, stand) = Spots[t.Room];
            room.gameObject.AddComponent<Shop>()
                .Configure(t.Name, t.Sells, t.Price, t.Heals, t.Said, t.Means, Point("Stand", stand, 180f), Point("Keeper", keeper, 0f));
            Benches(room, t.Room);
            if (t.Room is not ("Vegetables" or "Fish" or "Workshop"))
            {
                Mesh blades = MaterialLibrary
                    .Load<GameObject>(Dir + "SM_Shop_Fan.fbx")
                    .GetComponentsInChildren<MeshFilter>()
                    .First(f => f.sharedMesh.name == "SM_Shop_Fan")
                    .sharedMesh;
                var fan = new GameObject("Fan");
                fan.transform.SetParent(room, false);
                fan.transform.localPosition = new Vector3(0f, 2.6f, -1.8f);
                fan.transform.localRotation = Quaternion.Euler(0f, trade * 37f, 0f);
                fan.AddComponent<MeshFilter>().sharedMesh = blades;
                var turning = fan.AddComponent<MeshRenderer>();
                turning.sharedMaterial = _things;
                turning.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                fan.AddComponent<Spin>().Configure(1.7f + trade % 5 * 0.25f);
                var group = fan.AddComponent<LODGroup>();
                group.SetLODs(new[] { new LOD(0.035f, new Renderer[] { turning }) });
                group.RecalculateBounds();
            }
            return draw;
        }
    }
}
