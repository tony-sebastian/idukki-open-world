using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadNetwork
    {
        sealed class Bends
        {
            readonly List<Run> _runs;
            readonly int _passes;
            readonly float _most;
            Vector2[][] _from;
            List<List<(int run, int idx)>> _meets;
            HashSet<(int, int)> _meeting;
            float[][] _may;

            public Bends(List<Run> runs, int passes, float most)
            {
                _runs = runs;
                _passes = passes;
                _most = most;
            }

            public void Run()
            {
                Remember();
                FindMeetings();
                HowFarEachMayMove();
                MoveAll();
            }

            void Remember()
            {
                _from = new Vector2[_runs.Count][];
                for (int r = 0; r < _runs.Count; r++)
                {
                    _from[r] = _runs[r].P.ToArray();
                }
            }

            void FindMeetings()
            {
                var shared = new Dictionary<(int, int), List<(int run, int idx)>>();
                for (int r = 0; r < _runs.Count; r++)
                {
                    for (int i = 0; i < _runs[r].Count; i++)
                    {
                        if (_runs[r].IsNode[i])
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
                    bool several = false;
                    foreach (var n in l)
                    {
                        several |= n.run != l[0].run;
                    }

                    if (several)
                    {
                        _meets.Add(l);
                    }
                }
                _meeting = new HashSet<(int, int)>();
                foreach (var l in _meets)
                {
                    foreach (var n in l)
                    {
                        _meeting.Add(n);
                    }
                }
            }

            void HowFarEachMayMove()
            {
                // Hairpins drawn on the map as a corner may move more, until a lorry could get round: the inside of the bend keeps a radius of its own.
                _may = new float[_runs.Count][];
                for (int r = 0; r < _runs.Count; r++)
                {
                    _may[r] = new float[_runs[r].Count];
                    System.Array.Fill(_may[r], _most);
                }
            }

            void MoveAll()
            {
                for (int pass = 0; pass < _passes + Hairpin; pass++)
                {
                    if (pass >= _passes && (pass - _passes) % 8 == 0)
                    {
                        LetHairpinsMove();
                    }

                    var next = new Vector2[_runs.Count][];
                    for (int r = 0; r < _runs.Count; r++)
                    {
                        List<Vector2> p = _runs[r].P;
                        next[r] = p.ToArray();
                        for (int i = 1; i + 1 < p.Count; i++)
                        {
                            if (!_meeting.Contains((r, i)))
                            {
                                next[r][i] =
                                    _from[r][i]
                                    + Vector2.ClampMagnitude(
                                        Vector2.Lerp(p[i], (p[i - 1] + p[i + 1]) * 0.5f, 0.5f) - _from[r][i],
                                        _may[r][i]
                                    );
                            }
                        }
                    }
                    // Where roads meet, the bigger road's curve decides; a road that only ends there follows.
                    foreach (var meet in _meets)
                    {
                        MoveMeeting(next, meet);
                    }
                    for (int r = 0; r < _runs.Count; r++)
                    {
                        for (int i = 0; i < _runs[r].Count; i++)
                        {
                            _runs[r].P[i] = next[r][i];
                        }
                    }
                }
            }

            void MoveMeeting(Vector2[][] next, List<(int run, int idx)> meet)
            {
                Vector2 sum = Vector2.zero;
                Vector2 first = _from[meet[0].run][meet[0].idx];
                Vector2 now = _runs[meet[0].run].P[meet[0].idx];
                float weight = 0f;
                float widest = 0f;
                foreach (var (r, _) in meet)
                {
                    widest = Mathf.Max(widest, _runs[r].Way.width);
                }

                int ways = 0;
                foreach (var (r, i) in meet)
                {
                    if (_runs[r].Way.width > widest - 0.1f)
                    {
                        foreach (int k in new[] { i - 1, i + 1 })
                        {
                            if (k >= 0 && k < _runs[r].Count)
                            {
                                sum += _runs[r].P[k];
                                weight++;
                                ways++;
                            }
                        }
                    }
                }

                Vector2 at = ways == 2 ? first + Vector2.ClampMagnitude(Vector2.Lerp(now, sum / weight, 0.5f) - first, _most) : now;
                foreach (var (r, i) in meet)
                {
                    next[r][i] = at;
                }
            }

            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f));

            void LetHairpinsMove()
            {
                for (int r = 0; r < _runs.Count; r++)
                {
                    List<Vector2> p = _runs[r].P;
                    float least = _runs[r].Way.width * 0.5f + 3f;
                    for (int i = 2; i + 2 < p.Count; i++)
                    {
                        if (Radius(p[i - 2], p[i], p[i + 2]) < least)
                        {
                            for (int k = Mathf.Max(0, i - 7); k <= Mathf.Min(p.Count - 1, i + 7); k++)
                            {
                                _may[r][k] = Mathf.Max(_may[r][k], Mathf.Lerp(5.5f, _most, Mathf.Abs(k - i) / 8f));
                            }
                        }
                    }
                }
            }

            static float Radius(Vector2 a, Vector2 b, Vector2 c)
            {
                float area = Mathf.Abs((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x));
                return area < 1e-4f ? 1e4f : (b - a).magnitude * (c - b).magnitude * (a - c).magnitude / (2f * area);
            }
        }
    }
}
