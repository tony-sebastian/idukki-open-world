using System.Collections.Generic;
using Idukki.Planning;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class MapBaker
    {
        sealed class NamesOnTheMap
        {
            readonly WorldPlan _plan;
            List<MapNames.Entry> _names;
            HashSet<string> _said;

            public NamesOnTheMap(WorldPlan plan)
            {
                _plan = plan;
            }

            public MapNames.Entry[] Run()
            {
                ImportantOnes();
                PlacesAndSights();
                return RoadsAndRivers();
            }

            void ImportantOnes()
            {
                _names = new List<MapNames.Entry>();
                _said = new HashSet<string>();
                foreach (Place p in _plan.Region.places)
                {
                    if (p.kind == "town")
                    {
                        Important(p.name, new Vector2(p.x, p.z), 0f);
                    }
                }

                if (_plan.Region.dams != null)
                {
                    foreach (Dam d in _plan.Region.dams)
                    {
                        Vector2 middle = Vector2.zero;
                        int n = d.pts.Length / 2;
                        for (int i = 0; i < n; i++)
                        {
                            middle += d.P(i);
                        }

                        Important(d.name, middle / n, 0f);
                    }
                }

                if (OffRoadTrail.Laid.Length > 1)
                {
                    Important("Off-road track", OffRoadTrail.Laid[0], 0.05f);
                }

                foreach (Place p in _plan.Region.places)
                {
                    if (
                        p.kind is "attraction" or "viewpoint"
                        && p.x > 0f
                        && p.z > 0f
                        && p.x < _plan.Region.SizeX
                        && p.z < _plan.Region.SizeZ
                    )
                    {
                        Important(p.name, new Vector2(p.x, p.z), 0.05f);
                    }
                }

                if (_plan.Hidden is { } hidden)
                {
                    _names.Add(
                        new MapNames.Entry
                        {
                            Name = "Hidden plantation",
                            At = Scene(hidden + new Vector2(0f, -19f)),
                            What = MapNames.Kind.Hidden,
                            Weight = 99f,
                        }
                    );
                }
            }

            void PlacesAndSights()
            {
                foreach (string kind in new[] { "town", "village", "hamlet", "suburb", "locality", "neighbourhood", "poi" })
                {
                    foreach (Place p in _plan.Region.places)
                    {
                        if (p.kind == kind && WorldRegion.IsPlaceName(p) && !string.IsNullOrEmpty(p.name) && _said.Add(p.name))
                        {
                            _names.Add(
                                new MapNames.Entry
                                {
                                    Name = p.name,
                                    At = Scene(new Vector2(p.x, p.z)),
                                    What = MapNames.Kind.Place,
                                    Weight =
                                        kind == "town" ? 0f
                                        : kind == "village" ? 0.05f
                                        : kind == "hamlet" ? 0.075f
                                        : 0.14f,
                                }
                            );
                        }
                    }
                }

                foreach (Place p in _plan.Region.places)
                {
                    if (
                        p.kind
                            is "attraction"
                                or "place_of_worship"
                                or "hospital"
                                or "school"
                                or "college"
                                or "library"
                                or "townhall"
                                or "bus_station"
                                or "post_office"
                        && !string.IsNullOrEmpty(p.name)
                        && _said.Add(p.name)
                    )
                    {
                        _names.Add(
                            new MapNames.Entry
                            {
                                Name = p.name,
                                At = Scene(new Vector2(p.x, p.z)),
                                What = MapNames.Kind.Spot,
                                Weight = 0.7f,
                            }
                        );
                    }
                }
            }

            MapNames.Entry[] RoadsAndRivers()
            {
                Lines(_plan.Roads, MapNames.Kind.Road, 0.28f);
                Lines(_plan.Waters, MapNames.Kind.Water, 0.2f);
                return _names.ToArray();
            }

            Vector2 Scene(Vector2 p) => p - _plan.Origin;

            // What is highlighted: the towns, the dams, the sights and the off-road track. The plantation is in the list for the checking teleport alone; the
            // map never shows it.
            void Important(string name, Vector2 at, float weight)
            {
                if (!string.IsNullOrEmpty(name) && _said.Add(name))
                {
                    _names.Add(
                        new MapNames.Entry
                        {
                            Name = name,
                            At = Scene(at),
                            What = MapNames.Kind.Important,
                            Weight = weight,
                        }
                    );
                }
            }

            void Lines(List<Run> runs, MapNames.Kind what, float weight)
            {
                var longest = new Dictionary<string, Run>();
                foreach (Run r in runs)
                {
                    if (!string.IsNullOrEmpty(r.Way.name) && (!longest.TryGetValue(r.Way.name, out Run had) || r.Count > had.Count))
                    {
                        longest[r.Way.name] = r;
                    }
                }

                foreach (var pair in longest)
                {
                    Run r = pair.Value;
                    int mid = r.Count / 2;
                    if (r.Count > 120 && r.Inside[mid])
                    {
                        _names.Add(
                            new MapNames.Entry
                            {
                                Name = char.ToUpperInvariant(pair.Key[0]) + pair.Key.Substring(1),
                                At = Scene(r.P[mid]),
                                What = what,
                                Weight = weight,
                            }
                        );
                    }
                }
            }
        }
    }
}
