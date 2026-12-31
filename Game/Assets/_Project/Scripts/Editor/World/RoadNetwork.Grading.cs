using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadNetwork
    {
        sealed class Grading
        {
            readonly List<Run> _runs;
            readonly List<Crossing> _crossings;
            readonly int _passes;
            readonly float _only;
            bool[][] _rolls;
            bool[][] _fixedAt;
            Dictionary<(int, int), float> _least;
            List<List<(int run, int idx)>> _meets;

            public Grading(List<Run> runs, List<Crossing> crossings, int passes, float only)
            {
                _runs = runs;
                _crossings = crossings;
                _passes = passes;
                _only = only;
            }

            public void Run()
            {
                GetReady();
                FixBridges();
                FindMeetings();
                RollAll();
            }

            void GetReady()
            {
                // With "only": just the places where the slope still changes by more than this from one point to the next, and a few points either side.
                _rolls = new bool[_runs.Count][];
                for (int r = 0; r < _runs.Count; r++)
                {
                    _rolls[r] = new bool[_runs[r].Count];
                    if (_only <= 0f)
                    {
                        System.Array.Fill(_rolls[r], true);
                    }
                }
            }

            void FixBridges()
            {
                _fixedAt = new bool[_runs.Count][];
                for (int r = 0; r < _runs.Count; r++)
                {
                    _fixedAt[r] = new bool[_runs[r].Count];
                }

                _least = new Dictionary<(int, int), float>();
                foreach (Crossing c in _crossings)
                {
                    float ends = Mathf.Min(_runs[c.Run].H[c.Start], _runs[c.Run].H[c.End]);
                    float low = Mathf.Max(c.WaterLevel + DeckHeightAboveWater(c), ends - 0.5f);
                    for (int i = c.Start; i <= c.End; i++)
                    {
                        _fixedAt[c.Run][i] = true;
                        _least[(c.Run, i)] = low;
                    }
                } // a deck bends with the road, but never below its clearance over the water
            }

            void FindMeetings()
            {
                var shared = new Dictionary<(int, int), List<(int run, int idx)>>();
                for (int r = 0; r < _runs.Count; r++)
                {
                    for (int i = 0; i < _runs[r].Count; i++)
                    {
                        if (_runs[r].IsNode[i] || i == 0 || i == _runs[r].Count - 1)
                        {
                            if (!shared.TryGetValue(Key(_runs[r].P[i]), out var l))
                            {
                                shared[Key(_runs[r].P[i])] = l = new List<(int, int)>();
                            }

                            l.Add((r, i));
                        }
                    }
                }

                _meets = new List<List<(int run, int idx)>>();
                foreach (var l in shared.Values)
                {
                    if (l.Count > 1)
                    {
                        _meets.Add(l);
                    }
                }
            }

            void RollAll()
            {
                var next = new float[_runs.Count][];
                for (int r = 0; r < _runs.Count; r++)
                {
                    next[r] = new float[_runs[r].Count];
                }

                for (int pass = 0; pass < _passes; pass++)
                {
                    if (_only > 0f && pass % 10 == 0)
                    {
                        Look(_meets);
                    }

                    RollAlong(next);
                    foreach (var meet in _meets)
                    {
                        if (!meet.Exists(n => _rolls[n.run][n.idx]))
                        {
                            continue;
                        }

                        float sum,
                            weight,
                            now,
                            floor;
                        RollMeeting(meet, out sum, out weight, out now, out floor);
                        float h = Mathf.Max(floor, weight > 0f ? Mathf.Lerp(now, sum / weight, 0.5f) : now);
                        foreach (var (r, i) in meet)
                        {
                            next[r][i] = h;
                        }
                    }
                    for (int r = 0; r < _runs.Count; r++)
                    {
                        for (int i = 0; i < _runs[r].Count; i++)
                        {
                            _runs[r].H[i] = next[r][i];
                        }
                    }
                }
            }

            void RollMeeting(List<(int run, int idx)> meet, out float sum, out float weight, out float now, out float floor)
            {
                sum = 0f;
                weight = 0f;
                now = 0f;
                floor = float.MinValue;
                foreach (var (r, i) in meet)
                {
                    Run a = _runs[r];
                    now += a.H[i] / meet.Count;
                    if (_fixedAt[r][i])
                    {
                        floor = Mathf.Max(floor, _least[(r, i)]);
                    }

                    foreach (int k in new[] { i - 1, i + 1 })
                    {
                        if (k >= 0 && k < a.Count)
                        {
                            float w = a.Way.width / Mathf.Max(0.3f, Vector2.Distance(a.P[i], a.P[k]));
                            sum += w * a.H[k];
                            weight += w;
                        }
                    }
                }
            }

            void RollAlong(float[][] next)
            {
                for (int r = 0; r < _runs.Count; r++)
                {
                    Run a = _runs[r];
                    for (int i = 0; i < a.Count; i++)
                    {
                        next[r][i] = a.H[i];
                        if (i == 0 || i == a.Count - 1 || !_rolls[r][i])
                        {
                            continue;
                        }

                        float before = Mathf.Max(0.05f, Vector2.Distance(a.P[i], a.P[i - 1]));
                        float after = Mathf.Max(0.05f, Vector2.Distance(a.P[i], a.P[i + 1]));
                        next[r][i] = Mathf.Lerp(a.H[i], (a.H[i - 1] * after + a.H[i + 1] * before) / (before + after), 0.5f);
                        if (_fixedAt[r][i])
                        {
                            next[r][i] = Mathf.Max(next[r][i], _least[(r, i)]);
                        }
                    }
                }
            }

            void Look(List<List<(int run, int idx)>> joints)
            {
                const int Around = 5;
                for (int r = 0; r < _runs.Count; r++)
                {
                    Run a = _runs[r];
                    System.Array.Clear(_rolls[r], 0, a.Count);
                    for (int i = 1; i + 1 < a.Count; i++)
                    {
                        float before = Mathf.Max(0.5f, Vector2.Distance(a.P[i], a.P[i - 1]));
                        float after = Mathf.Max(0.5f, Vector2.Distance(a.P[i], a.P[i + 1]));
                        if (Mathf.Abs((a.H[i + 1] - a.H[i]) / after - (a.H[i] - a.H[i - 1]) / before) > _only)
                        {
                            for (int k = Mathf.Max(0, i - Around); k <= Mathf.Min(a.Count - 1, i + Around); k++)
                            {
                                _rolls[r][k] = true;
                            }
                        }
                    }
                }
                foreach (var joint in joints)
                {
                    if (joint.Exists(n => _rolls[n.run][n.idx]))
                    {
                        foreach (var (r, i) in joint)
                        {
                            for (int k = Mathf.Max(0, i - Around); k <= Mathf.Min(_runs[r].Count - 1, i + Around); k++)
                            {
                                _rolls[r][k] = true;
                            }
                        }
                    }
                }
            }

            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f));
        }
    }
}
