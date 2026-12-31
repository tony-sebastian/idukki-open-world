using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadNetwork
    {
        sealed class GradeLimit
        {
            readonly List<Run> _runs;
            List<List<(int run, int idx)>> _meets;

            public GradeLimit(List<Run> runs)
            {
                _runs = runs;
            }

            public float Run()
            {
                FindMeetings();
                return MeetInTheMiddle();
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

            float MeetInTheMiddle()
            {
                float[][] below = Envelope(1f);
                float[][] above = Envelope(-1f);
                float largest = 0f;
                int points = 0;
                int far = 0;
                for (int r = 0; r < _runs.Count; r++)
                {
                    for (int i = 0; i < _runs[r].Count; i++)
                    {
                        float h = 0.5f * (below[r][i] - above[r][i]);
                        points++;
                        if (Mathf.Abs(h - _runs[r].H[i]) > 3f)
                        {
                            far++;
                        }

                        largest = Mathf.Max(largest, Mathf.Abs(h - _runs[r].H[i]));
                        _runs[r].H[i] = h;
                    }
                }

                Debug.Log($"IDUKKI_GRADES {far} of {points} road points moved more than 3 m, the most {largest:0.0} m");
                return largest;
            }

            static (int, int) Key(Vector2 p) => (Mathf.RoundToInt(p.x * 4f), Mathf.RoundToInt(p.y * 4f));

            // sign +1: the lowest heights that still reach every neighbour; -1: the highest (the same walk upside down).
            float[][] Envelope(float sign)
            {
                var h = new float[_runs.Count][];
                for (int r = 0; r < _runs.Count; r++)
                {
                    h[r] = _runs[r].H.ToArray();
                    if (sign < 0f)
                    {
                        for (int i = 0; i < h[r].Length; i++)
                        {
                            h[r][i] = -h[r][i];
                        }
                    }
                }
                for (int pass = 0; pass < 400; pass++)
                {
                    bool moved = false;
                    moved = RollBothWays(h, moved);
                    moved = KeepMeetingsLevel(h, moved);
                    if (!moved)
                    {
                        break;
                    }
                }
                return h;
            }

            bool KeepMeetingsLevel(float[][] h, bool moved)
            {
                foreach (var meet in _meets)
                {
                    float low = float.MaxValue;
                    foreach (var (r, i) in meet)
                    {
                        low = Mathf.Min(low, h[r][i]);
                    }

                    foreach (var (r, i) in meet)
                    {
                        if (h[r][i] > low + 1e-4f)
                        {
                            h[r][i] = low;
                            moved = true;
                        }
                    }
                }

                return moved;
            }

            bool RollBothWays(float[][] h, bool moved)
            {
                for (int r = 0; r < _runs.Count; r++)
                {
                    float grade = SteepestGrade(_runs[r].Way);
                    float[] a = h[r];
                    for (int i = 1; i < a.Length; i++)
                    {
                        float most = a[i - 1] + grade * Vector2.Distance(_runs[r].P[i], _runs[r].P[i - 1]);
                        if (a[i] > most + 1e-4f)
                        {
                            a[i] = most;
                            moved = true;
                        }
                    }
                    for (int i = a.Length - 2; i >= 0; i--)
                    {
                        float most = a[i + 1] + grade * Vector2.Distance(_runs[r].P[i], _runs[r].P[i + 1]);
                        if (a[i] > most + 1e-4f)
                        {
                            a[i] = most;
                            moved = true;
                        }
                    }
                }

                return moved;
            }
        }
    }
}
