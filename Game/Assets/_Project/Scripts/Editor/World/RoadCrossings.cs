using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>Where roads cross water, and how high the bridges stand over it.</summary>
    public static partial class RoadCrossings
    {
        const int Gap = 3;
        const int MaxRiverSamples = 46;
        const int MaxStreamSamples = 20;

        /// <summary>
        /// Finds where roads pass over water. A road sample is over water when it lies within the channel (bed plus banks) of the nearest
        /// waterway; neighbouring samples form one crossing. Long stretches are a road running beside a stream, not a crossing, and are left out.
        /// </summary>
        public static List<Crossing> FindCrossings(List<Run> roads, List<Run> waters, System.Func<Run, int, float> channelHalfWidth) =>
            new CrossingSearch(roads, waters, channelHalfWidth).Run();

        static void NearestWater(
            Dictionary<(int, int), List<(Vector2 p, float h, float half2, bool river)>> near,
            Run r,
            int i,
            out float best,
            out float bestLevel,
            out bool bestRiver
        )
        {
            best = float.MaxValue;
            bestLevel = 0f;
            bestRiver = false;
            int cx = Mathf.FloorToInt(r.P[i].x / RoadNetwork.Cell);
            int cz = Mathf.FloorToInt(r.P[i].y / RoadNetwork.Cell);
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (near.TryGetValue((cx + dx, cz + dz), out var beside))
                    {
                        foreach (var w in beside)
                        {
                            float d2 = (w.p - r.P[i]).sqrMagnitude;
                            if (d2 < w.half2 && d2 < best)
                            {
                                best = d2;
                                bestLevel = w.h;
                                bestRiver = w.river;
                            }
                        }
                    }
                }
            }
        }

        static Dictionary<(int, int), List<(Vector2 p, float h, float half2, bool river)>> WaterBySquare(
            List<Run> waters,
            System.Func<Run, int, float> channelHalfWidth
        )
        {
            var near = new Dictionary<(int, int), List<(Vector2 p, float h, float half2, bool river)>>();
            foreach (Run w in waters)
            {
                for (int k = 0; k < w.Count; k++)
                {
                    float half = channelHalfWidth(w, k);
                    var key = (Mathf.FloorToInt(w.P[k].x / RoadNetwork.Cell), Mathf.FloorToInt(w.P[k].y / RoadNetwork.Cell));
                    if (!near.TryGetValue(key, out var l))
                    {
                        near[key] = l = new List<(Vector2, float, float, bool)>();
                    }

                    l.Add((w.P[k], w.H[k], half * half, w.Way.cls == "river"));
                }
            }

            return near;
        }

        /// <summary>Lifts each crossing clear of the water as a straight deck, with approaches that rise gently over 44 m on either side.</summary>
        public static void RaiseDecks(List<Run> roads, List<Crossing> crossings)
        {
            const int Approach = 22;
            foreach (Crossing c in crossings)
            {
                Run r = roads[c.Run];
                float deckMin = c.WaterLevel + RoadNetwork.DeckHeightAboveWater(c);
                float lift = 0f;
                for (int i = c.Start; i <= c.End; i++)
                {
                    lift = Mathf.Max(lift, deckMin - r.H[i]);
                }

                if (lift > 0.001f)
                {
                    for (int i = Mathf.Max(0, c.Start - Approach); i <= Mathf.Min(r.Count - 1, c.End + Approach); i++)
                    {
                        int d =
                            i < c.Start ? c.Start - i
                            : i > c.End ? i - c.End
                            : 0;
                        r.H[i] += lift * Mathf.SmoothStep(1f, 0f, d / (float)Approach);
                    }
                }

                float ha = r.H[c.Start];
                float hb = r.H[c.End];
                for (int i = c.Start; i <= c.End; i++)
                {
                    r.H[i] = Mathf.Max(deckMin, Mathf.Lerp(ha, hb, (i - c.Start) / (float)(c.End - c.Start)));
                }
            }
        }

        /// <summary>For each road, which samples are on a crossing (no ground is built under those).</summary>
        public static bool[][] OverWater(List<Run> roads, List<Crossing> crossings)
        {
            var over = new bool[roads.Count][];
            for (int i = 0; i < roads.Count; i++)
            {
                over[i] = new bool[roads[i].Count];
            }

            foreach (Crossing c in crossings)
            {
                for (int i = c.Start; i <= c.End; i++)
                {
                    over[c.Run][i] = true;
                }
            }

            return over;
        }
    }
}
