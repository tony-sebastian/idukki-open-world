using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.Nature;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BirdFactory
    {
        sealed class Kinds
        {
            static readonly Color Black = new Color(0.03f, 0.03f, 0.035f);
            static readonly Color White = new Color(0.90f, 0.89f, 0.85f);
            static readonly Color Yellow = new Color(0.90f, 0.66f, 0.10f);
            static readonly Color Chestnut = new Color(0.42f, 0.17f, 0.07f);
            static readonly Color Brown = new Color(0.27f, 0.18f, 0.12f);
            static readonly Color Green = new Color(0.24f, 0.52f, 0.14f);
            static readonly Color DarkBrown = new Color(0.16f, 0.11f, 0.08f);
            readonly string _gen;
            Mesh _bodyMesh;
            Mesh _wingMesh;
            string[] _bodySlots;
            string[] _wingSlots;

            public Kinds(string gen)
            {
                _gen = gen;
            }

            public List<BirdLife.Kind> Run()
            {
                return MakeKinds();
            }

            List<BirdLife.Kind> MakeKinds()
            {
                if (!AssetDatabase.IsValidFolder(_gen + "/Birds"))
                {
                    AssetDatabase.CreateFolder(_gen, "Birds");
                }

                var bodyModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Bird_A_Body.fbx");
                var wingModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Bird_A_Wing.fbx");
                _bodyMesh = bodyModel.GetComponentInChildren<MeshFilter>().sharedMesh;
                _wingMesh = wingModel.GetComponentInChildren<MeshFilter>().sharedMesh;
                _bodySlots = Slots(bodyModel);
                _wingSlots = Slots(wingModel);

                var kinds = new List<BirdLife.Kind>();
                AddLargeOnes(kinds);
                AddFlocks(kinds);
                // Swifts over the ridges: long narrow wings, never still. Bee-eaters hawk insects low over the road; the kingfisher follows the water in a
                // straight line.
                AddHunters(kinds);

                Debug.Log($"IDUKKI_BIRDS_SEEN {kinds.Count} kinds, body {_bodyMesh.bounds.size}, wing {_wingMesh.bounds.size}");
                return kinds;
            }

            void AddHunters(List<BirdLife.Kind> kinds)
            {
                AddSwifts(kinds);
                kinds.Add(
                    new BirdLife.Kind
                    {
                        Name = "Chestnut-headed bee-eater",
                        Prefab = Make(
                            "Chestnut-headed bee-eater",
                            0.31f,
                            1.1f,
                            C(Green, Chestnut, Black, Green, new Color(0.10f, 0.24f, 0.10f), new Color(0.12f, 0.45f, 0.48f))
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
                    }
                );
                kinds.Add(
                    new BirdLife.Kind
                    {
                        Name = "White-throated kingfisher",
                        Prefab = Make(
                            "White-throated kingfisher",
                            0.42f,
                            0.95f,
                            C(
                                new Color(0.88f, 0.84f, 0.78f),
                                Chestnut,
                                new Color(0.70f, 0.10f, 0.06f),
                                new Color(0.05f, 0.42f, 0.62f),
                                Black,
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
                    }
                );
            }

            void AddSwifts(List<BirdLife.Kind> kinds)
            {
                kinds.Add(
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
                                Black,
                                new Color(0.08f, 0.07f, 0.06f),
                                Black,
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
                    }
                );
            }

            void AddFlocks(List<BirdLife.Kind> kinds)
            {
                kinds.Add(
                    new BirdLife.Kind
                    {
                        Name = "Cattle egret",
                        Prefab = Make("Cattle egret", 0.9f, 1.1f, C(White, White, Yellow, White, White, White), 0.24f),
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
                    }
                );
                kinds.Add(
                    new BirdLife.Kind
                    {
                        Name = "Rose-ringed parakeet",
                        Prefab = Make(
                            "Rose-ringed parakeet",
                            0.42f,
                            1.35f,
                            C(Green, Green, new Color(0.75f, 0.12f, 0.08f), Green, new Color(0.12f, 0.30f, 0.10f), Green)
                        ),
                        Speed = 15f,
                        BeatsPerSecond = 9f,
                        BeatDegrees = 44f,
                        PartyMin = 3,
                        PartyMax = 8,
                        HeightMin = 15f,
                        HeightMax = 40f,
                        Commonness = 1.3f,
                    }
                );
                kinds.Add(
                    new BirdLife.Kind
                    {
                        Name = "Common myna",
                        Prefab = Make("Common myna", 0.45f, 1f, C(Brown, Black, Yellow, Brown, White, Black), 0.06f, Yellow),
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
                    }
                );
            }

            void AddLargeOnes(List<BirdLife.Kind> kinds)
            {
                kinds.Add(
                    new BirdLife.Kind
                    {
                        Name = "Brahminy kite",
                        Prefab = Make("Brahminy kite", 1.25f, 1f, C(Chestnut, White, Yellow, Chestnut, Black, Chestnut)),
                        Soars = true,
                        Speed = 8f,
                        PartyMin = 1,
                        PartyMax = 2,
                        HeightMin = 55f,
                        HeightMax = 110f,
                    }
                );
                kinds.Add(
                    new BirdLife.Kind
                    {
                        Name = "Crested serpent eagle",
                        Prefab = Make("Crested serpent eagle", 1.5f, 0.95f, C(DarkBrown, DarkBrown, Yellow, Brown, Black, DarkBrown)),
                        Soars = true,
                        Speed = 9f,
                        PartyMin = 1,
                        PartyMax = 1,
                        HeightMin = 90f,
                        HeightMax = 150f,
                    }
                );
                kinds.Add(
                    new BirdLife.Kind
                    {
                        Name = "House crow",
                        Prefab = Make("House crow", 0.85f, 1f, C(Black, new Color(0.30f, 0.28f, 0.26f), Black, Black, Black, Black), 0.09f),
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
                    }
                );
            }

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
                Material[] wingMaterials = Resolve(_wingSlots);
                Part("Body", _bodyMesh, Resolve(_bodySlots), Vector3.zero, Vector3.one, new Vector3(1f, 1f, stretch));
                Part("WingR", _wingMesh, wingMaterials, new Vector3(0.035f, 0.012f, 0.02f), Vector3.one, Vector3.one);
                Part("WingL", _wingMesh, wingMaterials, new Vector3(-0.035f, 0.012f, 0.02f), new Vector3(-1f, 1f, 1f), Vector3.one); // the same wing, mirrored
                AddLegs(name, span, legs, legColour, root);
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{_gen}/Birds/PF_Bird_{id}.prefab");
                Object.DestroyImmediate(root);
                return prefab;
            }

            static void AddLegs(string name, float span, float legs, Color? legColour, GameObject root)
            {
                if (legs > 0f) // seen only on the ground; in the air they are drawn up. Lengths are metres, the root is scaled by the span
                {
                    var both = new GameObject("Legs");
                    both.transform.SetParent(root.transform, false);
                    both.SetActive(false);
                    Material skin = MaterialLibrary.Plain($"M_Bird_{name}_Legs", legColour ?? Black, 0.3f);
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
            }

            static Dictionary<string, Color> C(Color body, Color head, Color beak, Color wing, Color tip, Color tail) =>
                new Dictionary<string, Color>
                {
                    ["Body"] = body,
                    ["Head"] = head,
                    ["Beak"] = beak,
                    ["Wing"] = wing,
                    ["WingTip"] = tip,
                    ["Tail"] = tail,
                };
        }
    }
}
