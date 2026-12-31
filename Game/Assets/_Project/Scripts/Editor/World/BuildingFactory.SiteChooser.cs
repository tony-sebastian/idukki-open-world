using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BuildingFactory
    {
        sealed partial class SiteChooser
        {
            const float FromSeam = 26f; // a pad shapes the ground round it, and the next tile knows nothing of it
            readonly WorldBuild _build;
            readonly int _seed;
            readonly List<Site> _homes;
            List<Run> _roads;
            HeightField _hf;
            float[,] _roadDist;
            float[,] _roadFlat;
            ProximityGrid _water;
            Rect _core;
            List<(Vector2 at, float reach)> _villages;
            System.Random _rnd;
            List<Site> _sites;
            int _tried;
            int _full;
            int _steep;
            int _road;

            public SiteChooser(WorldBuild build, int seed, List<Site> homes)
            {
                _build = build;
                _seed = seed;
                _homes = homes;
            }

            public List<Site> Run()
            {
                BuildingsOfTheMap();
                FacesOfTheJunctions();
                AlongTheRoads();
                return Tell();
            }

            void AlongTheRoads()
            {
                foreach (Run r in _roads)
                {
                    AlongOneRoad(r);
                }
            }

            void AlongOneRoad(World.Run r)
            {
                if (r.Way.bridge || r.Way.cls is "path" or "steps" or "track")
                {
                    return;
                }

                float next = R(10, 40);
                float dist = 0;
                for (int i = 2; i < r.Count - 2; i++)
                {
                    dist += RoadNetwork.Step;
                    if (dist < next || !r.Inside[i])
                    {
                        continue;
                    }

                    float outside = Outside(r.P[i]);
                    bool shop = outside < 1f && r.Way.width >= 4.5f;
                    Vector2 dir = (r.P[i + 1] - r.P[i - 1]).normalized;
                    Vector2 normal = new Vector2(-dir.y, dir.x);
                    for (int sideIndex = 0; sideIndex < (shop ? 2 : 1); sideIndex++)
                    {
                        BuildBeside(shop, sideIndex, r, i, normal);
                    }
                    dist = 0;
                    next = shop ? R(9, 13) : (outside < 3f ? R(28, 55) : R(60, 150));
                }
            }

            void BuildBeside(bool shop, int sideIndex, World.Run r, int i, Vector2 normal)
            {
                float side = shop ? (sideIndex == 0 ? 1 : -1) : (_rnd.Next(2) == 0 ? 1 : -1);
                float width = shop ? R(6.5f, 10.5f) : R(7.5f, 11f);
                float depth = shop ? 5f : R(6f, 8f);
                float setback = r.Way.width * 0.5f + (shop ? 2.2f : R(6f, 12f)) + depth * 0.5f + (shop ? 0f : 2.4f);
                Vector2 p = r.P[i] + normal * side * setback;
                float ground = _hf.Sample(p);
                if (shop)
                {
                    _tried++;
                }

                if (!Free(p, shop ? width * 0.5f + 5.5f : 20f))
                {
                    if (shop)
                    {
                        _full++;
                    }

                    return;
                }
                if (Mathf.Abs(ground - r.H[i]) > (shop ? 2.2f : 4.5f))
                {
                    if (shop)
                    {
                        _steep++;
                    }

                    return;
                }
                Vector2 face = -normal * side;
                if (shop)
                {
                    _road++;
                }

                if (shop && !OffTheRoad(p, Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg, width, depth))
                {
                    return;
                }

                _sites.Add(
                    new Site
                    {
                        P = p,
                        Yaw = Mathf.Atan2(face.x, face.y) * Mathf.Rad2Deg,
                        PadHeight = r.H[i] + Mathf.Clamp(ground - r.H[i], shop ? -0.1f : -0.8f, shop ? 0.25f : 1.8f),
                        Width = width,
                        Depth = depth,
                        Shop = shop,
                        Seed = _rnd.Next(),
                        Storeys = Storeys(p, shop, _rnd.Next(97)),
                    }
                );
            }

            List<Site> Tell()
            {
                if (_tried > 0)
                {
                    Debug.Log(
                        $"IDUKKI_SHOPS {_build.SceneName}: {_sites.FindAll(s => s.Shop).Count} chosen; of {_tried} places along the roads {_full} not "
                            + $"free, {_steep} too steep, {_road} looked at against the road"
                    );
                }

                return _sites;
            }

            // Floors: a town builds upwards, most of all in its middle; elsewhere one house in five has an upper floor.
            int Storeys(Vector2 p, bool shop, int n)
            {
                float town = 99f;
                float village = 99f;
                foreach (var (at, reach) in _villages)
                {
                    float d = Vector2.Distance(at, p) / reach;
                    if (reach > 400f)
                    {
                        town = Mathf.Min(town, d);
                    }
                    else
                    {
                        village = Mathf.Min(village, d);
                    }
                }
                n %= 10;
                if (town < 0.7f)
                {
                    return n < 4 ? 3
                        : n < 9 ? 2
                        : 1;
                }

                if (town < 1.8f)
                {
                    return n < 1 && shop ? 3
                        : n < 6 ? 2
                        : 1;
                }

                return
                    n
                    < (
                        village < 1f ? 4
                        : shop ? 1
                        : 2
                    )
                    ? 2
                    : 1;
            }

            // How far into the country a point is: under 1 in the bazaar of a village or town, 3 where the last of its houses stand.
            float Outside(Vector2 p)
            {
                float o = 99f;
                foreach (var (at, reach) in _villages)
                {
                    o = Mathf.Min(o, Vector2.Distance(at, p) / reach);
                }

                return o;
            }

            bool Free(Vector2 p, float clearance)
            {
                if (
                    p.x < _core.xMin + FromSeam
                    || p.y < _core.yMin + FromSeam
                    || p.x > _core.xMax - FromSeam
                    || p.y > _core.yMax - FromSeam
                )
                {
                    return false;
                }

                int x = Mathf.RoundToInt(p.x / _hf.Cx);
                int z = Mathf.RoundToInt(p.y / _hf.Cz);
                if (_roadDist[z, x] != float.MaxValue && _roadDist[z, x] < _roadFlat[z, x] + 1.5f)
                {
                    return false;
                }

                if (_water.Distance(p) < 8f || _hf.SlopeDegrees(p) > 21f)
                {
                    return false;
                }

                foreach (var s in _sites)
                {
                    if (
                        Vector2.Distance(s.P, p)
                        < (s.Home.HasValue ? Mathf.Max(clearance, 24f) : clearance + Mathf.Max(0f, s.Width * 0.5f - 4.5f))
                    )
                    {
                        return false;
                    }
                }

                return true;
            }

            // A shop's steps and awning stay off the tar, at a bend too: its front corners are looked at, not only its middle.
            bool OffTheRoad(Vector2 p, float yaw, float w, float depth)
            {
                var turn = Quaternion.Euler(0f, yaw, 0f);
                foreach (float x in new[] { -0.5f, 0f, 0.5f })
                {
                    Vector3 o = turn * new Vector3(x * (w + 0.4f), 0f, depth * 0.5f + 1.95f);
                    var c = new Vector2(p.x + o.x, p.y + o.z);
                    foreach (Run r in _roads)
                    {
                        float keep = r.Way.width * 0.5f + 0.1f;
                        for (int i = 0; i < r.Count; i++)
                        {
                            if ((r.P[i] - c).sqrMagnitude < keep * keep)
                            {
                                return false;
                            }
                        }
                    }
                }
                foreach (Junction j in _build.Junctions)
                {
                    if (j.Nodes.Count > 0 && Vector2.Distance(j.P, p) < j.Width * 0.5f + depth * 0.5f + 1.9f)
                    {
                        return false;
                    }
                }
                // The mouth of a junction is wider than the roads that meet in it.
                foreach (JunctionPatch patch in _build.Patches)
                {
                    if (Vector2.Distance(patch.Centre, p) < patch.Reach + w * 0.5f + 4f)
                    {
                        foreach (float x in new[] { -0.5f, -0.25f, 0f, 0.25f, 0.5f })
                        {
                            Vector3 o = turn * new Vector3(x * (w + 0.4f), 0f, depth * 0.5f + 1.7f);
                            var c = new Vector2(p.x + o.x, p.y + o.z);
                            foreach ((Vector2 q, float _) in patch.Ground)
                            {
                                if ((q - c).sqrMagnitude < 1.3f * 1.3f)
                                {
                                    return false;
                                }
                            }
                        }
                    }
                }

                return true;
            }

            float R(float a, float b) => a + (float)_rnd.NextDouble() * (b - a);
        }
    }
}
