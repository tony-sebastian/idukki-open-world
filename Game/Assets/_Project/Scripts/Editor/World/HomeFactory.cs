using System;
using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Houses the player can own: finds a level plot beside a road for each, and builds the house on it from the Blender model
    /// (Tools/blender/make_home.py), every one in colours of its own. The plot is the house, its veranda and its walled yard.
    /// </summary>
    public static class HomeFactory
    {
        const string Dir = "Assets/_Project/Art/Buildings/Home/";

        // The plot in the model's own space: the house stands at the origin, the gateway is this far in front, and the walls run this far out.
        public const float Gate = 12.2f;
        public const float HalfWidth = 8f;
        public const float Back = 4.5f;
        public const float BesideRoad = 1.6f;

        /// <summary>A house to place: near which spot, how far from it, its price in rupees (0: his own) and its colours.</summary>
        public readonly struct Wanted
        {
            public readonly string Name;
            public readonly Vector2 Near;
            public readonly float From;
            public readonly float To;
            public readonly int Price;
            public readonly Color Paint;
            public readonly Color Band;

            public Wanted(string name, Vector2 near, float from, float to, int price, Color paint, Color band)
            {
                Name = name;
                Near = near;
                From = from;
                To = to;
                Price = price;
                Paint = paint;
                Band = band;
            }
        }

        /// <summary>The houses of a region: his own by the hamlet, and those for sale beside places the map names.</summary>
        public static List<Wanted> ForRegion(WorldBuild build)
        {
            var all = new List<Wanted>();
            WorldPlan plan = build.Plan;
            Vector2 Village(string name)
            {
                var v = plan.Villages.Find(x => x.name == name);
                return v.name == null ? new Vector2(-9999f, -9999f) : v.at;
            }
            all.AddRange(Listed(plan, plan.Start));
            all.Add(
                new(
                    "House in Elathottam",
                    Village("Elathottam"),
                    30f,
                    900f,
                    450000,
                    new Color(0.92f, 0.47f, 0.36f),
                    new Color(0.98f, 0.93f, 0.80f)
                )
            );
            all.Add(
                new(
                    "House in Vadakkumala",
                    Village("Vadakkumala"),
                    30f,
                    900f,
                    2200000,
                    new Color(0.42f, 0.34f, 0.66f),
                    new Color(0.94f, 0.78f, 0.30f)
                )
            );
            // Only those of this tile, in the window's own metres.
            var here = new List<Wanted>();
            foreach (Wanted w in all)
            {
                if (build.Owns(build.Local(w.Near)))
                {
                    here.Add(new Wanted(w.Name, build.Local(w.Near), w.From, w.To, w.Price, w.Paint, w.Band));
                }
            }

            return here;
        }

        static List<Wanted> Listed(WorldPlan plan, Vector2 hamlet)
        {
            WorldRegion data = plan.Region;
            var wanted = new List<Wanted>
            {
                new("Your house", hamlet, 40f, 420f, 0, new Color(0.30f, 0.82f, 0.76f), new Color(0.46f, 0.08f, 0.12f)),
            };
            foreach (Building b in data.buildings)
            {
                if (b.name != null && b.name.StartsWith("Vyjayanthy", StringComparison.Ordinal))
                {
                    wanted.Add(
                        new(
                            "House by the club",
                            new Vector2(b.pts[0], b.pts[1]),
                            20f,
                            420f,
                            450000,
                            new Color(0.95f, 0.72f, 0.24f),
                            new Color(0.13f, 0.25f, 0.48f)
                        )
                    );
                }
            }

            return wanted;
        }

        /// <summary>
        /// The most level plot for a house: beside a road that is not steep there, away from water and other roads, needing the least earth
        /// moved. Null if the distance asked for has none.
        /// </summary>
        public static BuildingFactory.Site? FindPlot(Wanted wanted, WorldBuild build, List<BuildingFactory.Site> taken)
        {
            List<Run> roads = build.Roads;
            HeightField ground = build.Ground;
            Zones road = build.Road;
            ProximityGrid water = build.WaterNear;
            Rect core = build.Core;
            BuildingFactory.Site? best = null;
            float bestScore = 9f;
            foreach (Run r in roads)
            {
                if (r.Way.bridge || r.Way.width < 3f || r.Way.cls is "path" or "steps" or "track")
                {
                    continue;
                }

                for (int i = 8; i < r.Count - 8; i += 2)
                {
                    if (!r.Inside[i - 8] || !r.Inside[i + 8])
                    {
                        continue;
                    }

                    float away = Vector2.Distance(r.P[i], wanted.Near);
                    if (away < wanted.From || away > wanted.To)
                    {
                        continue;
                    }

                    float grade = Mathf.Abs(r.H[i + 8] - r.H[i - 8]) / Mathf.Max(1f, Vector2.Distance(r.P[i + 8], r.P[i - 8]));
                    if (grade > 0.09f)
                    {
                        continue;
                    }

                    Vector2 along = (r.P[i + 1] - r.P[i - 1]).normalized;
                    Vector2 across = new Vector2(-along.y, along.x);
                    foreach (float side in new[] { 1f, -1f })
                    {
                        Vector2 toRoad = -across * side;
                        Vector2 p = r.P[i] - toRoad * (r.Way.width * 0.5f + BesideRoad + Gate);
                        Vector2 right = new Vector2(toRoad.y, -toRoad.x);
                        float level = r.H[i] + 0.1f;
                        float moved = 0f;
                        int n = 0;
                        bool clear = true;
                        for (float x = -HalfWidth; x <= HalfWidth && clear; x += 2f)
                        {
                            for (float z = -Back; z <= Gate && clear; z += 2f)
                            {
                                Vector2 q = p + right * x + toRoad * z;
                                if (
                                    q.x < core.xMin + 14f
                                    || q.y < core.yMin + 14f
                                    || q.x > core.xMax - 14f
                                    || q.y > core.yMax - 14f
                                    || water.Distance(q) < 9f
                                )
                                {
                                    clear = false;
                                    break;
                                }
                                int cx = Mathf.RoundToInt(q.x / ground.Cx);
                                int cz = Mathf.RoundToInt(q.y / ground.Cz);
                                if (z < Gate - 1.5f && road.Covers(cz, cx, 0.3f))
                                {
                                    clear = false;
                                    break;
                                }
                                moved += Mathf.Abs(ground.Sample(q) - level);
                                n++;
                            }
                        }

                        if (!clear || taken.Exists(s => Vector2.Distance(s.P, p) < 34f))
                        {
                            continue;
                        }

                        float score = moved / n * 2f + grade * 20f + away * 0.004f;
                        if (score >= bestScore)
                        {
                            continue;
                        }

                        bestScore = score;
                        best = new BuildingFactory.Site
                        {
                            P = p,
                            Yaw = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg,
                            PadHeight = level,
                            Width = 9f,
                            Depth = 9f,
                            Seed = 7,
                            Home = wanted,
                        };
                    }
                }
            }
            return best;
        }

        /// <summary>Levels the whole plot, not just the ground under the house.</summary>
        public static void StampPlot(HeightField ground, ProximityGrid houses, BuildingFactory.Site site, float near)
        {
            Quaternion turn = Quaternion.Euler(0f, site.Yaw, 0f);
            for (float x = -HalfWidth + 1f; x <= HalfWidth - 1f + 0.01f; x += 3.5f)
            {
                for (float z = -Back + 1f; z <= Gate + 0.01f; z += 3f)
                {
                    Vector3 off = turn * new Vector3(x, 0f, z);
                    var q = new Vector2(site.P.x + off.x, site.P.y + off.z);
                    ground.Stamp(q, site.PadHeight, 3f, 6f);
                    houses.Stamp(q, near);
                }
            }
        }

        public static House Create(BuildingFactory.Site site, Transform parent)
        {
            Wanted wanted = site.Home.Value;
            string tag = wanted.Name.Replace(" ", "");
            var mats = new Dictionary<string, Material>
            {
                ["Paint"] = MaterialLibrary.Pbr("M_Home_Paint_" + tag, "PaintedPlaster", 2.5f, wanted.Paint, 0.6f),
                ["Band"] = MaterialLibrary.Pbr("M_Home_Band_" + tag, "PaintedPlaster", 2.5f, wanted.Band, 0.6f),
                ["Inside"] = MaterialLibrary.Pbr("M_Home_Inside_" + tag, "PaintedPlaster", 2.5f, new Color(0.86f, 0.90f, 0.78f), 0.4f),
                ["Floor"] = MaterialLibrary.Plain("M_Home_RedOxide_" + tag, new Color(0.34f, 0.055f, 0.035f), 0.72f),
                ["Roof"] = MaterialLibrary.Pbr("M_Home_Tiles_" + tag, "ClayRoofTiles", 1.6f, new Color(0.96f, 0.80f, 0.74f)),
                ["Wood"] = MaterialLibrary.Pbr("M_Home_Wood_" + tag, "WoodDoor", 1.1f, new Color(0.58f, 0.42f, 0.30f)),
                ["Laterite"] = MaterialLibrary.Pbr("M_Home_Laterite_" + tag, "Laterite", 2f, new Color(0.95f, 0.80f, 0.72f)),
                ["Concrete"] = MaterialLibrary.Pbr("M_Home_Concrete_" + tag, "WornConcrete", 2.5f, new Color(0.80f, 0.79f, 0.76f)),
                ["Glass"] = MaterialLibrary.Glass("M_Home_Glass_" + tag, new Color(0.55f, 0.66f, 0.68f, 0.28f)),
                ["Iron"] = MaterialLibrary.Plain("M_Home_Iron_" + tag, new Color(0.42f, 0.44f, 0.45f), 0.4f, 0.6f),
                ["Steel"] = MaterialLibrary.Plain("M_Home_Steel_" + tag, new Color(0.78f, 0.79f, 0.80f), 0.85f, 1f),
                ["Brass"] = MaterialLibrary.Plain("M_Home_Brass_" + tag, new Color(0.78f, 0.56f, 0.22f), 0.8f, 1f),
                ["Sheet"] = MaterialLibrary.Plain("M_Home_Sheet_" + tag, new Color(0.86f, 0.36f, 0.10f), 0.15f),
                ["Pillow"] = MaterialLibrary.Plain("M_Home_Pillow_" + tag, new Color(0.90f, 0.86f, 0.78f), 0.12f),
                ["Plastic"] = MaterialLibrary.Plain("M_Home_Plastic_" + tag, new Color(0.62f, 0.05f, 0.05f), 0.55f),
                ["Dark"] = MaterialLibrary.Plain("M_Home_Dark_" + tag, new Color(0.03f, 0.03f, 0.032f), 0.45f),
                ["White"] = MaterialLibrary.Plain("M_Home_White_" + tag, new Color(0.90f, 0.90f, 0.87f), 0.35f),
                ["Screen"] = MaterialLibrary.Plain("M_Home_Screen_" + tag, new Color(0.012f, 0.013f, 0.016f), 0.92f),
                ["Cloth"] = MaterialLibrary.Plain("M_Home_Cloth_" + tag, new Color(0.12f, 0.22f, 0.52f), 0.1f),
                ["Green"] = MaterialLibrary.Plain("M_Home_Green_" + tag, new Color(0.20f, 0.36f, 0.30f), 0.5f, 0.3f),
            };
            foreach (string indoors in new[] { "Floor", "Inside", "Wood", "Sheet", "Dark", "Screen", "Plastic" })
            {
                mats[indoors].SetFloat("_EnvironmentReflections", 0f);
                mats[indoors].EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            } // the only reflection there is, is of the sky, and there is none indoors
            var home = new GameObject("Home (" + wanted.Name + ")");
            home.transform.SetParent(parent, false);
            home.transform.SetPositionAndRotation(new Vector3(site.P.x, site.PadHeight, site.P.y), Quaternion.Euler(0f, site.Yaw, 0f));
            GameObject Part(string file, string name, Vector3 at, bool still)
            {
                var model = MaterialLibrary.Load<GameObject>(Dir + file + ".fbx");
                Mesh mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                Material[] slots = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    slots[i] = mats[slots[i].name];
                }

                var pivot = new GameObject(name);
                pivot.transform.SetParent(home.transform, false);
                pivot.transform.localPosition = at;
                var go = new GameObject("Mesh") { isStatic = still };
                go.transform.SetParent(pivot.transform, false);
                go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // exported with its front towards -Z, like the vehicles
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = slots;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                return pivot;
            }
            Transform Point(string name, Vector3 at, float yaw)
            {
                var p = new GameObject(name).transform;
                p.SetParent(home.transform, false);
                p.localPosition = at;
                p.localRotation = Quaternion.Euler(0f, yaw, 0f);
                return p;
            }
            Part("SM_Building_Home_A", "House", Vector3.zero, true);
            Part("SM_Building_Home_A_Furniture", "Furniture", Vector3.zero, true);
            Transform door = Part("SM_Building_Home_A_Door", "Door", new Vector3(-2.2f, 0.45f, 3.4f), false).transform;
            // A tube light in each room: indoors only the lamp and the windows give light.
            foreach (
                Vector3 at in new[] { new Vector3(-1.7f, 2.75f, 1.4f), new Vector3(2.7f, 2.75f, 1.0f), new Vector3(-1.7f, 2.75f, -2.0f) }
            )
            {
                Light lamp = Point("Lamp", at, 0f).gameObject.AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.range = 6.5f;
                lamp.intensity = 5f;
                lamp.color = new Color(1f, 0.95f, 0.86f);
                lamp.shadows = LightShadows.None;
            }
            var house = home.AddComponent<House>();
            house.Configure(
                wanted.Name,
                wanted.Price,
                door,
                Point("Inside", new Vector3(-1.7f, 0.5f, 2.1f), 0f),
                Point("Outside", new Vector3(-1.7f, 0.5f, 4.5f), 0f),
                Point("Bed", new Vector3(2.0f, 0.5f, 2.0f), 90f),
                Point("Parking", new Vector3(2.9f, 0.75f, 8.6f), 0f)
            );
            return house;
        }
    }
}
