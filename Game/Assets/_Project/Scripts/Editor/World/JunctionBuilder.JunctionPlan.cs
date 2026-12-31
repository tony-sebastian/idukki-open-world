using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class JunctionBuilder
    {
        sealed class JunctionPlan
        {
            readonly List<Run> _runs;
            readonly List<Junction> _junctions;
            readonly bool[][] _overWater;
            Dictionary<(int, int), int> _owner;
            List<Arm> _arms;
            int[] _group;
            Dictionary<int, List<Arm>> _members;
            Dictionary<(int, int, int), Arm> _at;
            List<JunctionPatch> _patches;
            int _left;
            List<System.Func<System.Action>> _work;

            public bool[][] Taken { get; private set; }

            public JunctionPlan(List<Run> runs, List<Junction> junctions, bool[][] overWater)
            {
                _runs = runs;
                _junctions = junctions;
                _overWater = overWater;
            }

            public List<JunctionPatch> Run()
            {
                WhoOwnsWhichPoint();
                FindTheArms();
                JoinTheNear();
                CutTheArms();
                ShareAnEnd();
                PlanTheSheets();
                MakeTheSheets();
                return _patches;
            }

            void WhoOwnsWhichPoint()
            {
                Taken = new bool[_runs.Count][];
                for (int r = 0; r < _runs.Count; r++)
                {
                    Taken[r] = new bool[_runs[r].Count];
                }

                _owner = new Dictionary<(int, int), int>();
                for (int j = 0; j < _junctions.Count; j++)
                {
                    if (_junctions[j].Nodes != null)
                    {
                        foreach (var node in _junctions[j].Nodes)
                        {
                            _owner[node] = j;
                        }
                    }
                }
            }

            void FindTheArms()
            {
                _arms = new List<Arm>();
                for (int j = 0; j < _junctions.Count; j++)
                {
                    if (_junctions[j].Nodes == null)
                    {
                        continue;
                    }

                    foreach (var (run, idx) in _junctions[j].Nodes)
                    {
                        foreach (int step in new[] { 1, -1 })
                        {
                            Run r = _runs[run];
                            var arm = new Arm
                            {
                                Junction = j,
                                Run = run,
                                Node = idx,
                                Step = step,
                                Half = r.Way.width * 0.5f,
                            };
                            while (arm.Most < Longest)
                            {
                                int n = idx + step * (arm.Most + 1);
                                if (n < 0 || n >= r.Count || !r.Inside[n])
                                {
                                    break;
                                }

                                arm.Most++;
                                arm.Metres += Vector2.Distance(r.P[n], r.P[n - step]);
                                if (r.IsNode[n] && _owner.TryGetValue((run, n), out int far))
                                {
                                    arm.FarJunction = far;
                                    break;
                                }
                            }
                            if (arm.Most > 0)
                            {
                                _arms.Add(arm);
                            }
                        }
                    }
                }
            }

            void JoinTheNear()
            {
                // Junctions close together along a road become one.
                _group = new int[_junctions.Count];
                for (int j = 0; j < _group.Length; j++)
                {
                    _group[j] = j;
                }
                foreach (Arm a in _arms)
                {
                    if (a.FarJunction >= 0 && a.FarJunction != a.Junction && a.Metres <= Close)
                    {
                        _group[Find(a.Junction)] = Find(a.FarJunction);
                    }
                }

                foreach (Arm a in _arms)
                {
                    a.Inner = a.FarJunction >= 0 && a.Metres <= Close && Find(a.FarJunction) == Find(a.Junction);
                }

                _members = new Dictionary<int, List<Arm>>();
                foreach (Arm a in _arms)
                {
                    int g = Find(a.Junction);
                    if (!_members.TryGetValue(g, out var list))
                    {
                        _members[g] = list = new List<Arm>();
                    }

                    list.Add(a);
                }
            }

            void CutTheArms()
            {
                // Cut each outward arm at the first sample where the rounding of its corners is over too.
                foreach (Arm a in _arms)
                {
                    a.Cut = a.Most;
                    if (a.Inner)
                    {
                        continue;
                    }

                    Run r = _runs[a.Run];
                    List<Arm> mine = _members[Find(a.Junction)];
                    for (int k = 2; k <= a.Most; k++)
                    {
                        Vector2 p = r.P[a.Node + a.Step * k];
                        bool clear = true;
                        foreach (Arm b in mine)
                        {
                            if (b == a)
                            {
                                continue;
                            }

                            bool on = Continues(_runs, a, b);
                            if (on)
                            {
                                continue; // the road carrying on through is not a neighbour
                            }

                            if (
                                DistanceToPath(p, _runs[b.Run], b.Node, b.Step, b.Most)
                                < a.Half + b.Half + 2f * Radius(2f * Mathf.Min(a.Half, b.Half), 2f * Mathf.Max(a.Half, b.Half))
                            )
                            {
                                clear = false;
                                break;
                            }
                        }
                        if (clear)
                        {
                            a.Cut = k;
                            break;
                        }
                    }
                }
            }

            void ShareAnEnd()
            {
                // Two separate junctions on one road whose cuts would cross meet halfway and share that end.
                _at = new Dictionary<(int, int, int), Arm>();
                foreach (Arm a in _arms)
                {
                    _at[(a.Run, a.Node, a.Step)] = a;
                }

                foreach (Arm a in _arms)
                {
                    if (a.Step != 1 || a.Inner || a.FarJunction < 0)
                    {
                        continue;
                    }

                    int far = a.Node + a.Most;
                    if (!_at.TryGetValue((a.Run, far, -1), out Arm b) || b.Inner)
                    {
                        continue;
                    }

                    if (a.Node + a.Cut >= far - b.Cut)
                    {
                        int middle = (a.Node + far) / 2;
                        if (middle == a.Node)
                        {
                            middle++;
                        }

                        a.Cut = middle - a.Node;
                        b.Cut = far - middle;
                        if (b.Cut == 0)
                        {
                            b.Cut = 1;
                        }

                        a.Shared = b.Shared = true;
                    }
                }
            }

            void PlanTheSheets()
            {
                _patches = new List<JunctionPatch>();
                _left = 0;
                _work = new List<System.Func<System.Action>>();
                foreach (var entry in _members)
                {
                    List<Arm> mine = entry.Value;
                    int outward = LeadOut(mine);

                    if (outward < 2)
                    {
                        _left++;
                        continue;
                    }
                    var patch = new JunctionPatch { Junction = entry.Key };
                    float narrow = float.MaxValue;
                    float wide = 0f;
                    for (int j = 0; j < _junctions.Count; j++)
                    {
                        if (Find(j) == entry.Key)
                        {
                            patch.Members.Add(j);
                        }
                    }

                    TakeItsRoads(mine, patch, ref narrow, ref wide);
                    List<Leg> legs = LegsOf(mine);
                    if (
                        !string.IsNullOrEmpty(Trace)
                        && legs.Exists(l => _runs[l.Run].Way.id.ToString(CultureInfo.InvariantCulture) == Trace)
                    )
                    {
                        foreach (Leg l in legs)
                        {
                            Debug.Log(
                                $"IDUKKI_LEG run {l.Run} way {_runs[l.Run].Way.id} out {l.Out} cut {l.CutAt} of {l.P.Length} half {l.Half} from {l.P[0]} h "
                                    + $"{l.H[0]:0.00} to {l.P[l.P.Length - 1]} h {l.H[l.H.Length - 1]:0.00} at {l.Cut}"
                            );
                        }
                    }

                    float round = Radius(narrow, wide);
                    _work.Add(() => Sheet(patch, legs, round));
                    _patches.Add(patch);
                    foreach (Arm a in mine)
                    {
                        for (int k = 1; k < (a.Inner ? a.Most : a.Cut); k++)
                        {
                            Taken[a.Run][a.Node + a.Step * k] = true;
                        }
                    }

                    JunctionsUnderIt(patch);
                }
            }

            void JunctionsUnderIt(JunctionPatch patch)
            {
                foreach (int j in patch.Members)
                {
                    foreach (var (run, idx) in _junctions[j].Nodes)
                    {
                        bool every = true;
                        foreach (int step in new[] { 1, -1 })
                        {
                            int n = idx + step;
                            if (n >= 0 && n < _runs[run].Count && _runs[run].Inside[n] && !_at.ContainsKey((run, idx, step)))
                            {
                                every = false;
                            }
                        }
                        if (every)
                        {
                            Taken[run][idx] = true;
                        }
                    }
                }
            }

            List<Leg> LegsOf(List<Arm> mine)
            {
                var legs = new List<Leg>();
                foreach (Arm a in mine)
                {
                    if (a.Inner && a.Step == -1 && mine.Exists(x => x.Inner && x.Run == a.Run && x.Step == 1 && x.Node + x.Most == a.Node))
                    {
                        continue; // a link between two nodes, already there from its other end
                    }

                    legs.Add(MakeLeg(_runs, a, _overWater));
                }

                return legs;
            }

            static void TakeItsRoads(List<Arm> mine, JunctionPatch patch, ref float narrow, ref float wide)
            {
                foreach (Arm a in mine)
                {
                    if (!patch.Roads.Contains(a.Run))
                    {
                        patch.Roads.Add(a.Run);
                    }

                    narrow = Mathf.Min(narrow, 2f * a.Half);
                    wide = Mathf.Max(wide, 2f * a.Half);
                }
            }

            static int LeadOut(List<Arm> mine)
            {
                int outward = 0;
                foreach (Arm a in mine)
                {
                    if (!a.Inner)
                    {
                        outward++;
                    }
                }

                return outward;
            }

            void MakeTheSheets()
            {
                // The arithmetic of all sheets on all cores; the meshes, which are Unity's, one after another.
                var finish = new System.Action[_work.Count];
                Strips.Rows(_work.Count, k => finish[k] = _work[k]());
                foreach (System.Action done in finish)
                {
                    done();
                }

                Debug.Log($"IDUKKI_JUNCTION_BUILD {_patches.Count} sheets for {_junctions.Count} junctions; {_left} at the edge have none");
            }

            int Find(int x)
            {
                while (_group[x] != x)
                {
                    x = _group[x] = _group[_group[x]];
                }

                return x;
            }
        }
    }
}
