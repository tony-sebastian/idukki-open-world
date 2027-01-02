using System;
using System.Collections.Generic;

namespace OpenWorld.Rules.Water
{
    /// <summary>
    /// Pools in a stream, wide and deep enough to swim and dive in: one near its source and then one every few minutes' walk (the owner, 2027-01-01: "I went to
    /// the origin of one river ... and I couldn't swim there"). Between them it stays the small stream of a hillside. In metres along the stream.
    /// </summary>
    public static class StreamPools
    {
        /// <summary>Half the width of a pool in its middle, and how deep it is there.</summary>
        public const float Half = 5f;
        public const float Depth = 2.5f;

        /// <summary>From the middle of a pool to where the stream is itself again.</summary>
        public const float Reach = 13f;

        const float FullWithin = 6f;
        const float FirstFrom = 18f; // the spring itself comes out of the ground as a thread
        const float FirstBefore = 90f;
        const float NextFrom = 150f;
        const float NextBefore = 240f;
        const float SteepestFall = 2.2f; // over a whole pool: a steeper place would have to be dug too far into the hill

        /// <summary>Where the pools are: the flattest free places. Numbers of points.</summary>
        /// <param name="along">How far each point is from the source.</param>
        /// <param name="height">How high the water stands at each, never rising.</param>
        /// <param name="free">Whether there is room beside each: no road, no bridge.</param>
        public static List<int> Choose(IReadOnlyList<float> along, IReadOnlyList<float> height, IReadOnlyList<bool> free)
        {
            var pools = new List<int>();
            float end = along.Count > 0 ? along[^1] - 2f * Reach : 0f;
            float from = FirstFrom;
            float before = FirstBefore;
            while (from < end)
            {
                int best = Flattest(along, height, free, from, Math.Min(before, end));
                if (best >= 0)
                {
                    pools.Add(best);
                }

                float here = best >= 0 ? along[best] : from;
                from = here + NextFrom;
                before = here + NextBefore;
            }

            return pools;
        }

        /// <summary>How much of a pool a place is, so many metres from its middle: 1 in it, 0 where it has ended.</summary>
        public static float Share(float away)
        {
            float t = Maths.Clamp((Reach - Math.Abs(away)) / (Reach - FullWithin), 0f, 1f);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Lays the water of a pool level, at the height of its lower end, so that it is dug into the hill and never stands over it.</summary>
        public static void Level(IReadOnlyList<float> along, IList<float> height, int pool)
        {
            int last = pool;
            while (last + 1 < along.Count && along[last + 1] - along[pool] <= Reach)
            {
                last++;
            }

            for (int i = last; i >= 0 && along[pool] - along[i] <= Reach; i--)
            {
                float rise = Maths.Clamp((along[pool] - along[i] - FullWithin) / (Reach - FullWithin), 0f, 1f); // in over a small fall
                height[i] = Maths.Lerp(height[last], height[i], rise);
            }
        }

        static int Flattest(IReadOnlyList<float> along, IReadOnlyList<float> height, IReadOnlyList<bool> free, float from, float before)
        {
            int best = -1;
            float least = SteepestFall;
            for (int i = 0; i < along.Count; i++)
            {
                if (along[i] < from || along[i] > before)
                {
                    continue;
                }

                float fall = FallOver(along, height, free, i);
                if (fall < least)
                {
                    least = fall;
                    best = i;
                }
            }

            return best;
        }

        // How far the water comes down over a pool there; without end where there is no room for one.
        static float FallOver(IReadOnlyList<float> along, IReadOnlyList<float> height, IReadOnlyList<bool> free, int middle)
        {
            float top = height[middle];
            float foot = height[middle];
            for (int i = 0; i < along.Count; i++)
            {
                if (Math.Abs(along[i] - along[middle]) > Reach)
                {
                    continue;
                }

                if (!free[i])
                {
                    return float.MaxValue;
                }

                top = Math.Max(top, height[i]);
                foot = Math.Min(foot, height[i]);
            }

            return top - foot;
        }
    }
}
