using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    public sealed partial class WorldPlan
    {
        sealed class Cutting
        {
            readonly WorldPlan _worldPlan;
            readonly int _tx;
            readonly int _tz;
            readonly MakeWindow _make;
            float _size;
            Vector2 _shift;
            WorldWindow _build;
            Dictionary<(int run, int idx), (int run, int idx)> _road;

            public Cutting(WorldPlan worldPlan, int tx, int tz, MakeWindow make)
            {
                _worldPlan = worldPlan;
                _tx = tx;
                _tz = tz;
                _make = make;
            }

            public WorldWindow Run()
            {
                ReadGround();
                return CutCrossingsAndJunctions();
            }

            void ReadGround()
            {
                float tile = _worldPlan.Region.tile;
                _size = tile + 2f * Margin;
                int cells = Mathf.RoundToInt(tile / WorldWindow.CellSize);
                int res = cells + 2 * Mathf.RoundToInt(Margin / WorldWindow.CellSize) + 1;
                double ox = _tx * (double)tile - Margin;
                double oz = _tz * (double)tile - Margin;
                var h = new float[res, res];
                Strips.Rows(res, z =>
                {
                    for (int x = 0; x < res; x++)
                    {
                        h[z, x] = _worldPlan.Region.Ground(ox + x * WorldWindow.CellSize, oz + z * WorldWindow.CellSize);
                    }
                });
                int n = Mathf.RoundToInt(_size / 10f);
                var cover = new byte[n, n];
                Strips.Rows(n, z =>
                {
                    for (int x = 0; x < n; x++)
                    {
                        cover[z, x] = _worldPlan.Region.Cover(ox + (x + 0.5) * _size / n, oz + (z + 0.5) * _size / n);
                    }
                });
                _shift = new Vector2((float)ox, (float)oz);
                _build = _make(_worldPlan, _tx, _tz, _shift, new HeightField(h, _size, _size), cover);
                _road = Cut(_worldPlan.Roads, _worldPlan._roadsIn, _build.Roads);
                Cut(_worldPlan.Waters, _worldPlan._watersIn, _build.Waters);
            }

            WorldWindow CutCrossingsAndJunctions()
            {
                foreach (Crossing c in _worldPlan.Crossings)
                {
                    if (_road.TryGetValue((c.Run, c.Start), out var a) && _road.TryGetValue((c.Run, c.End), out var b) && a.run == b.run)
                    {
                        _build.Crossings.Add(
                            new Crossing
                            {
                                Run = a.run,
                                Start = a.idx,
                                End = b.idx,
                                WaterLevel = c.WaterLevel,
                                River = c.River,
                            }
                        );
                    }
                }

                if (_worldPlan._junctionsIn.TryGetValue((_tx, _tz), out var near))
                {
                    foreach (int j in near)
                    {
                        Junction g = _worldPlan.Junctions[j];
                        Vector2 p = g.P - _shift;
                        if (p.x < 6f || p.y < 6f || p.x > _size - 6f || p.y > _size - 6f)
                        {
                            continue;
                        }

                        var nodes = new List<(int, int)>();
                        foreach (var node in g.Nodes)
                        {
                            if (_road.TryGetValue(node, out var at))
                            {
                                nodes.Add(at);
                            }
                        }

                        if (nodes.Count > 0)
                        {
                            _build.Junctions.Add(
                                new Junction
                                {
                                    P = p,
                                    H = g.H,
                                    Width = g.Width,
                                    Nodes = nodes,
                                }
                            );
                        }
                    }
                }

                RoadPlanner.Surfaces(_build);
                return _build;
            }

            // The stretches of each run inside the window, and where each of their samples went.
            Dictionary<(int run, int idx), (int run, int idx)> Cut(List<Run> all, Dictionary<(int, int), List<int>> index, List<Run> into)
            {
                var went = new Dictionary<(int, int), (int, int)>();
                if (!index.TryGetValue((_tx, _tz), out var here))
                {
                    return went;
                }

                foreach (int r in here)
                {
                    Run g = all[r];
                    Run part = null;
                    float gone = 0f;
                    for (int i = 0; i < g.Count; i++)
                    {
                        if (i > 0)
                        {
                            gone += Vector2.Distance(g.P[i], g.P[i - 1]);
                        }

                        Vector2 p = g.P[i] - _shift;
                        if (
                            p.x <= 1f
                            || p.y <= 1f
                            || p.x >= _size - 1f
                            || p.y >= _size - 1f
                            || (all == _worldPlan.Waters && _worldPlan.Region.Lakes.Inside(g.P[i].x, g.P[i].y) > 1)
                        )
                        {
                            part = null;
                            continue;
                        } // out in a lake there is no river to be seen
                        if (part == null)
                        {
                            part = new Run
                            {
                                Way = g.Way,
                                Gone = gone % 12f,
                                Bed = g.Bed == null ? null : new List<float>(),
                            };
                            into.Add(part);
                        }
                        part.P.Add(p);
                        part.H.Add(g.H[i]);
                        part.Bed?.Add(g.Bed[i]);
                        part.IsNode.Add(g.IsNode[i]);
                        part.Inside.Add(p.x > 3f && p.y > 3f && p.x < _size - 3f && p.y < _size - 3f);
                        went[(r, i)] = (into.Count - 1, part.Count - 1);
                    }
                }
                return went;
            }
        }
    }
}
