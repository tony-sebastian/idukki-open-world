using System.Collections.Generic;
using Idukki.Editor.Art;
using Idukki.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class HomeFactory
    {
        sealed class HomeWork
        {
            readonly BuildingFactory.Site _site;
            readonly Transform _parent;
            Wanted _wanted;
            Dictionary<string, Material> _mats;
            GameObject _home;

            public HomeWork(BuildingFactory.Site site, Transform parent)
            {
                _site = site;
                _parent = parent;
            }

            public House Run()
            {
                MakeMaterials();
                return BuildHome();
            }

            void MakeMaterials()
            {
                _wanted = _site.Home.Value;
                string tag = _wanted.Name.Replace(" ", "");
                _mats = new Dictionary<string, Material>
                {
                    ["Paint"] = MaterialLibrary.InTheRain(
                        "M_Home_Paint_" + tag,
                        "PaintedPlaster",
                        2.5f,
                        Surfaces.OldPaint(_wanted.Paint),
                        true
                    ),
                    ["Band"] = MaterialLibrary.InTheRain(
                        "M_Home_Band_" + tag,
                        "PaintedPlaster",
                        2.5f,
                        Surfaces.OldPaint(_wanted.Band),
                        true
                    ),
                    ["Inside"] = MaterialLibrary.Pbr("M_Home_Inside_" + tag, "PaintedPlaster", 2.5f, new Color(0.86f, 0.90f, 0.78f), 0.4f),
                    ["Floor"] = MaterialLibrary.Plain("M_Home_RedOxide_" + tag, new Color(0.34f, 0.055f, 0.035f), 0.72f),
                    ["Roof"] = MaterialLibrary.Pbr("M_Home_Tiles_" + tag, "ClayRoofTiles", 1.6f, Surfaces.ClayTiles),
                    ["Wood"] = MaterialLibrary.Pbr("M_Home_Wood_" + tag, "WoodDoor", 1.1f, Surfaces.Wood),
                    ["Laterite"] = MaterialLibrary.InTheRain(
                        "M_Home_Laterite_" + tag,
                        "Laterite",
                        2f,
                        Surfaces.LateriteBlocks,
                        false,
                        0.95f
                    ),
                    ["Concrete"] = MaterialLibrary.Pbr("M_Home_Concrete_" + tag, "WornConcrete", 2.5f, Surfaces.Concrete),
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
                foreach ((string cloth, float worn) in new[] { ("Sheet", 0.9f), ("Pillow", 0.7f), ("Cloth", 0.6f) })
                {
                    WornCloth.Creased(_mats[cloth], Vector2.one, worn); // shapes of MeshBuilder carry their metres
                }
                foreach (string indoors in new[] { "Floor", "Inside", "Wood", "Sheet", "Dark", "Screen", "Plastic" })
                {
                    _mats[indoors].SetFloat("_EnvironmentReflections", 0f);
                    _mats[indoors].EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                } // the only reflection there is, is of the sky, and there is none indoors
            }

            House BuildHome()
            {
                _home = new GameObject("Home (" + _wanted.Name + ")");
                _home.transform.SetParent(_parent, false);
                _home.transform.SetPositionAndRotation(
                    new Vector3(_site.P.x, _site.PadHeight, _site.P.y),
                    Quaternion.Euler(0f, _site.Yaw, 0f)
                );
                Part("SM_Building_Home_A", "House", Vector3.zero, true);
                Part("SM_Building_Home_A_Furniture", "Furniture", Vector3.zero, true);
                Transform door = Part("SM_Building_Home_A_Door", "Door", new Vector3(-2.2f, 0.45f, 3.4f), false).transform;
                // A tube light in each room: indoors only the lamp and the windows give light.
                foreach (
                    Vector3 at in new[]
                    {
                        new Vector3(-1.7f, 2.75f, 1.4f),
                        new Vector3(2.7f, 2.75f, 1.0f),
                        new Vector3(-1.7f, 2.75f, -2.0f),
                    }
                )
                {
                    Light lamp = Point("Lamp", at, 0f).gameObject.AddComponent<Light>();
                    lamp.type = LightType.Point;
                    lamp.range = 6.5f;
                    lamp.intensity = 5f;
                    lamp.color = new Color(1f, 0.95f, 0.86f);
                    lamp.shadows = LightShadows.None;
                }
                var house = _home.AddComponent<House>();
                house.Configure(
                    _wanted.Name,
                    _wanted.Price,
                    door,
                    Point("Inside", new Vector3(-1.7f, 0.5f, 2.1f), 0f),
                    Point("Outside", new Vector3(-1.7f, 0.5f, 4.5f), 0f),
                    Point("Bed", new Vector3(2.0f, 0.5f, 2.0f), 90f),
                    Point("Parking", new Vector3(2.9f, 0.75f, 8.6f), 0f)
                );
                return house;
            }

            GameObject Part(string file, string name, Vector3 at, bool still)
            {
                var model = MaterialLibrary.Load<GameObject>(Dir + file + ".fbx");
                Mesh mesh = model.GetComponentInChildren<MeshFilter>().sharedMesh;
                Material[] slots = model.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                for (int i = 0; i < slots.Length; i++)
                {
                    slots[i] = _mats[slots[i].name];
                }

                var pivot = new GameObject(name);
                pivot.transform.SetParent(_home.transform, false);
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
                p.SetParent(_home.transform, false);
                p.localPosition = at;
                p.localRotation = Quaternion.Euler(0f, yaw, 0f);
                return p;
            }
        }
    }
}
