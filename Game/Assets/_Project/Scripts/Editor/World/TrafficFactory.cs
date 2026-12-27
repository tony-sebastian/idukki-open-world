using System.Collections.Generic;
using Idukki.People;
using Idukki.Vehicles;
using Idukki.World;
using UnityEditor;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// The vehicles other people drive: the same jeep and auto as the player's, in other colours, each with somebody at the controls, and the
    /// roads as they see them. As here, most of what one meets is autos and jeeps.
    /// </summary>
    public static class TrafficFactory
    {
        public static void Create(WorldBuild build, string gen, GameObject human)
        {
            BuildGraph(build); if (!AssetDatabase.IsValidFolder(gen + "/Traffic")) AssetDatabase.CreateFolder(gen, "Traffic");
            var jeep = AssetDatabase.LoadAssetAtPath<GameObject>(gen + "/Vehicles/PF_Vehicle_Jeep_A.prefab"); var auto = AssetDatabase.LoadAssetAtPath<GameObject>(gen + "/Vehicles/PF_Vehicle_Auto_A.prefab"); var made = new List<GameObject>();
            // (vehicle, who drives, cruising speed, paint or null for its own)
            foreach ((string name, GameObject vehicle, string who, float kmh, Color? paint) in new[]
            {
                ("Auto_1", auto, "D", 31f, (Color?)null), ("Jeep_Green", jeep, "B", 38f, new Color(0.10f, 0.25f, 0.16f)), ("Auto_2", auto, "A", 28f, null), ("Jeep_Maroon", jeep, "C", 34f, new Color(0.36f, 0.05f, 0.06f)),
                ("Auto_3", auto, "E", 33f, null), ("Jeep_White", jeep, "D", 41f, new Color(0.86f, 0.86f, 0.83f)), ("Jeep_Blue", jeep, "A", 36f, new Color(0.10f, 0.24f, 0.44f)),
            })
            {
                var car = (GameObject)PrefabUtility.InstantiatePrefab(vehicle); car.name = "PF_Traffic_" + name; bool isJeep = vehicle == jeep;
                if (paint.HasValue)
                    foreach (MeshRenderer part in car.GetComponentsInChildren<MeshRenderer>())
                    {
                        Material[] slots = part.sharedMaterials; bool any = false;
                        for (int i = 0; i < slots.Length; i++) if (slots[i] && slots[i].name == "M_Jeep_Paint") { var dyed = new Material(slots[i]) { name = "M_Traffic_" + name }; dyed.SetColor("_BaseColor", paint.Value); AssetDatabase.CreateAsset(dyed, $"{gen}/Traffic/{dyed.name}.mat"); slots[i] = dyed; any = true; }
                        if (any) part.sharedMaterials = slots;
                    }
                var person = AssetDatabase.LoadAssetAtPath<GameObject>($"{gen}/Characters/PF_Person_{who}.prefab"); var driver = (GameObject)Object.Instantiate(person); driver.name = "Driver";
                foreach (System.Type extra in new[] { typeof(Person), typeof(FootPlacement), typeof(CapsuleCollider), typeof(Rigidbody) }) { Component c = driver.GetComponent(extra); if (c) Object.DestroyImmediate(c); }
                driver.transform.SetParent(car.transform, false); driver.AddComponent<SeatedDriver>(); driver.GetComponent<Animator>().cullingMode = AnimatorCullingMode.CullCompletely;
                car.GetComponent<VehicleInput>().enabled = false; car.AddComponent<TrafficDriver>().Configure(driver, person, kmh, isJeep ? 1.85f : 1.35f, isJeep ? 0.83f : 0.65f);
                made.Add(PrefabUtility.SaveAsPrefabAsset(car, $"{gen}/Traffic/{car.name}.prefab")); Object.DestroyImmediate(car);
            }
            new GameObject("Traffic").AddComponent<Traffic>().Configure(made.ToArray());
        }

        static void BuildGraph(WorldBuild build)
        {
            var points = new List<Vector3>(); var half = new List<float>(); var road = new List<int>(); var links = new List<int>(); var index = new Dictionary<(int, int), int>();
            for (int r = 0; r < build.Roads.Count; r++)
            {
                Run run = build.Roads[r]; if (run.Way.width < 3f || run.Way.cls is "path" or "steps" or "footway") continue;
                for (int i = 0; i < run.Count; i++) if (run.Inside[i]) { index[(r, i)] = points.Count; points.Add(new Vector3(run.P[i].x, run.H[i], run.P[i].y)); half.Add(run.Way.width * 0.5f); road.Add(r); }
            }
            foreach (Junction junction in build.Junctions)
                for (int a = 0; a < junction.Nodes.Count; a++)
                    for (int b = a + 1; b < junction.Nodes.Count; b++)
                        if (index.TryGetValue(junction.Nodes[a], out int from) && index.TryGetValue(junction.Nodes[b], out int to) && from != to) { links.Add(from); links.Add(to); }
            GameObject.Find("Roads").AddComponent<RoadGraph>().Configure(points.ToArray(), half.ToArray(), road.ToArray(), links.ToArray());
            Debug.Log($"IDUKKI_TRAFFIC {points.Count} road points, {links.Count / 2} links");
        }
    }
}
