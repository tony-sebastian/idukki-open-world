using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class BuildingFactory
    {
        sealed partial class SiteChooser
        {
            void BuildingsOfTheMap()
            {
                _roads = _build.Roads;
                _hf = _build.Ground;
                _roadDist = _build.Road.Distance;
                _roadFlat = _build.Road.Flat;
                _water = _build.WaterNear;
                _core = _build.Core;
                _villages = new List<(Vector2 at, float reach)>();
                foreach (var v in _build.Plan.Villages)
                {
                    _villages.Add((_build.Local(v.at), v.reach));
                }
                _rnd = new System.Random(_seed);
                _sites = new List<Site>(_homes);
                // Buildings the map has: where they really stand and about as large, facing the nearest road.
                foreach (Building b in _build.Plan.Region.buildings)
                {
                    TakeFromTheMap(b);
                }
            }

            void TakeFromTheMap(Building b)
            {
                Vector2 p,
                    size;
                MeasureOnTheMap(b, out p, out size);
                if (size.x < 3.5f || size.y < 3.5f || !Free(p, 7f + Mathf.Max(size.x, size.y) * 0.5f))
                {
                    return;
                }

                float nearest = 45f;
                Vector2 toRoad = Vector2.zero;
                float roadHeight = 0f;
                NearestRoadTo(p, ref nearest, ref toRoad, ref roadHeight);

                if (toRoad == Vector2.zero)
                {
                    toRoad = new Vector2(0f, -1f);
                }

                bool shop = nearest < 15f && Outside(p) < 1f;
                if (shop && nearest > 5.2f)
                {
                    p += toRoad * (nearest - 4.9f);
                    nearest = 4.9f;
                } // a bazaar stands at the road, not behind a yard
                float ground = _hf.Sample(p);
                float pad = nearest < 45f ? roadHeight + Mathf.Clamp(ground - roadHeight, -1.5f, 2.5f) : ground;
                if (nearest < 14f && Mathf.Abs(ground - roadHeight) > 4f)
                {
                    return;
                }

                float w = Mathf.Clamp(Mathf.Max(size.x, size.y), 6.5f, 13f);
                float depth = shop ? 5f : Mathf.Clamp(Mathf.Min(size.x, size.y), 6f, 9f);
                float yaw = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg;
                if (shop)
                {
                    for (int back = 0; back < 5 && !OffTheRoad(p, yaw, w, depth); back++)
                    {
                        p -= toRoad * 0.7f;
                        nearest += 0.7f;
                    } // set back a little if its steps would stand on the tar
                }

                if (
                    nearest < depth * 0.5f + (shop ? 1.9f : 3.4f)
                    || (shop && (!OffTheRoad(p, yaw, w, depth) || !Free(p, 7f + Mathf.Max(size.x, size.y) * 0.5f)))
                )
                {
                    return;
                }

                StandOnTheMap(b, p, toRoad, shop, pad, w, depth);
            }

            void StandOnTheMap(Building b, Vector2 p, Vector2 toRoad, bool shop, float pad, float w, float depth)
            {
                _sites.Add(
                    new Site
                    {
                        P = p,
                        Yaw = Mathf.Atan2(toRoad.x, toRoad.y) * Mathf.Rad2Deg,
                        PadHeight = pad,
                        Width = w,
                        Depth = depth,
                        Shop = shop,
                        Seed = (int)(b.id & 0x7fffffff),
                        Storeys = Mathf.Max(Mathf.Min(b.levels, 3), Storeys(p, shop, (int)(b.id % 97))),
                    }
                );
            }

            void MeasureOnTheMap(Building b, out Vector2 p, out Vector2 size)
            {
                Vector2 low = new Vector2(float.MaxValue, float.MaxValue);
                Vector2 high = -low;
                for (int k = 0; k + 1 < b.pts.Length; k += 2)
                {
                    var c = _build.Local(new Vector2(b.pts[k], b.pts[k + 1]));
                    low = Vector2.Min(low, c);
                    high = Vector2.Max(high, c);
                }
                p = (low + high) * 0.5f;
                size = high - low;
            }

            void NearestRoadTo(Vector2 p, ref float nearest, ref Vector2 toRoad, ref float roadHeight)
            {
                foreach (Run r in _roads)
                {
                    for (int i = 1; i < r.Count - 1; i++)
                    {
                        float d = Vector2.Distance(r.P[i], p) - r.Way.width * 0.5f;
                        if (d < nearest)
                        {
                            nearest = d;
                            toRoad = (r.P[i] - p).normalized;
                            roadHeight = r.H[i];
                        }
                    }
                }
            }

            void FacesOfTheJunctions()
            {
                // What gives a junction its face, before the shops along the road take the places: Bazaar says what, here it finds room beside the road.
                // Every village has its shelter where the bus stops, junction or not; the other junctions get what falls to them.
                foreach (var village in _build.Plan.Villages)
                {
                    Vector2 middle = _build.Local(village.at);
                    if (Outside(middle) <= 0.9f)
                    {
                        Landmark(middle, 0f, 90f, "Shed");
                    }
                }

                foreach (Junction j in _build.Junctions)
                {
                    if (
                        j.Nodes.Count == 0
                        || j.Width < 4.2f
                        || Outside(j.P) > 0.9f
                        || _sites.Exists(s => s.Landmark != null && Vector2.Distance(s.P, j.P) < 110f)
                    )
                    {
                        continue;
                    }

                    Landmark(j.P, j.Width * 0.6f + 6f, 34f, Bazaar.LandmarkOf(j.P + _build.Shift));
                }
                _tried = 0;
                _full = 0;
                _steep = 0;
                _road = 0;
            }

            void Landmark(Vector2 middle, float from, float to, string face)
            {
                bool done = false;
                foreach (Run r in _roads)
                {
                    if (r.Way.bridge || r.Way.cls is "path" or "steps" or "track")
                    {
                        continue;
                    }

                    for (int i = 2; i < r.Count - 2 && !done; i++)
                    {
                        float away = Vector2.Distance(r.P[i], middle);
                        if (away < from || away > to || !r.Inside[i])
                        {
                            continue;
                        }

                        Vector2 dir = (r.P[i + 1] - r.P[i - 1]).normalized;
                        Vector2 normal = new Vector2(-dir.y, dir.x);
                        foreach (float side in new[] { 1f, -1f })
                        {
                            Vector2 p = r.P[i] + normal * side * (r.Way.width * 0.5f + 3.1f);
                            float ground = _hf.Sample(p);
                            if (
                                !Free(p, 8.5f)
                                || Mathf.Abs(ground - r.H[i]) > 1.2f
                                || _build.Junctions.Exists(o => Vector2.Distance(o.P, p) < o.Width * 0.6f + 4f)
                            )
                            {
                                continue;
                            }

                            Vector2 face2 = -normal * side;
                            _sites.Add(
                                new Site
                                {
                                    P = p,
                                    Yaw = Mathf.Atan2(face2.x, face2.y) * Mathf.Rad2Deg,
                                    PadHeight = r.H[i] + Mathf.Clamp(ground - r.H[i], -0.05f, 0.15f),
                                    Width = 4.6f,
                                    Depth = 2.6f,
                                    Landmark = face,
                                    Seed = _rnd.Next(),
                                    Storeys = 1,
                                }
                            );
                            done = true;
                            break;
                        }
                    }
                    if (done)
                    {
                        break;
                    }
                }
            }
        }
    }
}
