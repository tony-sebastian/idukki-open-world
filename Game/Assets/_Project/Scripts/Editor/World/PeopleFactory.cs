using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.Editor.Art;
using Idukki.People;
using Idukki.Player;
using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;
using StringComparison = System.StringComparison;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Puts people in the world: a driver beside the first auto of every stand, a man walking the road beside each stand, and a
    /// shopkeeper at the door of the shops nearest the middle of the village, people at home in front of their houses. The drivers are the player's
    /// character in khaki and other shirts; everybody else is one of the people of Tools/blender/make_people.py.
    /// </summary>
    public static class PeopleFactory
    {
        static int prefabsSeed;

        // how far in front of the root the clip Sit has the seat; how far under it his feet belong goes by his size: Rules/People/Sitting
        const float SitsForward = 0f;

        static GameObject Finish(GameObject person, string gen)
        {
            // Solid enough that nobody walks or drives through him; never simulated. He turns and walks, and a collider that moves
            // needs a Rigidbody (kinematic: moved by his own script) or physics treats every step as rebuilding static scenery.
            float tall = person.GetComponentsInChildren<Transform>().Max(b => b.position.y) / 1.72f;
            var body = person.AddComponent<CapsuleCollider>();
            body.center = new Vector3(0f, 0.86f * tall, 0f);
            body.radius = 0.24f;
            body.height = 1.72f * tall;
            var mover = person.AddComponent<Rigidbody>();
            mover.isKinematic = true;
            mover.useGravity = false;
            person.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullCompletely;
            var who = person.AddComponent<Person>();
            person.AddComponent<Face>();
            if (person.name.Contains("Boy_") || person.name.Contains("Girl_"))
            {
                who.SetChild();
            }

            if (person.name.Contains("Woman"))
            {
                who.SetWoman();
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(person, $"{gen}/Characters/{person.name}.prefab");
            Object.DestroyImmediate(person);
            return prefab;
        }

        /// <summary>The character's shirt in other colours: the ground of the cloth and the lines woven into it.</summary>
        static Texture2D Dye(string gen, Color32[] cloth, int size, string name, Color? shirt, Color stripe)
        {
            int half = size / 2;
            var dyed = new Color32[half * half];
            for (int y = 0; y < half; y++)
            {
                for (int x = 0; x < half; x++)
                {
                    float r = 0f;
                    float g = 0f;
                    float b = 0f;
                    for (int k = 0; k < 4; k++)
                    {
                        Color32 c = cloth[(y * 2 + (k >> 1)) * size + x * 2 + (k & 1)];
                        r += c.r;
                        g += c.g;
                        b += c.b;
                    }
                    r /= 1020f;
                    g /= 1020f;
                    b /= 1020f;
                    float light = 0.3f * r + 0.59f * g + 0.11f * b;
                    Color result = new Color(r, g, b);
                    // The picture is the shirt's cloth alone: a ground with finer lines woven in. The ground takes the shirt's colour and
                    // the lines the stripe's; the mundu has its own picture and stays as it is.
                    if (shirt.HasValue)
                    {
                        result =
                            Color.Lerp(stripe, shirt.Value, Mathf.InverseLerp(0.55f, 0.80f, light))
                            * Mathf.Lerp(0.92f, 1.04f, Mathf.InverseLerp(0.70f, 0.90f, light));
                    }

                    dyed[y * half + x] = new Color32(
                        (byte)(Mathf.Clamp01(result.r) * 255f),
                        (byte)(Mathf.Clamp01(result.g) * 255f),
                        (byte)(Mathf.Clamp01(result.b) * 255f),
                        255
                    );
                }
            }

            var texture = new Texture2D(half, half, TextureFormat.RGBA32, false);
            texture.SetPixels32(dyed);
            string path = $"{gen}/Characters/T_Person_{name}_Clothes.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---- The men of the village on the library's body (decision 0008, backlog N9) ---------------------------------------------
        // Until 2026-12-30 every man but the drivers was a MakeHuman body with its own, poorer hands and clothes. Each is now the
        // player's body (Rocketbox, MIT), with his clothes made as cloth, and made his own man by what can be changed without a new
        // model: height, girth, skin, grey in the hair, what he has on and how he wears it. The face is the same on all of them
        // until the owner has chosen about faces (decision 0008, open point). The police stay as they were: no trousers exist yet.
        sealed class ManLook
        {
            public float Height { get; set; } = 1f;
            public float Girth { get; set; } = 1f;
            public float Grey { get; set; }
            public Color Skin { get; set; } = Color.white;
            public Color? Shirt { get; set; }
            public bool Folded { get; set; }
            public bool Shoes { get; set; } = true;
            public string Kaili { get; set; } // Kaili: the name of his cloth (Tools/blender/kaili.py); none: the white mundu with its kara
        }

        static Color Rgb(float r, float g, float b) => new Color(r, g, b);

        static readonly Dictionary<string, ManLook> LibraryMen = new Dictionary<string, ManLook>
        {
            ["Man_Mundu"] = new ManLook
            {
                Skin = Rgb(0.97f, 0.94f, 0.92f),
                Shirt = Rgb(0.90f, 0.90f, 0.87f),
                Kaili = "Brown_Stripe",
            },
            ["Man_Stout"] = new ManLook
            {
                Height = 0.98f,
                Girth = 1.22f,
                Grey = 0.35f,
                Skin = Rgb(0.90f, 0.85f, 0.82f),
                Shirt = Rgb(0.86f, 0.78f, 0.62f),
                Folded = true,
                Kaili = "Violet_Check",
            },
            ["Man_Thin"] = new ManLook
            {
                Height = 1.03f,
                Girth = 0.93f,
                Skin = Rgb(0.80f, 0.74f, 0.70f),
                Shirt = Rgb(0.20f, 0.42f, 0.52f),
                Kaili = "Green_Check",
            },
            ["Man_Lungi_Home"] = new ManLook
            {
                Height = 0.99f,
                Girth = 1.08f,
                Grey = 0.10f,
                Skin = Rgb(0.86f, 0.80f, 0.76f),
                Shoes = false,
                Kaili = "Blue_Check",
            },
            ["Man_Young"] = new ManLook
            {
                Height = 1.01f,
                Girth = 0.97f,
                Skin = Rgb(1.00f, 0.97f, 0.95f),
                Shirt = Rgb(0.93f, 0.62f, 0.16f),
                Folded = true,
                Kaili = "Maroon_Check",
            },
            ["Man_Old"] = new ManLook
            {
                Height = 0.96f,
                Girth = 0.95f,
                Grey = 0.85f,
                Skin = Rgb(0.90f, 0.84f, 0.80f),
                Shirt = Rgb(0.93f, 0.92f, 0.88f),
                Shoes = false,
                Kaili = "White_Blue_Lines",
            }, // in a shirt: the body under it is an athlete's, not an old man's
            ["Man_Drummer"] = new ManLook
            {
                Girth = 1.02f,
                Skin = Rgb(0.90f, 0.85f, 0.82f),
                Shoes = false,
            },
            ["Man_Drummer_Old"] = new ManLook
            {
                Height = 0.98f,
                Girth = 1.12f,
                Grey = 0.45f,
                Skin = Rgb(0.82f, 0.77f, 0.73f),
                Shoes = false,
            },
        };

        const string OwnPictures = "Assets/_Project/Art/Characters/Human_A/T_Human_A_";

        static Texture2D Picture(string gen, string name, int width, Color32[] pixels)
        {
            var texture = new Texture2D(width, pixels.Length / width, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            string path = $"{gen}/Characters/T_Person_{name}.png";
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>One of the man's own pictures at half its size (nobody inspects a passer-by's pores), as pixels.</summary>
        static Color32[] Halved(string picture, out int width)
        {
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes(OwnPictures + picture + "_Albedo.png"));
            Color32[] full = source.GetPixels32();
            int size = source.width;
            Object.DestroyImmediate(source);
            width = size / 2;
            var half = new Color32[width * width];
            for (int y = 0; y < width; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int r = 0;
                    int g = 0;
                    int b = 0;
                    int a = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        Color32 c = full[(y * 2 + (k >> 1)) * size + x * 2 + (k & 1)];
                        r += c.r;
                        g += c.g;
                        b += c.b;
                        a += c.a;
                    }
                    half[y * width + x] = new Color32((byte)(r / 4), (byte)(g / 4), (byte)(b / 4), (byte)(a / 4));
                }
            }

            return half;
        }

        /// <summary>
        /// Hair gone grey. In the head's picture the hair, the stubble and the skin are one sheet: what is dark and has little colour is
        /// hair, and only the upper part of the sheet is looked at (below it lie the inside of the mouth and the eye sockets). In the
        /// pictures of the hair itself and the eyebrows everything is hair.
        /// </summary>
        static Color32[] Greyed(Color32[] pixels, int width, float grey, bool wholeSheet)
        {
            int height = pixels.Length / width;
            var result = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 c = pixels[i];
                float r = c.r / 255f;
                float g = c.g / 255f;
                float b = c.b / 255f;
                float light = 0.3f * r + 0.59f * g + 0.11f * b;
                float colour = Mathf.Max(r, Mathf.Max(g, b)) - Mathf.Min(r, Mathf.Min(g, b));
                float hair = wholeSheet
                    ? 1f
                    : Mathf.InverseLerp(0.30f, 0.16f, light)
                        * Mathf.InverseLerp(0.22f, 0.10f, colour)
                        * (i / width > height * 0.40f ? 1f : 0f); // rows count from the bottom
                float silver = Mathf.Lerp(0.50f, 0.80f, Mathf.InverseLerp(0.02f, 0.30f, light));
                float share = hair * grey;
                result[i] = new Color32(
                    (byte)(Mathf.Lerp(r, silver, share) * 255f),
                    (byte)(Mathf.Lerp(g, silver, share) * 255f),
                    (byte)(Mathf.Lerp(b, silver * 0.98f, share) * 255f),
                    c.a
                );
            }
            return result;
        }

        /// <summary>
        /// Girth, built into his meshes so that it costs nothing while the game runs and no movement can undo it (a bone's own scale
        /// is put back by the Animator). Whatever hangs on the belly's bone is made wider and, more so, deeper about that bone,
        /// which lies at his back: so it is the front that grows. The belly hangs on the two lower bones of the spine; hips and chest follow by less. Arms,
        /// legs and head hang on
        /// other bones and keep their size. Run before he is given his height.
        /// </summary>
        static void Widen(string gen, string look, GameObject person, float girth)
        {
            if (Mathf.Abs(girth - 1f) < 0.01f)
            {
                return;
            }

            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Transform[] bones = part.bones;
                Matrix4x4[] poses = part.sharedMesh.bindposes;
                bool any = false;
                Matrix4x4 toHim = person.transform.worldToLocalMatrix * part.transform.localToWorldMatrix;
                Matrix4x4 back = toHim.inverse; // his own frame: x across, y up, z forward
                for (int b = 0; b < bones.Length; b++)
                {
                    string bone = bones[b].name;
                    float share =
                        bone.EndsWith(":Spine", StringComparison.Ordinal) || bone.EndsWith(":Spine1", StringComparison.Ordinal) ? 1f
                        : bone.EndsWith(":Hips", StringComparison.Ordinal) ? 0.6f
                        : bone.EndsWith(":Spine2", StringComparison.Ordinal) ? 0.35f
                        : 0f;
                    if (share == 0f)
                    {
                        continue;
                    }

                    float wide = 1f + (girth - 1f) * share;
                    float deep = 1f + (wide - 1f) * 1.3f;
                    Vector3 about = toHim.MultiplyPoint3x4(poses[b].inverse.MultiplyPoint3x4(Vector3.zero));
                    poses[b] =
                        poses[b]
                        * back
                        * Matrix4x4.Translate(about)
                        * Matrix4x4.Scale(new Vector3(wide, 1f, deep))
                        * Matrix4x4.Translate(-about)
                        * toHim;
                    any = true;
                }
                if (!any)
                {
                    continue;
                }

                Mesh mesh = Object.Instantiate(part.sharedMesh);
                mesh.name = $"SM_Person_{look}_{part.name}";
                mesh.bindposes = poses;
                AssetDatabase.CreateAsset(mesh, $"{gen}/Characters/{mesh.name}.asset");
                part.sharedMesh = mesh;
            }
        }

        /// <summary>The men made on the library's body, by the names they have had since they were MakeHuman bodies.</summary>
        public static IEnumerable<string> LibraryMenNames => LibraryMen.Keys;

        /// <summary>
        /// The women of the village on the library's body (Tools/blender/make_man.py, stage "person"): they come from the tailor one
        /// height, and are given their own here. Other differences (skin, age, build) are still to come (backlog N9).
        /// </summary>
        static readonly Dictionary<string, float> LibraryWomen = new Dictionary<string, float>
        {
            ["Woman_Saree"] = 1.00f,
            ["Woman_Stout"] = 0.97f,
            ["Woman_Young"] = 1.02f,
            ["Woman_Churidar"] = 1.01f,
            ["Woman_Nightie"] = 0.98f,
            ["Woman_SetMundu"] = 0.95f,
        };

        public static IEnumerable<string> LibraryWomenNames => LibraryWomen.Keys;

        /// <summary>Anybody of the village as the game makes him or her, before the prefab is saved.</summary>
        static GameObject Somebody(string gen, GameObject human, string who, string look, Color dye)
        {
            if (LibraryMen.ContainsKey(who))
            {
                return LibraryMan(gen, human, who, look, dye);
            }

            GameObject person = CharacterFactory.CreatePerson(gen, who, look, dye);
            if (LibraryWomen.TryGetValue(who, out float height))
            {
                person.transform.localScale = Vector3.one * height;
            }

            return person;
        }

        /// <summary>One of them, standing in the open scene and not yet a prefab: for the previews (CharacterPreview.Men, Women).</summary>
        public static GameObject SomebodyForALook(string gen, GameObject human, string who) => Somebody(gen, human, who, who, Color.white);

        static GameObject LibraryMan(string gen, GameObject human, string who, string look, Color dye)
        {
            ManLook man = LibraryMen[who];
            var person = (GameObject)Object.Instantiate(human);
            person.name = "PF_Person_" + look;
            person.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var made = new Dictionary<Material, Material>();
            Material Own(Material from, string picture, System.Action<Material> change)
            {
                if (made.TryGetValue(from, out Material had))
                {
                    return had;
                }

                var material = new Material(from) { name = $"M_Person_{look}_{picture}" };
                change(material);
                AssetDatabase.CreateAsset(material, $"{gen}/Characters/{material.name}.mat");
                made[from] = material;
                return material;
            }
            foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>(true)) // also what he does not have on just now
            {
                Material from = part.sharedMaterial;
                if (!from)
                {
                    continue;
                }

                string picture = from.name.Replace("M_Human_A_", "");
                if (picture == "Body")
                {
                    part.sharedMaterial = Own(from, picture, m => m.SetColor("_BaseColor", man.Skin));
                }
                else if (picture == "Head")
                {
                    part.sharedMaterial = Own(from, picture, m =>
                    {
                        m.SetColor("_BaseColor", man.Skin);
                        if (man.Grey > 0f)
                        {
                            Color32[] sheet = Halved("Head", out int width);
                            m.SetTexture("_BaseMap", Picture(gen, look + "_Head", width, Greyed(sheet, width, man.Grey, false)));
                        }
                    });
                }
                else if (picture is "Hair" or "Eyebrows" && man.Grey > 0f)
                {
                    part.sharedMaterial = Own(from, picture, m =>
                    {
                        Color32[] sheet = Halved(picture, out int width);
                        m.SetTexture("_BaseMap", Picture(gen, look + "_" + picture, width, Greyed(sheet, width, man.Grey, true)));
                    });
                }
                else if (picture == "Shirt")
                {
                    part.sharedMaterial = Own(from, picture, m => m.SetColor("_BaseColor", (man.Shirt ?? Color.white) * dye));
                }
                else if (picture is "Mundu" or "MunduTied")
                {
                    part.sharedMaterial = Own(from, picture, m =>
                    {
                        if (man.Kaili != null)
                        {
                            m.SetTexture(
                                "_BaseMap",
                                MaterialLibrary.Load<Texture2D>($"Assets/_Project/Art/Characters/Kaili/T_Kaili_{man.Kaili}.jpg")
                            );
                        }

                        m.SetColor("_BaseColor", man.Kaili != null ? dye : Color.white);
                    });
                }
                else if (picture == "Shoes" && !man.Shoes)
                {
                    part.gameObject.SetActive(false);
                }
            }
            Widen(gen, look, person, man.Girth);
            if (person.TryGetComponent(out MunduMovement moves))
            {
                moves.Widen(man.Girth);
            }

            person.transform.localScale = Vector3.one * man.Height;
            var worn = person.GetComponent<Mundu>();
            worn.Have(true, man.Shirt.HasValue);
            worn.Wear(man.Folded);
            worn.enabled = false; // nobody but the player changes his clothes by key
            if (man.Kaili != null && person.GetComponent<MunduMovement>())
            {
                person.AddComponent<VillageMundu>(); // the drummers have their hands full, and wear the mundu of a festival
            }

            return person;
        }

        /// <summary>What the player can buy at a textile shop: his own clothes dyed, so they sit on him as they should.</summary>
        public static Wardrobe.Outfit[] Outfits(string gen, GameObject player)
        {
            Material own = player
                .GetComponentsInChildren<SkinnedMeshRenderer>(true)
                .First(r => r.name.StartsWith("Clothes", StringComparison.Ordinal))
                .sharedMaterial;
            // His shirt's picture is white cotton with its folds and seams; a shirt of another colour is the same cloth with the colour laid over it.
            Wardrobe.Outfit Make(string name, string key, int price, Color? shirt, Color stripe, Color? trousers)
            {
                var m = new Material(own) { name = "M_Outfit_" + key };
                m.SetColor("_BaseColor", shirt ?? Color.white);
                AssetDatabase.CreateAsset(m, $"{gen}/Characters/{m.name}.mat");
                return new Wardrobe.Outfit
                {
                    Name = name,
                    Price = price,
                    Cloth = m,
                };
            }
            Color C(float r, float g, float b) => new Color(r, g, b);
            return new[]
            {
                new Wardrobe.Outfit
                {
                    Name = "What he came in",
                    Price = 0,
                    Cloth = own,
                },
                Make("White shirt", "White", 1250, C(0.90f, 0.90f, 0.87f), C(0.62f, 0.70f, 0.85f), C(0.14f, 0.14f, 0.17f)),
                Make("Bottle green shirt", "Green", 1350, C(0.07f, 0.22f, 0.14f), C(0.12f, 0.32f, 0.20f), C(0.60f, 0.52f, 0.38f)),
                Make("Sky blue shirt", "Sky", 1150, C(0.45f, 0.62f, 0.80f), C(0.75f, 0.84f, 0.94f), null),
                Make("Maroon shirt", "Maroon", 1450, C(0.30f, 0.05f, 0.07f), C(0.42f, 0.10f, 0.11f), C(0.06f, 0.06f, 0.07f)),
                Make("Cream shirt", "Cream", 1650, C(0.86f, 0.78f, 0.62f), C(0.78f, 0.68f, 0.50f), C(0.24f, 0.15f, 0.09f)),
                Make("Black shirt", "Black", 1550, C(0.05f, 0.05f, 0.06f), C(0.13f, 0.13f, 0.15f), C(0.34f, 0.35f, 0.37f)),
            };
        }

        public static int Populate(string gen, GameObject human, float walkClipSpeed, List<BuildingFactory.Site> sites)
        {
            // Shirt: ground colour and stripe colour (null keeps the model's own maroon stripe). Trousers: a colour, or null for the model's jeans.
            var looks = new (string name, Color skin, Color? shirt, Color stripe, Color? trousers, float height)[]
            {
                ("A", Color.white, new Color(0.88f, 0.88f, 0.85f), new Color(0.55f, 0.65f, 0.85f), null, 1.00f),
                (
                    "B",
                    new Color(0.86f, 0.80f, 0.76f),
                    new Color(0.72f, 0.60f, 0.40f),
                    new Color(0.70f, 0.58f, 0.38f),
                    new Color(0.26f, 0.26f, 0.28f),
                    1.03f
                ),
                (
                    "C",
                    new Color(1.00f, 0.95f, 0.90f),
                    new Color(0.74f, 0.62f, 0.42f),
                    new Color(0.72f, 0.60f, 0.40f),
                    new Color(0.62f, 0.54f, 0.40f),
                    0.97f
                ),
                ("D", new Color(0.80f, 0.74f, 0.70f), new Color(0.25f, 0.45f, 0.30f), new Color(0.72f, 0.82f, 0.72f), null, 1.01f),
                ("E", new Color(0.92f, 0.86f, 0.80f), null, Color.black, new Color(0.16f, 0.16f, 0.17f), 0.95f),
            };
            // The model's clothes are one picture: blue jeans and a dark striped shirt. The two are told apart by colour and each is
            // dyed, keeping the cloth's own light and shade (trousers) or its stripes (shirt), at half size: nobody inspects a passer-by's seams.
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            source.LoadImage(File.ReadAllBytes("Assets/_Project/Art/Characters/Human_A/T_Human_A_Clothes_Albedo.png"));
            Color32[] cloth = source.GetPixels32();
            int size = source.width;
            int half = size / 2;
            Object.DestroyImmediate(source);
            Texture2D Dyed(string name, Color? shirt, Color stripe, Color? trousers) => Dye(gen, cloth, size, name, shirt, stripe);
            var prefabs = new List<GameObject>();
            foreach (var look in looks)
            {
                var made = AssetDatabase.LoadAssetAtPath<GameObject>($"{gen}/Characters/PF_Person_{look.name}.prefab");
                if (made)
                {
                    prefabs.Add(made);
                    continue;
                } // made for an earlier square
                var person = (GameObject)Object.Instantiate(human);
                person.name = "PF_Person_" + look.name;
                person.transform.localScale = Vector3.one * look.height;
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
                        material.SetTexture("_BaseMap", Dyed(look.name, look.shirt, look.stripe, look.trousers));
                    }

                    AssetDatabase.CreateAsset(material, $"{gen}/Characters/{material.name}.mat");
                    part.sharedMaterial = material;
                    if (clothes)
                    {
                        dyedCloth = material;
                    }
                }
                prefabs.Add(Finish(person, gen));
            }

            // Everybody else: men in mundu and lungi, women in saree, churidar, nightie and set-mundu, schoolchildren. The cloth of some is dyed another
            // colour, so that two who meet are not twins.
            List<GameObject> Folk(params (string who, Color dye)[] list)
            {
                var made = new List<GameObject>();
                for (int i = 0; i < list.Length; i++)
                {
                    string look = list[i].dye == Color.white ? list[i].who : list[i].who + "_" + ColorUtility.ToHtmlStringRGB(list[i].dye);
                    var had = AssetDatabase.LoadAssetAtPath<GameObject>($"{gen}/Characters/PF_Person_{look}.prefab");
                    made.Add(had ? had : Finish(Somebody(gen, human, list[i].who, look, list[i].dye), gen));
                }
                return made;
            }
            Color w = Color.white;
            Color D(float r, float g, float b) => new Color(r, g, b);
            List<GameObject> abroad = Folk(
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
            List<GameObject> keepersOf = Folk(
                ("Man_Mundu", w),
                ("Woman_Churidar", w),
                ("Man_Stout", w),
                ("Woman_Stout", w),
                ("Man_Young", D(0.60f, 0.80f, 1f)),
                ("Woman_Saree", D(0.55f, 0.75f, 1f)),
                ("Man_Mundu", D(0.72f, 0.95f, 0.85f))
            );
            List<GameObject> atHome = Folk(
                ("Woman_Nightie", w),
                ("Man_Lungi_Home", w),
                ("Man_Old", w),
                ("Woman_Nightie", D(1f, 0.70f, 0.60f)),
                ("Woman_SetMundu", w),
                ("Man_Lungi_Home", D(1f, 0.75f, 0.60f))
            );

            // nobody of them stands about: the law sends them (World/Law)
            Folk(("Man_Police", w), ("Woman_Police", w), ("Man_Drummer", w), ("Man_Drummer_Old", w));
            Transform root = new GameObject("People").transform;
            int count = 0;
            int seed = prefabsSeed++;
            Physics.SyncTransforms();
            // Feet on whatever is really there: the road climbs away from the spot a position was worked out from.
            Vector3 Grounded(Vector3 at)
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
                var go = (GameObject)PrefabUtility.InstantiatePrefab(from[(count + seed * 3) % from.Count]);
                go.name = name;
                go.transform.SetParent(root, true);
                go.transform.SetPositionAndRotation(Grounded(at), Quaternion.Euler(0f, yaw, 0f));
                if (!walks)
                {
                    go.GetComponent<Person>()
                        .SetHabit(
                            role == Person.Role.Shopkeeper
                                ? Person.Habit.None
                                : (Person.Habit)(
                                    ((count * 7 + seed * 5) % 9) switch
                                    {
                                        0 or 5 => (int)Person.Habit.FoldArms,
                                        2 => (int)Person.Habit.Phone,
                                        _ => 0,
                                    }
                                )
                        );
                }

                go.GetComponent<Person>().Configure(role, count, walks, beatEnd, walkClipSpeed);
                go.GetComponent<Person>().SetSeenWithin(seenWithin);
                CharacterFactory.Pose(go, "Locomotion");
                count++;
            }
            GameObject stands = GameObject.Find("Auto Stands");
            if (stands)
            {
                foreach (VehicleController auto in stands.GetComponentsInChildren<VehicleController>())
                {
                    bool first = auto.name.EndsWith(" 1", StringComparison.Ordinal);
                    bool start = auto.name.Contains("start");
                    if (!first && !start)
                    {
                        continue;
                    }

                    Transform t = auto.transform;
                    string where = start ? "start" : auto.transform.parent.name;
                    // The driver stands in front of his auto, off the carriageway, looking across the road for a fare.
                    Place(
                        $"Auto driver ({where})",
                        Person.Role.AutoDriver,
                        prefabs.GetRange(1, 2),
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
                            prefabs.GetRange(1, 2),
                            t.TransformPoint(new Vector3(-1.15f, -0.4f, 2.1f)),
                            t.eulerAngles.y + 90f,
                            false,
                            Vector3.zero
                        );
                        Transform a = root.GetChild(root.childCount - 2);
                        Transform b = root.GetChild(root.childCount - 1);
                        foreach (var (one, other) in new[] { (a, b), (b, a) })
                        {
                            Vector3 to = other.position - one.position;
                            to.y = 0f;
                            one.rotation = Quaternion.LookRotation(to);
                            one.GetComponent<Person>().SetHabit(Person.Habit.Chat);
                        }
                    }
                    // Someone walking the edge of the road past the stand and back.
                    if (first)
                    {
                        Place(
                            $"Walker ({where})",
                            Person.Role.Bystander,
                            abroad,
                            t.TransformPoint(new Vector3(1.7f, -0.4f, 6f)),
                            t.eulerAngles.y + 180f,
                            true,
                            t.TransformPoint(new Vector3(1.7f, -0.4f, -15f))
                        );
                    }
                }
            }

            List<GameObject> menOf = keepersOf.Where(p => p.name.Contains("Man_") && !p.name.Contains("Woman_")).ToList();
            // Somebody in every open shop, behind the counter or beside the barber's chair.
            int keepers = 0;
            foreach (
                Idukki.World.Shop shop in Object
                    .FindObjectsByType<Idukki.World.Shop>()
                    .OrderBy(x => x.transform.position.x)
                    .ThenBy(x => x.transform.position.z)
            )
            {
                if (shop.gameObject.scene != root.gameObject.scene)
                {
                    continue;
                }

                Place(
                    $"Shopkeeper {++keepers} ({shop.Trade})",
                    Person.Role.Shopkeeper,
                    shop.Trade is "Barber shop" or "Fish stall" or "Auto works" or "Cycle works" ? menOf : keepersOf,
                    shop.Keeper.position,
                    shop.Keeper.eulerAngles.y,
                    false,
                    Vector3.zero,
                    38f
                );
            }
            // Some of the benches are taken: tea shops and the reading room by men mostly, the bus shelter by anybody. Who sits talks, if there is somebody
            // beside him.
            int sitting = 0;
            Idukki.World.Seat before = null;
            Person beforeHim = null;
            List<GameObject> old = abroad.Concat(atHome).Where(p => p.name.Contains("Man_") && !p.name.Contains("Woman_")).ToList();
            List<GameObject> any = abroad.Where(p => !p.name.Contains("Boy_") && !p.name.Contains("Girl_")).ToList();
            foreach (
                Idukki.World.Seat seat in Object
                    .FindObjectsByType<Idukki.World.Seat>()
                    .OrderBy(x => x.transform.position.x)
                    .ThenBy(x => x.transform.position.z)
            )
            {
                if (seat.gameObject.scene != root.gameObject.scene || sitting >= 8)
                {
                    continue;
                }

                int dice = Mathf.Abs(
                    Mathf.RoundToInt(seat.transform.position.x * 13f) * 31 + Mathf.RoundToInt(seat.transform.position.z * 13f) * 17
                );
                if (dice % 100 >= 48)
                {
                    continue;
                }

                Transform s = seat.transform;
                string by = s.parent.name;
                Place(
                    $"Sitting {++sitting}",
                    Person.Role.Bystander,
                    by.Contains("Shed") ? any : old,
                    s.position,
                    s.eulerAngles.y,
                    false,
                    Vector3.zero,
                    70f
                );
                Transform him = root.GetChild(root.childCount - 1);
                float hisSize = him.GetComponent<Animator>().humanScale;
                him.position =
                    s.position
                    + Vector3.down * (Idukki.Rules.People.Sitting.FeetUnderSeat(hisSize) * him.localScale.y)
                    + s.forward * SitsForward;
                Person who = him.GetComponent<Person>();
                if (him.TryGetComponent(out FootPlacement feet))
                {
                    feet.StayOnTheSeat();
                }

                Debug.Log(
                    $"IDUKKI_SIT {him.name}: size {hisSize:0.000}, feet {Idukki.Rules.People.Sitting.FeetUnderSeat(hisSize):0.000} m under the seat"
                );
                bool pair = before && (before.transform.position - s.position).sqrMagnitude < 1.8f * 1.8f;
                who.SetHabit(pair ? Person.Habit.SitTalk : Person.Habit.Sit);
                if (pair && dice % 2 == 0)
                {
                    beforeHim.SetHabit(Person.Habit.SitTalk);
                }

                CharacterFactory.Pose(him.gameObject, "Sit");
                before = seat;
                beforeHim = who;
            }
            // People at home, in front of their houses; and in a bazaar people in the road before the shops.
            int home = 0,
                street = 0;
            foreach (BuildingFactory.Site site in sites)
            {
                if (site.Home.HasValue || site.Landmark != null || site.Seed % 5 != 0)
                {
                    continue;
                }

                if (site.Shop ? street >= 8 : home >= 8)
                {
                    continue;
                }

                var turn = Quaternion.Euler(0f, site.Yaw, 0f);
                Vector3 middle = new Vector3(site.P.x, site.PadHeight, site.P.y);
                Vector3 spot =
                    middle
                    + turn
                        * (
                            site.Shop
                                ? new Vector3(site.Width * 0.38f, 0f, site.Depth * 0.5f + 2.7f)
                                : new Vector3(site.Width * 0.30f, 0f, site.Depth * 0.5f + 4.6f)
                        );
                Vector3 feet = Grounded(spot);
                if (
                    Mathf.Abs(feet.y - site.PadHeight) > 0.8f
                    || System.Linq.Enumerable.Any(Physics.OverlapCapsule(feet + Vector3.up * 0.6f, feet + Vector3.up * 1.5f, 0.24f), c =>
                        !(c is TerrainCollider)
                    )
                )
                {
                    continue;
                }

                Place(
                    site.Shop ? "Shopper" : "At home",
                    Person.Role.Bystander,
                    site.Shop ? abroad : atHome,
                    spot,
                    site.Yaw + (site.Seed % 120) - 60f,
                    false,
                    Vector3.zero
                );
                if (site.Shop)
                {
                    street++;
                }
                else if (home++ % 3 == 1)
                {
                    // The yard is swept, with the long broom.
                    Transform one = root.GetChild(root.childCount - 1);
                    one.GetComponent<Person>().SetHabit(Person.Habit.Sweep);
                    MeshFilter broom = MaterialLibrary
                        .Load<GameObject>("Assets/_Project/Art/Props/SM_Prop_Broom.fbx")
                        .GetComponentInChildren<MeshFilter>();
                    var held = new GameObject("Broom");
                    held.transform.SetParent(one, false);
                    held.transform.localPosition = new Vector3(0.2f, 0.85f, 0.4f);
                    held.AddComponent<MeshFilter>().sharedMesh = broom.sharedMesh;
                    held.AddComponent<MeshRenderer>().sharedMaterials = broom
                        .GetComponent<MeshRenderer>()
                        .sharedMaterials.Select(m =>
                            m.name.StartsWith("Stick", StringComparison.Ordinal)
                                ? MaterialLibrary.Plain("M_Broom_Stick", new Color(0.42f, 0.33f, 0.17f), 0.35f)
                            : m.name.StartsWith("Ribs", StringComparison.Ordinal)
                                ? MaterialLibrary.Plain("M_Broom_Ribs", new Color(0.30f, 0.21f, 0.11f), 0.2f)
                            : MaterialLibrary.Plain("M_Broom_Binding", new Color(0.05f, 0.10f, 0.22f), 0.3f)
                        )
                        .ToArray();
                    held.AddComponent<Broom>().Configure(one.GetComponent<Animator>(), one.GetComponent<Person>());
                }
            }
            Debug.Log($"IDUKKI_PEOPLE {count} people, {prefabs.Count} looks, {keepers} shopkeepers");
            return count;
        }
    }
}
