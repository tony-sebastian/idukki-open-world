using System.Collections.Generic;
using System.IO;
using Idukki.People;
using Idukki.Vehicles;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Puts people in the world: a driver beside the first auto of every stand, a man walking the road beside each stand, and a
    /// shopkeeper at the door of the shops nearest the middle of the village. They are all the one character so far, told apart by
    /// skin, by the colour of shirt and trousers and by height; different faces, builds and Kerala clothes are still to be made.
    /// </summary>
    public static class PeopleFactory
    {
        public static int Populate(string gen, GameObject human, float walkClipSpeed, List<BuildingFactory.Site> sites)
        {
            // Shirt: ground colour and stripe colour (null keeps the model's own maroon stripe). Trousers: a colour, or null for the model's jeans.
            var looks = new (string name, Color skin, Color? shirt, Color stripe, Color? trousers, float height)[]
            {
                ("A", Color.white, new Color(0.88f, 0.88f, 0.85f), new Color(0.55f, 0.65f, 0.85f), null, 1.00f),
                ("B", new Color(0.86f, 0.80f, 0.76f), new Color(0.50f, 0.66f, 0.86f), new Color(0.82f, 0.88f, 0.95f), new Color(0.26f, 0.26f, 0.28f), 1.03f),
                ("C", new Color(1.00f, 0.95f, 0.90f), new Color(0.86f, 0.78f, 0.60f), new Color(0.55f, 0.40f, 0.25f), new Color(0.62f, 0.54f, 0.40f), 0.97f),
                ("D", new Color(0.80f, 0.74f, 0.70f), new Color(0.25f, 0.45f, 0.30f), new Color(0.72f, 0.82f, 0.72f), null, 1.01f),
                ("E", new Color(0.92f, 0.86f, 0.80f), null, Color.black, new Color(0.16f, 0.16f, 0.17f), 0.95f),
            };
            // The model's clothes are one picture: blue jeans and a dark striped shirt. The two are told apart by colour and each is
            // dyed, keeping the cloth's own light and shade (trousers) or its stripes (shirt), at half size: nobody inspects a passer-by's seams.
            var source = new Texture2D(2, 2, TextureFormat.RGBA32, false); source.LoadImage(File.ReadAllBytes("Assets/_Project/Art/Characters/Human_A/T_Human_A_Clothes_Albedo.png"));
            Color32[] cloth = source.GetPixels32(); int size = source.width, half = size / 2; Object.DestroyImmediate(source);
            Texture2D Dyed(string name, Color? shirt, Color stripe, Color? trousers)
            {
                var dyed = new Color32[half * half];
                for (int y = 0; y < half; y++)
                    for (int x = 0; x < half; x++)
                    {
                        float r = 0f, g = 0f, b = 0f;
                        for (int k = 0; k < 4; k++) { Color32 c = cloth[(y * 2 + (k >> 1)) * size + x * 2 + (k & 1)]; r += c.r; g += c.g; b += c.b; }
                        r /= 1020f; g /= 1020f; b /= 1020f; float light = 0.3f * r + 0.59f * g + 0.11f * b; Color result = new Color(r, g, b);
                        if (r + g + b > 0.03f)
                        {
                            bool jeans = b > r + 0.02f && b > g * 0.95f;
                            if (jeans) { if (trousers.HasValue) result = trousers.Value * Mathf.Clamp(light / 0.37f, 0.45f, 1.5f); }
                            else if (shirt.HasValue) result = Color.Lerp(shirt.Value, stripe, Mathf.InverseLerp(0.13f, 0.40f, light)) * Mathf.Lerp(0.82f, 1f, Mathf.InverseLerp(0.05f, 0.11f, light));
                        }
                        dyed[y * half + x] = new Color32((byte)(Mathf.Clamp01(result.r) * 255f), (byte)(Mathf.Clamp01(result.g) * 255f), (byte)(Mathf.Clamp01(result.b) * 255f), 255);
                    }
                var texture = new Texture2D(half, half, TextureFormat.RGBA32, false); texture.SetPixels32(dyed); string path = $"{gen}/Characters/T_Person_{name}_Clothes.png";
                File.WriteAllBytes(path, texture.EncodeToPNG()); Object.DestroyImmediate(texture); AssetDatabase.ImportAsset(path); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            var prefabs = new List<GameObject>();
            foreach (var look in looks)
            {
                var made = AssetDatabase.LoadAssetAtPath<GameObject>($"{gen}/Characters/PF_Person_{look.name}.prefab"); if (made) { prefabs.Add(made); continue; }        // made for an earlier square
                var person = (GameObject)Object.Instantiate(human); person.name = "PF_Person_" + look.name; person.transform.localScale = Vector3.one * look.height;
                foreach (SkinnedMeshRenderer part in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    bool skin = part.name.StartsWith("Body"), clothes = part.name.StartsWith("Clothes"); if (!skin && !clothes) continue;
                    var material = new Material(part.sharedMaterial) { name = $"M_Person_{look.name}_{(skin ? "Skin" : "Clothes")}" };
                    if (skin) material.SetColor("_BaseColor", look.skin); else material.SetTexture("_BaseMap", Dyed(look.name, look.shirt, look.stripe, look.trousers));
                    AssetDatabase.CreateAsset(material, $"{gen}/Characters/{material.name}.mat"); part.sharedMaterial = material;
                }
                // Solid enough that nobody walks or drives through him; never simulated. He turns and walks, and a collider that moves
                // needs a Rigidbody (kinematic: moved by his own script) or physics treats every step as rebuilding static scenery.
                var body = person.AddComponent<CapsuleCollider>(); body.center = new Vector3(0f, 0.86f, 0f); body.radius = 0.24f; body.height = 1.72f;
                var mover = person.AddComponent<Rigidbody>(); mover.isKinematic = true; mover.useGravity = false;
                person.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullCompletely; person.AddComponent<Person>();
                prefabs.Add(PrefabUtility.SaveAsPrefabAsset(person, $"{gen}/Characters/PF_Person_{look.name}.prefab")); Object.DestroyImmediate(person);
            }

            Transform root = new GameObject("People").transform; int count = 0; Physics.SyncTransforms();
            // Feet on whatever is really there: the road climbs away from the spot a position was worked out from.
            Vector3 Grounded(Vector3 at)
            {
                float best = float.MinValue;
                foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 8f)) if (hit.point.y < at.y + 1.4f && !hit.collider.attachedRigidbody && !hit.collider.GetComponentInParent<Person>())        // under an awning, not on it
                    best = Mathf.Max(best, hit.point.y);
                if (best > float.MinValue) at.y = best;
                return at;
            }
            void Place(string name, Person.Role role, Vector3 at, float yaw, bool walks, Vector3 beatEnd)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[count % prefabs.Count]); go.name = name; go.transform.SetParent(root, true);
                go.transform.SetPositionAndRotation(Grounded(at), Quaternion.Euler(0f, yaw, 0f)); go.GetComponent<Person>().Configure(role, count, walks, beatEnd, walkClipSpeed); CharacterFactory.Pose(go, "Locomotion"); count++;
            }
            GameObject stands = GameObject.Find("Auto Stands");
            if (stands)
                foreach (VehicleController auto in stands.GetComponentsInChildren<VehicleController>())
                {
                    bool first = auto.name.EndsWith(" 1"), start = auto.name.Contains("start"); if (!first && !start) continue;
                    Transform t = auto.transform; string where = start ? "start" : auto.transform.parent.name;
                    // The driver stands in front of his auto, off the carriageway, looking across the road for a fare.
                    Place($"Auto driver ({where})", Person.Role.AutoDriver, t.TransformPoint(new Vector3(-0.1f, -0.4f, 2.0f)), t.eulerAngles.y + 90f, false, Vector3.zero);
                    // Someone walking the edge of the road past the stand and back.
                    if (first) Place($"Walker ({where})", Person.Role.Bystander, t.TransformPoint(new Vector3(1.7f, -0.4f, 6f)), t.eulerAngles.y + 180f, true, t.TransformPoint(new Vector3(1.7f, -0.4f, -15f)));
                }
            int keepers = 0;
            foreach (BuildingFactory.Site site in sites)
            {
                if (!site.Shop || keepers >= 10) continue;
                Vector2 face = new Vector2(Mathf.Sin(site.Yaw * Mathf.Deg2Rad), Mathf.Cos(site.Yaw * Mathf.Deg2Rad)), at = site.P + face * (site.Depth * 0.5f + 1.0f);
                // Not in a post of the awning or the counter: a step to one side or the other.
                Vector2 along = new Vector2(face.y, -face.x), clear = at; bool found = false;
                foreach (float aside in new[] { 0f, 0.8f, -0.8f, 1.6f, -1.6f, 2.4f, -2.4f })
                { Vector2 q = at + along * aside; Vector3 feet = Grounded(new Vector3(q.x, site.PadHeight, q.y)); if (System.Linq.Enumerable.Any(Physics.OverlapCapsule(feet + Vector3.up * 0.6f, feet + Vector3.up * 1.5f, 0.24f), c => !(c is TerrainCollider))) continue; clear = q; found = true; break; }
                if (!found) continue; at = clear;
                Place($"Shopkeeper {keepers + 1}", Person.Role.Shopkeeper, new Vector3(at.x, site.PadHeight, at.y), site.Yaw, false, Vector3.zero); keepers++;
            }
            Debug.Log($"IDUKKI_PEOPLE {count} people, {prefabs.Count} looks, {keepers} shopkeepers");
            return count;
        }
    }
}
