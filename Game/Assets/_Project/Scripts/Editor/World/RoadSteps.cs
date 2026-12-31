using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>No step where one road meets another: ends are lifted to the highest, and laid level on the road they join.</summary>
    public static class RoadSteps
    {
        /// <summary>
        /// Roads that meet must meet at one height. Raising a bridge deck can leave the road that ends on its approach standing above
        /// the road it continues into: a step in the tarmac. Wherever points of different roads coincide, the lower ones are brought
        /// up to the highest (a deck never comes down) and each road is eased to its new height over <paramref name="blend"/> points.
        /// Junctions at those places take the same height.
        /// </summary>
        public static void CloseSteps(List<Run> runs, List<Junction> junctions, int blend = 14)
        {
            for (int pass = 0; pass < 4; pass++) // easing one joint can nudge its neighbour
            {
                Dictionary<(int, int), List<(int run, int idx)>> meeting = RoadsMeetingAt(runs);

                bool moved = false;
                foreach (List<(int run, int idx)> group in meeting.Values)
                {
                    if (group.Count < 2)
                    {
                        continue;
                    }

                    float top = LiftToTheTop(runs, group);

                    foreach ((int run, int idx) in group)
                    {
                        Run r = runs[run];
                        float lift = top - r.H[idx];
                        if (lift < 0.005f)
                        {
                            continue;
                        }

                        moved = true;
                        for (int k = -blend; k <= blend; k++)
                        {
                            int i = idx + k;
                            if (i >= 0 && i < r.Count)
                            {
                                r.H[i] += lift * Mathf.SmoothStep(1f, 0f, Mathf.Abs(k) / (float)blend);
                            }
                        }
                    }
                }
                if (!moved)
                {
                    break;
                }
            }
            if (junctions == null)
            {
                return;
            }

            RaiseJunctions(runs, junctions);
        }

        static void RaiseJunctions(List<Run> runs, List<Junction> junctions)
        {
            var highest = new Dictionary<(int, int), float>();
            foreach (Run r in runs)
            {
                for (int i = 0; i < r.Count; i++)
                {
                    if (r.IsNode[i] || i == 0 || i == r.Count - 1)
                    {
                        var key = RoadNetwork.Key(r.P[i]);
                        if (!highest.TryGetValue(key, out float had) || r.H[i] > had)
                        {
                            highest[key] = r.H[i];
                        }
                    }
                }
            }

            for (int j = 0; j < junctions.Count; j++)
            {
                Junction junction = junctions[j];
                float top = junction.H;
                (int kx, int kz) = RoadNetwork.Key(junction.P);
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        if (highest.TryGetValue((kx + dx, kz + dz), out float h))
                        {
                            top = Mathf.Max(top, h);
                        }
                    }
                }

                junction.H = top;
                junctions[j] = junction;
            }
        }

        static float LiftToTheTop(List<Run> runs, List<(int run, int idx)> group)
        {
            float top = float.MinValue;
            foreach ((int run, int idx) in group)
            {
                top = Mathf.Max(top, runs[run].H[idx]);
            }

            return top;
        }

        static Dictionary<(int, int), List<(int run, int idx)>> RoadsMeetingAt(List<Run> runs)
        {
            var meeting = new Dictionary<(int, int), List<(int run, int idx)>>();
            for (int r = 0; r < runs.Count; r++)
            {
                for (int i = 0; i < runs[r].Count; i++)
                {
                    if (runs[r].IsNode[i] || i == 0 || i == runs[r].Count - 1)
                    {
                        if (!meeting.TryGetValue(RoadNetwork.Key(runs[r].P[i]), out var list))
                        {
                            meeting[RoadNetwork.Key(runs[r].P[i])] = list = new List<(int, int)>();
                        }

                        list.Add((r, i));
                    }
                }
            }

            return meeting;
        }

        /// <summary>
        /// A road that ends on another road leaves it from its edge, not from its middle. The tarmac of the road it joins is level
        /// across, so for as far as the ending road is still on that tarmac it stays at one height: the highest it has there
        /// (a bridge deck close to the junction never comes down). Beyond the edge it is eased back to its own line over
        /// <paramref name="blend"/> points. <see cref="CloseSteps"/>, run after this, brings the joined road up to the same height
        /// at the junction. Without this a side road that climbs from the junction has risen a third of a metre by the time it
        /// crosses the main road's edge, and stands on it as a step.
        /// </summary>
        public static void LevelEndsOnTheRoadTheyJoin(List<Run> runs, int blend = 10)
        {
            // The widest road through each point where roads meet, and which road that is.
            Dictionary<(int, int), (int run, float half)> joined = WidestThrough(runs);

            for (int r = 0; r < runs.Count; r++)
            {
                Run road = runs[r];
                if (road.Count < 3)
                {
                    continue;
                }

                foreach (int end in new[] { 0, road.Count - 1 })
                {
                    if (!joined.TryGetValue(RoadNetwork.Key(road.P[end]), out var through) || through.run == r)
                    {
                        continue;
                    }

                    int step = end == 0 ? 1 : -1;
                    // How many points of this road are still on the other road's tarmac, and the highest of them.
                    float onTarmac = through.half + 0.5f;
                    int last = end;
                    float top = road.H[end];
                    for (int i = end + step; i > 0 && i < road.Count - 1 && Vector2.Distance(road.P[i], road.P[end]) <= onTarmac; i += step)
                    {
                        last = i;
                        top = Mathf.Max(top, road.H[i]);
                    }
                    if (last == end)
                    {
                        continue;
                    }

                    float rise = top - road.H[last]; // what the first point beyond the level stretch must make up
                    for (int i = end; i != last + step; i += step)
                    {
                        road.H[i] = top;
                    }

                    for (int k = 1; k <= blend; k++)
                    {
                        int i = last + step * k;
                        if (i < 0 || i >= road.Count)
                        {
                            break;
                        }

                        road.H[i] += rise * Mathf.SmoothStep(1f, 0f, k / (float)(blend + 1));
                    }
                }
            }
        }

        static Dictionary<(int, int), (int run, float half)> WidestThrough(List<Run> runs)
        {
            var joined = new Dictionary<(int, int), (int run, float half)>();
            for (int r = 0; r < runs.Count; r++)
            {
                for (int i = 1; i < runs[r].Count - 1; i++) // passing through, not ending
                {
                    if (!runs[r].IsNode[i])
                    {
                        continue;
                    }

                    float half = runs[r].Way.width * 0.5f;
                    if (!joined.TryGetValue(RoadNetwork.Key(runs[r].P[i]), out var widest) || half > widest.half)
                    {
                        joined[RoadNetwork.Key(runs[r].P[i])] = (r, half);
                    }
                }
            }

            return joined;
        }
    }
}
