using System.Linq;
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
    /// shopkeeper at the door of the shops nearest the middle of the village, people at home in front of their houses. The drivers are the player's
    /// character in khaki and other shirts; everybody else is one of the people of Tools/blender/make_people.py.
    /// </summary>
    public static class PeopleFactory
    {
        static int prefabsSeed;

        static GameObject Finish(GameObject person, string gen)
        {
            // Solid enough that nobody walks or drives through him; never simulated. He turns and walks, and a collider that moves
            // needs a Rigidbody (kinematic: moved by his own script) or physics treats every step as rebuilding static scenery.
            float tall = person.GetComponentsInChildren<Transform>().Max(b => b.position.y) / 1.72f; var body = person.AddComponent<CapsuleCollider>(); body.center = new Vector3(0f, 0.86f * tall, 0f); body.radius = 0.24f; body.height = 1.72f * tall;
            var mover = person.AddComponent<Rigidbody>(); mover.isKinematic = true; mover.useGravity = false; person.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullCompletely; var who = person.AddComponent<Person>(); if (person.name.Contains("Boy_") || person.name.Contains("Girl_")) who.SetChild(); if (person.name.Contains("Woman")) who.SetWoman();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(person, $"{gen}/Characters/{person.name}.prefab"); Object.DestroyImmediate(person); return prefab;
        }

        public static int Populate(string gen, GameObject human, float walkClipSpeed, List<BuildingFactory.Site> sites)
        {
            // Shirt: ground colour and stripe colour (null keeps the model's own maroon stripe). Trousers: a colour, or null for the model's jeans.
            var looks = new (string name, Color skin, Color? shirt, Color stripe, Color? trousers, float height)[]
            {
                ("A", Color.white, new Color(0.88f, 0.88f, 0.85f), new Color(0.55f, 0.65f, 0.85f), null, 1.00f),
                ("B", new Color(0.86f, 0.80f, 0.76f), new Color(0.72f, 0.60f, 0.40f), new Color(0.70f, 0.58f, 0.38f), new Color(0.26f, 0.26f, 0.28f), 1.03f),
                ("C", new Color(1.00f, 0.95f, 0.90f), new Color(0.74f, 0.62f, 0.42f), new Color(0.72f, 0.60f, 0.40f), new Color(0.62f, 0.54f, 0.40f), 0.97f),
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
                prefabs.Add(Finish(person, gen));
            }

            // Everybody else: men in mundu and lungi, women in saree, churidar, nightie and set-mundu, schoolchildren. The cloth of some is dyed another colour, so that two who meet are not twins.
            List<GameObject> Folk(params (string who, Color dye)[] list)
            {
                var made = new List<GameObject>(); for (int i = 0; i < list.Length; i++) { string look = list[i].dye == Color.white ? list[i].who : list[i].who + "_" + ColorUtility.ToHtmlStringRGB(list[i].dye); var had = AssetDatabase.LoadAssetAtPath<GameObject>($"{gen}/Characters/PF_Person_{look}.prefab"); made.Add(had ? had : Finish(CharacterFactory.CreatePerson(gen, list[i].who, look, list[i].dye), gen)); } return made;
            }
            Color w = Color.white; Color D(float r, float g, float b) => new Color(r, g, b);
            List<GameObject> abroad = Folk(("Man_Mundu", w), ("Woman_Saree", w), ("Man_Young", w), ("Woman_Churidar", w), ("Man_Old", w), ("Woman_Saree", D(0.55f, 0.75f, 1f)), ("Man_Mundu", D(0.72f, 0.95f, 0.85f)), ("Woman_SetMundu", w), ("Boy_School", w), ("Woman_Churidar", D(0.62f, 0.95f, 0.80f)), ("Girl_School", w), ("Man_Young", D(0.60f, 0.80f, 1f)));
            List<GameObject> keepersOf = Folk(("Man_Mundu", w), ("Woman_Churidar", w), ("Man_Young", D(0.60f, 0.80f, 1f)), ("Woman_Saree", D(0.55f, 0.75f, 1f)), ("Man_Mundu", D(0.72f, 0.95f, 0.85f)));
            List<GameObject> atHome = Folk(("Woman_Nightie", w), ("Man_Lungi_Home", w), ("Man_Old", w), ("Woman_Nightie", D(1f, 0.70f, 0.60f)), ("Woman_SetMundu", w), ("Man_Lungi_Home", D(1f, 0.75f, 0.60f)));

            Transform root = new GameObject("People").transform; int count = 0, seed = prefabsSeed++; Physics.SyncTransforms();
            // Feet on whatever is really there: the road climbs away from the spot a position was worked out from.
            Vector3 Grounded(Vector3 at)
            {
                float best = float.MinValue;
                foreach (RaycastHit hit in Physics.RaycastAll(at + Vector3.up * 3f, Vector3.down, 8f)) if ((hit.collider is TerrainCollider || hit.point.y < at.y + 1.4f) && !hit.collider.attachedRigidbody && !hit.collider.GetComponentInParent<Person>())        // under an awning, not on it
                    best = Mathf.Max(best, hit.point.y);
                if (best > float.MinValue) at.y = best;
                return at;
            }
            void Place(string name, Person.Role role, List<GameObject> from, Vector3 at, float yaw, bool walks, Vector3 beatEnd)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(from[(count + seed * 3) % from.Count]); go.name = name; go.transform.SetParent(root, true);
                go.transform.SetPositionAndRotation(Grounded(at), Quaternion.Euler(0f, yaw, 0f)); go.GetComponent<Person>().Configure(role, count, walks, beatEnd, walkClipSpeed); CharacterFactory.Pose(go, "Locomotion"); count++;
            }
            GameObject stands = GameObject.Find("Auto Stands");
            if (stands)
                foreach (VehicleController auto in stands.GetComponentsInChildren<VehicleController>())
                {
                    bool first = auto.name.EndsWith(" 1"), start = auto.name.Contains("start"); if (!first && !start) continue;
                    Transform t = auto.transform; string where = start ? "start" : auto.transform.parent.name;
                    // The driver stands in front of his auto, off the carriageway, looking across the road for a fare.
                    Place($"Auto driver ({where})", Person.Role.AutoDriver, prefabs.GetRange(1, 2), t.TransformPoint(new Vector3(-0.1f, -0.4f, 2.0f)), t.eulerAngles.y + 90f, false, Vector3.zero);
                    // Someone walking the edge of the road past the stand and back.
                    if (first) Place($"Walker ({where})", Person.Role.Bystander, abroad, t.TransformPoint(new Vector3(1.7f, -0.4f, 6f)), t.eulerAngles.y + 180f, true, t.TransformPoint(new Vector3(1.7f, -0.4f, -15f)));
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
                Place($"Shopkeeper {keepers + 1}", Person.Role.Shopkeeper, keepersOf, new Vector3(at.x, site.PadHeight, at.y), site.Yaw, false, Vector3.zero); keepers++;
            }
            // People at home, in front of their houses; and in a bazaar people in the road before the shops.
            int home = 0, street = 0;
            foreach (BuildingFactory.Site site in sites)
            {
                if (site.Home.HasValue || site.Seed % 5 != 0) continue; if (site.Shop ? street >= 14 : home >= 14) continue;
                var turn = Quaternion.Euler(0f, site.Yaw, 0f); Vector3 middle = new Vector3(site.P.x, site.PadHeight, site.P.y), spot = middle + turn * (site.Shop ? new Vector3(site.Width * 0.38f, 0f, site.Depth * 0.5f + 2.7f) : new Vector3(site.Width * 0.30f, 0f, site.Depth * 0.5f + 4.6f)); Vector3 feet = Grounded(spot);
                if (Mathf.Abs(feet.y - site.PadHeight) > 0.8f || System.Linq.Enumerable.Any(Physics.OverlapCapsule(feet + Vector3.up * 0.6f, feet + Vector3.up * 1.5f, 0.24f), c => !(c is TerrainCollider))) continue;
                Place(site.Shop ? "Shopper" : "At home", Person.Role.Bystander, site.Shop ? abroad : atHome, spot, site.Yaw + (site.Seed % 120) - 60f, false, Vector3.zero); if (site.Shop) street++; else home++;
            }
            Debug.Log($"IDUKKI_PEOPLE {count} people, {prefabs.Count} looks, {keepers} shopkeepers");
            return count;
        }
    }
}
