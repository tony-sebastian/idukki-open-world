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
            if (!AssetDatabase.IsValidFolder(gen + "/Birds")) AssetDatabase.CreateFolder(gen, "Birds");
            var bodyModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Bird_A_Body.fbx"); var wingModel = MaterialLibrary.Load<GameObject>(Dir + "SM_Bird_A_Wing.fbx");
            Mesh bodyMesh = bodyModel.GetComponentInChildren<MeshFilter>().sharedMesh, wingMesh = wingModel.GetComponentInChildren<MeshFilter>().sharedMesh;
            string[] bodySlots = Slots(bodyModel), wingSlots = Slots(wingModel);
            Color black = new Color(0.03f, 0.03f, 0.035f), white = new Color(0.90f, 0.89f, 0.85f), yellow = new Color(0.90f, 0.66f, 0.10f);

            GameObject Make(string name, float span, float stretch, Dictionary<string, Color> colours)
            {
                Material[] Resolve(string[] slots)
                {
                    var result = new Material[slots.Length];
                    for (int i = 0; i < slots.Length; i++) result[i] = MaterialLibrary.Plain($"M_Bird_{name}_{slots[i]}", colours.TryGetValue(slots[i], out Color c) ? c : colours["Body"], 0.25f);
                    return result;
                }
                string id = name.Replace(" ", "").Replace("-", ""); var root = new GameObject("PF_Bird_" + id); root.transform.localScale = Vector3.one * span;      // the model is one metre from tip to tip
                void Part(string part, Mesh mesh, Material[] materials, Vector3 at, Vector3 scale, Vector3 meshScale)
                {
                    var pivot = new GameObject(part); pivot.transform.SetParent(root.transform, false); pivot.transform.localPosition = at; pivot.transform.localScale = scale;
                    var shown = new GameObject("Mesh"); shown.transform.SetParent(pivot.transform, false); shown.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); shown.transform.localScale = meshScale;    // the model's beak points to -Z
                    shown.AddComponent<MeshFilter>().sharedMesh = mesh; var r = shown.AddComponent<MeshRenderer>(); r.sharedMaterials = materials; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                Material[] wingMaterials = Resolve(wingSlots);
                Part("Body", bodyMesh, Resolve(bodySlots), Vector3.zero, Vector3.one, new Vector3(1f, 1f, stretch));
                Part("WingR", wingMesh, wingMaterials, new Vector3(0.035f, 0.012f, 0.02f), Vector3.one, Vector3.one);
                Part("WingL", wingMesh, wingMaterials, new Vector3(-0.035f, 0.012f, 0.02f), new Vector3(-1f, 1f, 1f), Vector3.one);        // the same wing, mirrored
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{gen}/Birds/PF_Bird_{id}.prefab"); Object.DestroyImmediate(root); return prefab;
            }
            Dictionary<string, Color> C(Color body, Color head, Color beak, Color wing, Color tip, Color tail) => new Dictionary<string, Color> { ["Body"] = body, ["Head"] = head, ["Beak"] = beak, ["Wing"] = wing, ["WingTip"] = tip, ["Tail"] = tail };
            Color chestnut = new Color(0.42f, 0.17f, 0.07f), brown = new Color(0.27f, 0.18f, 0.12f), green = new Color(0.24f, 0.52f, 0.14f), darkBrown = new Color(0.16f, 0.11f, 0.08f);

            var kinds = new List<BirdLife.Kind>
            {
                new BirdLife.Kind { Name = "Brahminy kite", Prefab = Make("Brahminy kite", 1.25f, 1f, C(chestnut, white, yellow, chestnut, black, chestnut)), Soars = true, Speed = 8f, PartyMin = 1, PartyMax = 2, HeightMin = 55f, HeightMax = 110f },
                new BirdLife.Kind { Name = "Crested serpent eagle", Prefab = Make("Crested serpent eagle", 1.5f, 0.95f, C(darkBrown, darkBrown, yellow, brown, black, darkBrown)), Soars = true, Speed = 9f, PartyMin = 1, PartyMax = 1, HeightMin = 90f, HeightMax = 150f },
                new BirdLife.Kind { Name = "House crow", Prefab = Make("House crow", 0.85f, 1f, C(black, new Color(0.30f, 0.28f, 0.26f), black, black, black, black)), Speed = 9f, BeatsPerSecond = 4f, BeatDegrees = 38f, Glides = 0.2f, PartyMin = 2, PartyMax = 5, HeightMin = 14f, HeightMax = 34f, Commonness = 2.2f },
                new BirdLife.Kind { Name = "Cattle egret", Prefab = Make("Cattle egret", 0.9f, 1.1f, C(white, white, yellow, white, white, white)), Speed = 10f, BeatsPerSecond = 3f, BeatDegrees = 34f, PartyMin = 3, PartyMax = 7, HeightMin = 20f, HeightMax = 45f, Commonness = 1.2f },
                new BirdLife.Kind { Name = "Rose-ringed parakeet", Prefab = Make("Rose-ringed parakeet", 0.42f, 1.35f, C(green, green, new Color(0.75f, 0.12f, 0.08f), green, new Color(0.12f, 0.30f, 0.10f), green)), Speed = 15f, BeatsPerSecond = 9f, BeatDegrees = 44f, PartyMin = 3, PartyMax = 8, HeightMin = 15f, HeightMax = 40f, Commonness = 1.3f },
                new BirdLife.Kind { Name = "Common myna", Prefab = Make("Common myna", 0.45f, 1f, C(brown, black, yellow, brown, white, black)), Speed = 10f, BeatsPerSecond = 6f, BeatDegrees = 40f, Glides = 0.1f, PartyMin = 2, PartyMax = 4, HeightMin = 8f, HeightMax = 20f, Commonness = 1.6f },
            };
            Debug.Log($"IDUKKI_BIRDS_SEEN {kinds.Count} kinds, body {bodyMesh.bounds.size}, wing {wingMesh.bounds.size}");
            return kinds;
        }

        static string[] Slots(GameObject model)
        {
            Material[] src = model.GetComponentInChildren<MeshRenderer>().sharedMaterials; var names = new string[src.Length];
            for (int i = 0; i < src.Length; i++) names[i] = src[i] ? src[i].name : "Body";
            return names;
        }
    }
}
