using System;
using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class VegetationPlanter
    {
        sealed class TreePlanting
        {
            const float TreeCell = 7.5f;
            const float ShrubCell = 3.6f;
            readonly WorldBuild _build;
            readonly List<VegetationFactory.Prototype> _vegetation;
            HeightField _ground;
            TreeList _planter;
            Field[] _fields;
            List<(BuildingFactory.Site site, bool pepper)> _gardens;

            public TreePlanting(WorldBuild build, List<VegetationFactory.Prototype> vegetation)
            {
                _build = build;
                _vegetation = vegetation;
            }

            public int Run()
            {
                PlantTheTrees();
                PlantTheShrubs();
                PlantHoldings();
                return PlantFrontGardens();
            }

            void PlantTheTrees()
            {
                _ground = _build.Ground;
                _planter = new TreeList(_build, _vegetation);
                _fields = _build.Plan.Region.fields ?? System.Array.Empty<Field>();

                // Behind two houses of three a holding of his own: pepper on its trees, or cardamom.
                _gardens = new List<(BuildingFactory.Site site, bool pepper)>();
                foreach (BuildingFactory.Site s in _build.Sites)
                {
                    if (!s.Shop && s.Landmark == null && !s.Home.HasValue && Mathf.Abs(s.Seed) % 3 != 2)
                    {
                        _gardens.Add((s, Mathf.Abs(s.Seed) % 3 == 0));
                    }
                }

                for (float z = _build.Core.yMin - TreeCell * 0.5f; z < _build.Core.yMax + TreeCell; z += TreeCell)
                {
                    for (float x = _build.Core.xMin - TreeCell * 0.5f; x < _build.Core.xMax + TreeCell; x += TreeCell)
                    {
                        PlantTree(x, z);
                    }
                }
            }

            void PlantTree(float x, float z)
            {
                float px = x + (_planter.Chance() - 0.5f) * TreeCell * 0.9f;
                float pz = z + (_planter.Chance() - 0.5f) * TreeCell * 0.9f;
                var p = new Vector2(px, pz);
                byte cover = _build.CoverAt(p);
                float density =
                    cover == LandCoverClass.Trees ? 0.62f
                    : cover == LandCoverClass.BuiltUp ? 0.16f
                    : 0.08f;
                if (_planter.Chance() > density)
                {
                    return;
                }

                float house = _build.HouseNear.Distance(p);
                if (
                    _planter.OnRoad(p, 2.4f)
                    || _build.SignNear.Distance(p) < 5f
                    || _build.WaterNear.Distance(p) < 5.5f
                    || house < 11f
                    || _ground.SlopeDegrees(p) > 56f
                )
                {
                    return;
                }

                if (_build.Hidden is { } hidden && Vector2.Distance(p, hidden) < HiddenPlantation.Clearing || InField(p) || InGarden(p, 2f))
                {
                    return;
                }

                string kind = Kind(_build, _planter, p, house, cover, _ground.Sample(p) + _build.Plan.Region.minHeight);
                bool solid = _build.RoadNear.Distance(p) < 16f; // only trees a vehicle can reach need a collider
                _planter.Add(
                    solid && !kind.StartsWith("Plant", StringComparison.Ordinal) && !kind.StartsWith("Shrub", StringComparison.Ordinal)
                        ? kind + "_Solid"
                        : kind,
                    p,
                    0.80f,
                    1.30f
                );
            }

            void PlantTheShrubs()
            {
                for (float z = _build.Core.yMin - ShrubCell * 0.5f; z < _build.Core.yMax + ShrubCell; z += ShrubCell)
                {
                    for (float x = _build.Core.xMin - ShrubCell * 0.5f; x < _build.Core.xMax + ShrubCell; x += ShrubCell)
                    {
                        float px = x + (_planter.Chance() - 0.5f) * ShrubCell;
                        float pz = z + (_planter.Chance() - 0.5f) * ShrubCell;
                        var p = new Vector2(px, pz);
                        if (_build.RoadNear.Distance(p) > 34f || _planter.Chance() > 0.55f || InField(p) || InGarden(p, 1f))
                        {
                            continue;
                        }

                        if (
                            _planter.OnRoad(p, 1.3f)
                            || _build.SignNear.Distance(p) < 3f
                            || _build.WaterNear.Distance(p) < 4f
                            || _build.HouseNear.Distance(p) < 9f
                            || _ground.SlopeDegrees(p) > 50f
                        )
                        {
                            continue;
                        }
                        // Under the trees coffee in some holdings, cardamom in the others.
                        _planter.Add(
                            TerrainBuilder.Noise(p.x + _build.Shift.x + 700f, p.y + _build.Shift.y + 700f, 90f, 41f) > 0.60f
                                ? "Shrub_Coffee_A"
                                : "Shrub_Cardamom_A",
                            p,
                            0.65f,
                            1.15f
                        );
                    }
                }
            }

            void PlantHoldings()
            {
                foreach (Field f in _fields)
                {
                    PlantField(_build, _planter, f);
                }

                foreach (var garden in _gardens)
                {
                    KitchenGarden(_build, _planter, garden.site, garden.pepper);
                }

                TeaGardens(_build, _planter);
                if (_build.Hidden is { } spot)
                {
                    HiddenPlantation.Plant(_build, spot, (kind, p) => _planter.Add(kind, p, 0.75f, 1.2f), _planter.Chance);
                }
            }

            int PlantFrontGardens()
            {
                // Gardens: crotons by the wall, a bougainvillea at one corner, bananas behind the kitchen.
                foreach (BuildingFactory.Site site in _build.Sites)
                {
                    if (site.Shop || site.Landmark != null)
                    {
                        continue;
                    }

                    var turn = Quaternion.Euler(0f, site.Yaw, 0f);
                    float w = site.Width * 0.5f;
                    float d = site.Depth * 0.5f;
                    if (site.Home.HasValue)
                    {
                        continue;
                    }

                    void Put(string kind, float x, float z, float small, float large)
                    {
                        Vector3 o = turn * new Vector3(x + (_planter.Chance() - 0.5f) * 0.8f, 0f, z + (_planter.Chance() - 0.5f) * 0.8f);
                        var p = new Vector2(site.P.x + o.x, site.P.y + o.z);
                        if (!_planter.OnRoad(p, 1.4f) && _build.WaterNear.Distance(p) > 3f && _build.SignNear.Distance(p) > 4f)
                        {
                            _planter.Add(kind, p, small, large);
                        }
                    }
                    float side = _planter.Chance() < 0.5f ? 1f : -1f;
                    for (int i = 0; i < 5; i++)
                    {
                        if (_planter.Chance() < 0.7f)
                        {
                            Put("Shrub_Croton_A", side * (w + 1.0f), d + 2.2f - i * 1.3f, 0.8f, 1.3f);
                        }
                    }

                    if (_planter.Chance() < 0.55f)
                    {
                        Put("Shrub_Bougainvillea_A", -side * (w + 1.9f), d + 1.6f, 0.8f, 1.25f);
                    }

                    if (_planter.Chance() < 0.6f)
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            Put("Plant_Banana_A", side * (w * 0.6f - i * 2.4f), -d - 3.2f, 0.75f, 1.15f);
                        }
                    }
                }
                return _planter.Finish();
            }

            bool InField(Vector2 p)
            {
                foreach (Field f in _fields)
                {
                    if (f.Has(p + _build.Shift, 1.5f))
                    {
                        return true;
                    }
                }

                return false;
            }

            bool InGarden(Vector2 p, float beyond)
            {
                foreach (var (s, _) in _gardens)
                {
                    if ((s.P - p).sqrMagnitude > 40f * 40f)
                    {
                        continue;
                    }

                    Vector3 q = Quaternion.Euler(0f, -s.Yaw, 0f) * new Vector3(p.x - s.P.x, 0f, p.y - s.P.y);
                    if (
                        Mathf.Abs(q.x) < GardenHalf + beyond
                        && q.z < -s.Depth * 0.5f - 4f + beyond
                        && q.z > -s.Depth * 0.5f - 4f - GardenLong - beyond
                    )
                    {
                        return true;
                    }
                }
                return false;
            }
        }
    }
}
