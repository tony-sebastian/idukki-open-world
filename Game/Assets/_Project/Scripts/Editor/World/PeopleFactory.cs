using System.Collections.Generic;
using System.IO;
using System.Linq;
using Idukki.People;
using Idukki.Player;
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
    public static partial class PeopleFactory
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

        static Color Rgb(float r, float g, float b) => new Color(r, g, b);

        const string OwnPictures = "Assets/_Project/Art/Characters/Human_A/T_Human_A_";

        /// <summary>The men made on the library's body, by the names they have had since they were MakeHuman bodies.</summary>
        public static IEnumerable<string> LibraryMenNames => LibraryMen.Keys;

        public static IEnumerable<string> LibraryWomenNames => LibraryWomen.Keys;

        /// <summary>One of them, standing in the open scene and not yet a prefab: for the previews (CharacterPreview.Men, Women).</summary>
        public static GameObject SomebodyForALook(string gen, GameObject human, string who) => Somebody(gen, human, who, who, Color.white);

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

        public static int Populate(string gen, GameObject human, float walkClipSpeed, List<BuildingFactory.Site> sites) =>
            new Population(gen, human, walkClipSpeed, sites).Run();
    }
}
