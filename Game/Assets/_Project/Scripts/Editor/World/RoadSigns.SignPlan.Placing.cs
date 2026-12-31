using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadSigns
    {
        sealed partial class SignPlan
        {
            List<Sign> PlaceSigns()
            {
                var signs = new List<Sign>();
                var taken = new Dictionary<(int, int), List<Sign>>();
                for (int j = 0; j < _junctions.Count; j++)
                {
                    SignsAt(j, taken, signs);
                }
                Debug.Log($"IDUKKI_SIGNS {signs.Count} signs, {_goals.Count} places on them");
                return signs;
            }

            void SignsAt(int j, Dictionary<(int, int), List<Sign>> taken, List<Sign> signs)
            {
                if (_outOf[j].Count < 3)
                {
                    return;
                }

                int good = 0;
                foreach (int a in _outOf[j])
                {
                    if (_roads[_arms[a].Run].Way.width > SignedRoad)
                    {
                        good++;
                    }
                }

                if (good < 2)
                {
                    return;
                }

                foreach (int a in _outOf[j])
                {
                    SignFor(a, j, taken, signs);
                }
            }

            void SignFor(int a, int j, Dictionary<(int, int), List<Sign>> taken, List<Sign> signs)
            {
                Arm by = _arms[a];
                Run r = _roads[by.Run];
                if (r.Way.width < SignedRoad || by.Length < (by.To < 0 ? Before + 10f : NextTooClose))
                {
                    return;
                }

                int s = by.Sample + by.Step * Mathf.RoundToInt(Before / RoadNetwork.Step);
                if (s < 1 || s >= r.Count - 1)
                {
                    return;
                }

                Vector2 way = (r.P[s - by.Step] - r.P[s + by.Step]).normalized;
                Vector2 enter = Direction(r, by.Sample, by.Step) * -1f;
                var sign = new Sign
                {
                    At = r.P[s] + new Vector2(-way.y, way.x) * (r.Way.width * 0.5f + 1.7f),
                    Way = way,
                    HalfRoad = r.Way.width * 0.5f,
                };
                foreach (Turn turn in new[] { Turn.Ahead, Turn.Left, Turn.Right })
                {
                    RowsFor(j, a, enter, turn, sign);
                }
                var turns = new HashSet<Turn>();
                foreach (Row row in sign.Rows)
                {
                    turns.Add(row.Turn);
                }

                if (turns.Count < 2)
                {
                    return; // nothing to choose between
                }

                (int, int) cell;
                bool crowded;
                AnotherNear(taken, sign, out cell, out crowded);

                if (crowded)
                {
                    return;
                }

                if (!taken.TryGetValue(cell, out var list))
                {
                    taken[cell] = list = new List<Sign>();
                }

                list.Add(sign);
                signs.Add(sign);
            }

            static void AnotherNear(Dictionary<(int, int), List<Sign>> taken, Sign sign, out (int, int) cell, out bool crowded)
            {
                cell = (Mathf.FloorToInt(sign.At.x / 40f), Mathf.FloorToInt(sign.At.y / 40f));
                crowded = false;
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (taken.TryGetValue((cell.Item1 + dx, cell.Item2 + dz), out var others))
                        {
                            foreach (Sign other in others)
                            {
                                if ((other.At - sign.At).sqrMagnitude < 30f * 30f && Vector2.Dot(other.Way, sign.Way) > 0f)
                                {
                                    crowded = true;
                                }
                            }
                        }
                    }
                }
            }

            void RowsFor(int j, int a, Vector2 enter, Turn turn, Sign sign)
            {
                Goal near = null;
                Goal town = null;
                foreach (Goal g in _goals)
                {
                    int o = g.Out[j];
                    if (
                        o < 0
                        || o == a
                        || g.Far[j] < 250f
                        || g.Far[j] > g.Reach
                        || TurnOf(enter, Direction(_roads[_arms[o].Run], _arms[o].Sample, _arms[o].Step)) != turn
                    )
                    {
                        continue;
                    }

                    if (
                        g.Rank == 0
                            ? town == null || g.Far[j] < town.Far[j]
                            : near == null || g.Far[j] * (1f + g.Rank * 0.5f) < near.Far[j] * (1f + near.Rank * 0.5f)
                    )
                    {
                        if (g.Rank == 0)
                        {
                            town = g;
                        }
                        else
                        {
                            near = g;
                        }
                    }
                }
                if (near != null && (town == null || near.Far[j] < town.Far[j]))
                {
                    sign.Rows.Add(
                        new Row
                        {
                            Turn = turn,
                            Name = near.Name,
                            Metres = near.Far[j] + Before,
                        }
                    );
                }

                if (town != null)
                {
                    sign.Rows.Add(
                        new Row
                        {
                            Turn = turn,
                            Name = town.Name,
                            Metres = town.Far[j] + Before,
                        }
                    );
                }
            }
        }
    }
}
