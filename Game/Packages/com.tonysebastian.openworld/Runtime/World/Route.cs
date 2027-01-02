using System.Collections.Generic;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The way by road from one place to another: the shortest, found over the road graph (A*).</summary>
    public static class Route
    {
        /// <summary>The nearest point of a road to a place, or -1 if there is none within <paramref name="within"/> metres.</summary>
        public static int Nearest(RoadGraph road, Vector3 to, float within = 400f)
        {
            int best = -1;
            float least = within * within;
            var near = new List<int>();
            foreach (float w in new[] { 60f, within })
            {
                road.Around(to, w, near);
                if (near.Count > 0)
                {
                    break;
                }
            }
            foreach (int i in near)
            {
                Vector3 d = road.Point(i) - to;
                d.y = 0f;
                if (d.sqrMagnitude < least)
                {
                    least = d.sqrMagnitude;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>Fills <paramref name="into"/> with the points of the way, from here to there. False if the two are not joined by road.</summary>
        public static bool Find(RoadGraph road, Vector3 from, Vector3 to, List<Vector3> into)
        {
            into.Clear();
            var way = new List<int>();
            if (!Find(road, from, to, way))
            {
                return false;
            }

            foreach (int i in way)
            {
                into.Add(road.Point(i));
            }

            return true;
        }

        /// <summary>The same as numbers of points of the graph, for somebody who drives it.</summary>
        public static bool Find(RoadGraph road, Vector3 from, Vector3 to, List<int> into)
        {
            into.Clear();
            int start = Nearest(road, from);
            int end = Nearest(road, to);
            if (start < 0 || end < 0)
            {
                return false;
            }

            var cost = new Dictionary<int, float> { [start] = 0f };
            var came = new Dictionary<int, int>();
            var done = new HashSet<int>();
            var open = new Heap();
            var next = new List<int>();
            Vector3 goal = road.Point(end);
            open.Push(start, 0f);
            while (open.Count > 0)
            {
                int at = open.Pop();
                if (at == end)
                {
                    for (int i = end; ; i = came[i])
                    {
                        into.Add(i);
                        if (i == start)
                        {
                            break;
                        }
                    }
                    into.Reverse();
                    return true;
                }
                if (!done.Add(at))
                {
                    continue;
                }

                road.Next(at, next);
                foreach (int n in next)
                {
                    if (done.Contains(n))
                    {
                        continue;
                    }

                    float c = cost[at] + Vector3.Distance(road.Point(at), road.Point(n)) + 0.01f;
                    if (cost.TryGetValue(n, out float had) && had <= c)
                    {
                        continue;
                    }

                    cost[n] = c;
                    came[n] = at;
                    open.Push(n, c + Vector3.Distance(road.Point(n), goal));
                }
            }
            return false;
        }

        public static float Length(List<Vector3> way)
        {
            float l = 0f;
            for (int i = 1; i < way.Count; i++)
            {
                l += Vector3.Distance(way[i - 1], way[i]);
            }

            return l;
        }

        // The smallest first.
        sealed class Heap
        {
            readonly List<(int item, float key)> _h = new List<(int, float)>();
            public int Count => _h.Count;

            public void Push(int item, float key)
            {
                _h.Add((item, key));
                int i = _h.Count - 1;
                while (i > 0 && _h[(i - 1) / 2].key > _h[i].key)
                {
                    (_h[i], _h[(i - 1) / 2]) = (_h[(i - 1) / 2], _h[i]);
                    i = (i - 1) / 2;
                }
            }

            public int Pop()
            {
                int top = _h[0].item;
                _h[0] = _h[^1];
                _h.RemoveAt(_h.Count - 1);
                int i = 0;
                while (true)
                {
                    int l = 2 * i + 1;
                    int r = l + 1;
                    int m = i;
                    if (l < _h.Count && _h[l].key < _h[m].key)
                    {
                        m = l;
                    }

                    if (r < _h.Count && _h[r].key < _h[m].key)
                    {
                        m = r;
                    }

                    if (m == i)
                    {
                        return top;
                    }

                    (_h[i], _h[m]) = (_h[m], _h[i]);
                    i = m;
                }
            }
        }
    }
}
