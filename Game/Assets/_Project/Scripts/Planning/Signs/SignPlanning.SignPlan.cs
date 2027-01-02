using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Planning
{
    public static partial class SignPlanning
    {
        sealed partial class SignPlan
        {
            readonly WorldPlan _plan;
            List<Run> _roads;
            List<Junction> _junctions;
            Dictionary<int, List<(int idx, int junction)>> _on;
            List<Arm> _arms;
            List<int>[] _outOf;
            List<int>[] _into;
            List<Goal> _goals;

            public SignPlan(WorldPlan plan)
            {
                _plan = plan;
            }

            public List<Sign> Run()
            {
                WhatLiesOnWhichRoad();
                FindArms();
                WhichArmsLeadWhere();
                FindGoals();
                return PlaceSigns();
            }

            void WhatLiesOnWhichRoad()
            {
                _roads = _plan.Roads;
                _junctions = _plan.Junctions;
                _on = new Dictionary<int, List<(int idx, int junction)>>();
                for (int j = 0; j < _junctions.Count; j++)
                {
                    foreach ((int run, int idx) in _junctions[j].Nodes)
                    {
                        if (!_on.TryGetValue(run, out var l))
                        {
                            _on[run] = l = new List<(int, int)>();
                        }

                        l.Add((idx, j));
                    }
                }
            }

            void FindArms()
            {
                _arms = new List<Arm>();
                _outOf = new List<int>[_junctions.Count];
                for (int j = 0; j < _outOf.Length; j++)
                {
                    _outOf[j] = new List<int>();
                }
                foreach (var pair in _on)
                {
                    ArmsOf(pair);
                }
            }

            void ArmsOf(KeyValuePair<int, List<(int idx, int junction)>> pair)
            {
                Run r = _roads[pair.Key];
                var l = pair.Value;
                l.Sort();
                for (int k = 0; k < l.Count; k++)
                {
                    BothWays(pair, r, l, k);
                    if (k == 0 && l[k].idx > 0)
                    {
                        Add(
                            new Arm
                            {
                                From = l[k].junction,
                                Run = pair.Key,
                                Sample = l[k].idx,
                                Step = -1,
                                Length = Between(0, l[k].idx, r),
                            }
                        );
                    }

                    if (k == l.Count - 1 && l[k].idx < r.Count - 1)
                    {
                        Add(
                            new Arm
                            {
                                From = l[k].junction,
                                Run = pair.Key,
                                Sample = l[k].idx,
                                Step = 1,
                                Length = Between(l[k].idx, r.Count - 1, r),
                            }
                        );
                    }
                }
            }

            void BothWays(KeyValuePair<int, List<(int idx, int junction)>> pair, Run r, List<(int idx, int junction)> l, int k)
            {
                if (k + 1 < l.Count)
                {
                    float m = Between(l[k].idx, l[k + 1].idx, r);
                    Add(
                        new Arm
                        {
                            From = l[k].junction,
                            To = l[k + 1].junction,
                            Run = pair.Key,
                            Sample = l[k].idx,
                            Step = 1,
                            Length = m,
                        }
                    );
                    Add(
                        new Arm
                        {
                            From = l[k + 1].junction,
                            To = l[k].junction,
                            Run = pair.Key,
                            Sample = l[k + 1].idx,
                            Step = -1,
                            Length = m,
                        }
                    );
                }
            }

            static float Between(int a, int b, Run r)
            {
                float m = 0f;
                for (int i = a; i < b; i++)
                {
                    m += Vector2.Distance(r.P[i], r.P[i + 1]);
                }

                return m;
            }

            void WhichArmsLeadWhere()
            {
                _into = new List<int>[_junctions.Count];
                for (int j = 0; j < _into.Length; j++)
                {
                    _into[j] = new List<int>();
                }

                for (int a = 0; a < _arms.Count; a++)
                {
                    if (_arms[a].To >= 0)
                    {
                        _into[_arms[a].To].Add(a);
                    }
                }
            }

            void FindGoals()
            {
                _goals = new List<Goal>();
                HashSet<string> lettered = _plan.Lettered;
                var said = new HashSet<string>();
                foreach (string kind in new[] { "town", "village", "hamlet" })
                {
                    foreach (Place p in _plan.Region.places)
                    {
                        FindGoal(p, kind, lettered, said);
                    }
                }
            }

            void FindGoal(Place p, string kind, HashSet<string> lettered, HashSet<string> said)
            {
                if (p.kind != kind || !lettered.Contains(p.name) || !said.Add(p.name))
                {
                    return;
                }

                var g = new Goal
                {
                    Name = p.name,
                    Rank =
                        kind == "town" ? 0
                        : kind == "village" ? 1
                        : 2,
                    Reach =
                        kind == "town" ? 30000f
                        : kind == "village" ? 9000f
                        : 5000f,
                    Out = new int[_junctions.Count],
                    Far = new float[_junctions.Count],
                };
                var cost = new float[_junctions.Count];
                for (int j = 0; j < cost.Length; j++)
                {
                    cost[j] = float.MaxValue;
                    g.Out[j] = -1;
                }
                // The arms that pass the place: from their junction it is so far along them.
                var at = new Vector2(p.x, p.z);
                var open = new SortedSet<(float, int)>();
                float nearest;
                int run,
                    sample;
                NearestRoad(at, out nearest, out run, out sample);
                if (run < 0 || nearest > 500f * 500f)
                {
                    return;
                }

                for (int a = 0; a < _arms.Count; a++)
                {
                    PassesThePlace(a, run, sample, cost, open, g);
                }
                Spread(g, cost, open);
                _goals.Add(g);
            }

            void Spread(Goal g, float[] cost, SortedSet<(float, int)> open)
            {
                while (open.Count > 0)
                {
                    (float c, int j) = open.Min;
                    open.Remove(open.Min);
                    foreach (int a in _into[j])
                    {
                        Arm arm = _arms[a];
                        float n = c + Effort(arm);
                        if (n >= cost[arm.From])
                        {
                            continue;
                        }

                        open.Remove((cost[arm.From], arm.From));
                        cost[arm.From] = n;
                        g.Far[arm.From] = g.Far[j] + arm.Length;
                        g.Out[arm.From] = a;
                        open.Add((n, arm.From));
                    }
                }
            }

            void PassesThePlace(int a, int run, int sample, float[] cost, SortedSet<(float, int)> open, Goal g)
            {
                Arm arm = _arms[a];
                if (arm.Run != run || (sample - arm.Sample) * arm.Step < 0)
                {
                    return;
                }

                float along = Mathf.Abs(sample - arm.Sample) * RoadNetwork.Step;
                if (along > arm.Length + 4f)
                {
                    return;
                }

                if (along < cost[arm.From])
                {
                    open.Remove((cost[arm.From], arm.From));
                    cost[arm.From] = along;
                    g.Far[arm.From] = along;
                    g.Out[arm.From] = a;
                    open.Add((along, arm.From));
                }
            }

            void NearestRoad(Vector2 at, out float nearest, out int run, out int sample)
            {
                nearest = float.MaxValue;
                run = -1;
                sample = 0;
                for (int r = 0; r < _roads.Count; r++)
                {
                    if (_roads[r].Way.width < 3.9f)
                    {
                        continue;
                    }

                    for (int i = 0; i < _roads[r].Count; i += 3)
                    {
                        float d = (_roads[r].P[i] - at).sqrMagnitude;
                        if (d < nearest)
                        {
                            nearest = d;
                            run = r;
                            sample = i;
                        }
                    }
                }
            }

            void Add(Arm a)
            {
                if (a.To == a.From || a.Length < 6f)
                {
                    return;
                }

                _outOf[a.From].Add(_arms.Count);
                _arms.Add(a);
            }

            // For every place: the way to it from every junction, found outwards from the place. A narrow lane counts for more than its length, so signs keep
            // to good roads.
            float Effort(Arm a) =>
                a.Length
                * (
                    _roads[a.Run].Way.width >= 5.4f ? 1f
                    : _roads[a.Run].Way.width >= SignedRoad ? 1.25f
                    : 2.2f
                );
        }
    }
}
