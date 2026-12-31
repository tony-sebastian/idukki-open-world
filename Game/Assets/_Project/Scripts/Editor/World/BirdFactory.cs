using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Nature;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The birds seen in the sky, each made from the one flying-bird model (Tools/blender/make_bird.py) by size and colour: against
    /// the sky a bird is its span, its wing-beat and a patch or two of colour. Sizes are the species' usual wingspans.
    /// </summary>
    public static class BirdFactory
    {
        const string Dir = "Assets/_Project/Art/Birds/";

        public static List<BirdLife.Kind> CreateAll(string gen)
        {
            if (!AssetDatabase.IsValidFolder(gen + "/Birds"))
            {
                AssetDatabase.CreateFolder(gen, "Birds");
            }

            var bodyModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Bird_A_Body.fbx");
            var wingModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Bird_A_Wing.fbx");
            Mesh bodyMesh = bodyModel.GetComponentInChildren<MeshFilter>().sharedMesh;
            Mesh wingMesh = wingModel.GetComponentInChildren<MeshFilter>().sharedMesh;
            string[] bodySlots = Slots(bodyModel);
            string[] wingSlots = Slots(wingModel);
            Color black = new Color(0.03f, 0.03f, 0.035f);
            Color white = new Color(0.90f, 0.89f, 0.85f);
            Color yellow = new Color(0.90f, 0.66f, 0.10f);

            GameObject Make(
                string name,
                float span,
                float stretch,
                Dictionary<string, Color> colours,
                float legs = 0f,
                Color? legColour = null
            )
            {
                Material[] Resolve(string[] slots)
                {
                    var result = new Material[slots.Length];
                    for (int i = 0; i < slots.Length; i++)
                    {
                        result[i] = MaterialLibrary.Plain(
                            $"M_Bird_{name}_{slots[i]}",
                            colours.TryGetValue(slots[i], out Color c) ? c : colours["Body"],
                            0.25f
                        );
                    }

                    return result;
                }
                string id = name.Replace(" ", "").Replace("-", "");
                var root = new GameObject("PF_Bird_" + id);
                root.transform.localScale = Vector3.one * span; // the model is one metre from tip to tip
                void Part(string part, Mesh mesh, Material[] materials, Vector3 at, Vector3 scale, Vector3 meshScale)
                {
                    var pivot = new GameObject(part);
                    pivot.transform.SetParent(root.transform, false);
                    pivot.transform.localPosition = at;
                    pivot.transform.localScale = scale;
                    var shown = new GameObject("Mesh");
                    shown.transform.SetParent(pivot.transform, false);
                    shown.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                    shown.transform.localScale = meshScale; // the model's beak points to -Z
                    shown.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = shown.AddComponent<MeshRenderer>();
                    r.sharedMaterials = materials;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                Material[] wingMaterials = Resolve(wingSlots);
                Part("Body", bodyMesh, Resolve(bodySlots), Vector3.zero, Vector3.one, new Vector3(1f, 1f, stretch));
                Part("WingR", wingMesh, wingMaterials, new Vector3(0.035f, 0.012f, 0.02f), Vector3.one, Vector3.one);
                Part("WingL", wingMesh, wingMaterials, new Vector3(-0.035f, 0.012f, 0.02f), new Vector3(-1f, 1f, 1f), Vector3.one); // the same wing, mirrored
                if (legs > 0f) // seen only on the ground; in the air they are drawn up. Lengths are metres, the root is scaled by the span
                {
                    var both = new GameObject("Legs");
                    both.transform.SetParent(root.transform, false);
                    both.SetActive(false);
                    Material skin = MaterialLibrary.Plain($"M_Bird_{name}_Legs", legColour ?? black, 0.3f);
                    Mesh rod = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
                    foreach (int side in new[] { -1, 1 })
                    {
                        var leg = new GameObject("Leg");
                        leg.transform.SetParent(both.transform, false);
                        leg.transform.localPosition = new Vector3(side * 0.022f, -legs * 0.5f / span, -0.02f);
                        leg.transform.localScale = new Vector3(0.007f / span, legs * 0.5f / span + 0.01f, 0.007f / span);
                        leg.AddComponent<MeshFilter>().sharedMesh = rod;
                        var lr = leg.AddComponent<MeshRenderer>();
                        lr.sharedMaterial = skin;
                        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{gen}/Birds/PF_Bird_{id}.prefab");
                Object.DestroyImmediate(root);
                return prefab;
            }
            Dictionary<string, Color> C(Color body, Color head, Color beak, Color wing, Color tip, Color tail) =>
                new Dictionary<string, Color>
                {
                    ["Body"] = body,
                    ["Head"] = head,
                    ["Beak"] = beak,
                    ["Wing"] = wing,
                    ["WingTip"] = tip,
                    ["Tail"] = tail,
                };
            Color chestnut = new Color(0.42f, 0.17f, 0.07f);
            Color brown = new Color(0.27f, 0.18f, 0.12f);
            Color green = new Color(0.24f, 0.52f, 0.14f);
            Color darkBrown = new Color(0.16f, 0.11f, 0.08f);

            var kinds = new List<BirdLife.Kind>
            {
                new BirdLife.Kind
                {
                    Name = "Brahminy kite",
                    Prefab = Make("Brahminy kite", 1.25f, 1f, C(chestnut, white, yellow, chestnut, black, chestnut)),
                    Soars = true,
                    Speed = 8f,
                    PartyMin = 1,
                    PartyMax = 2,
                    HeightMin = 55f,
                    HeightMax = 110f,
                },
                new BirdLife.Kind
                {
                    Name = "Crested serpent eagle",
                    Prefab = Make("Crested serpent eagle", 1.5f, 0.95f, C(darkBrown, darkBrown, yellow, brown, black, darkBrown)),
                    Soars = true,
                    Speed = 9f,
                    PartyMin = 1,
                    PartyMax = 1,
                    HeightMin = 90f,
                    HeightMax = 150f,
                },
                new BirdLife.Kind
                {
                    Name = "House crow",
                    Prefab = Make("House crow", 0.85f, 1f, C(black, new Color(0.30f, 0.28f, 0.26f), black, black, black, black), 0.09f),
                    Legs = 0.09f,
                    Lands = 1.6f,
                    Speed = 9f,
                    BeatsPerSecond = 4f,
                    BeatDegrees = 38f,
                    Glides = 0.2f,
                    PartyMin = 2,
                    PartyMax = 5,
                    HeightMin = 14f,
                    HeightMax = 34f,
                    Commonness = 2.2f,
                },
                new BirdLife.Kind
                {
                    Name = "Cattle egret",
                    Prefab = Make("Cattle egret", 0.9f, 1.1f, C(white, white, yellow, white, white, white), 0.24f),
                    Legs = 0.24f,
                    Lands = 1f,
                    LandsByWater = true,
                    Speed = 10f,
                    BeatsPerSecond = 3f,
                    BeatDegrees = 34f,
                    PartyMin = 3,
                    PartyMax = 7,
                    HeightMin = 20f,
                    HeightMax = 45f,
                    Commonness = 1.2f,
                },
                new BirdLife.Kind
                {
                    Name = "Rose-ringed parakeet",
                    Prefab = Make(
                        "Rose-ringed parakeet",
                        0.42f,
                        1.35f,
                        C(green, green, new Color(0.75f, 0.12f, 0.08f), green, new Color(0.12f, 0.30f, 0.10f), green)
                    ),
                    Speed = 15f,
                    BeatsPerSecond = 9f,
                    BeatDegrees = 44f,
                    PartyMin = 3,
                    PartyMax = 8,
                    HeightMin = 15f,
                    HeightMax = 40f,
                    Commonness = 1.3f,
                },
                new BirdLife.Kind
                {
                    Name = "Common myna",
                    Prefab = Make("Common myna", 0.45f, 1f, C(brown, black, yellow, brown, white, black), 0.06f, yellow),
                    Legs = 0.06f,
                    Lands = 1.6f,
                    Speed = 10f,
                    BeatsPerSecond = 6f,
                    BeatDegrees = 40f,
                    Glides = 0.1f,
                    PartyMin = 2,
                    PartyMax = 4,
                    HeightMin = 8f,
                    HeightMax = 20f,
                    Commonness = 1.6f,
                },
                // Swifts over the ridges: long narrow wings, never still. Bee-eaters hawk insects low over the road; the kingfisher follows the water in a
                // straight line.
                new BirdLife.Kind
                {
                    Name = "Indian swiftlet",
                    Prefab = Make(
                        "Indian swiftlet",
                        0.30f,
                        0.75f,
                        C(
                            new Color(0.10f, 0.08f, 0.07f),
                            new Color(0.10f, 0.08f, 0.07f),
                            black,
                            new Color(0.08f, 0.07f, 0.06f),
                            black,
                            new Color(0.12f, 0.10f, 0.09f)
                        )
                    ),
                    Speed = 17f,
                    BeatsPerSecond = 10f,
                    BeatDegrees = 28f,
                    Glides = 0.5f,
                    PartyMin = 4,
                    PartyMax = 9,
                    HeightMin = 18f,
                    HeightMax = 55f,
                    Commonness = 1.2f,
                },
                new BirdLife.Kind
                {
                    Name = "Chestnut-headed bee-eater",
                    Prefab = Make(
                        "Chestnut-headed bee-eater",
                        0.31f,
                        1.1f,
                        C(green, chestnut, black, green, new Color(0.10f, 0.24f, 0.10f), new Color(0.12f, 0.45f, 0.48f))
                    ),
                    Speed = 10f,
                    BeatsPerSecond = 7f,
                    BeatDegrees = 36f,
                    Glides = 0.45f,
                    PartyMin = 1,
                    PartyMax = 3,
                    HeightMin = 6f,
                    HeightMax = 14f,
                    Commonness = 0.9f,
                },
                new BirdLife.Kind
                {
                    Name = "White-throated kingfisher",
                    Prefab = Make(
                        "White-throated kingfisher",
                        0.42f,
                        0.95f,
                        C(
                            new Color(0.88f, 0.84f, 0.78f),
                            chestnut,
                            new Color(0.70f, 0.10f, 0.06f),
                            new Color(0.05f, 0.42f, 0.62f),
                            black,
                            new Color(0.05f, 0.40f, 0.60f)
                        )
                    ),
                    Speed = 11f,
                    BeatsPerSecond = 8f,
                    BeatDegrees = 40f,
                    PartyMin = 1,
                    PartyMax = 1,
                    HeightMin = 2.5f,
                    HeightMax = 6f,
                    Commonness = 0.8f,
                    NeedsWater = true,
                },
            };
            Debug.Log($"IDUKKI_BIRDS_SEEN {kinds.Count} kinds, body {bodyMesh.bounds.size}, wing {wingMesh.bounds.size}");
            return kinds;
        }

        static string[] Slots(GameObject model)
        {
            Material[] src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
            var names = new string[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                names[i] = src[i] ? src[i].name : "Body";
            }

            return names;
        }
    }
}
