using System.Collections.Generic;
using Idukki.Rules.Water;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Gives every stream its pools to swim in (<see cref="StreamPools"/>): wider there, level, and deep by their width (<see cref="RiverSize"/>).
    /// </summary>
    static class PoolsOfStreams
    {
        const float RoomBeside = StreamPools.Half + RiverSize.StreamBank + 4f; // from the middle of the water to the edge of a road

        public static void Dig(List<Run> waters, List<Run> roads)
        {
            Dictionary<(int, int), List<(int run, int idx)>> near = RiversAndRoads.RoadsBySquare(roads);
            int dug = 0;
            foreach (Run water in waters)
            {
                if (water.Way.cls != "stream" || water.Count < 2)
                {
                    continue;
                }

                var along = new float[water.Count];
                var free = new bool[water.Count];
                for (int i = 0; i < water.Count; i++)
                {
                    along[i] = i == 0 ? 0f : along[i - 1] + Vector2.Distance(water.P[i], water.P[i - 1]);
                    free[i] = HasRoom(water.P[i], roads, near);
                }

                foreach (int pool in StreamPools.Choose(along, water.H, free))
                {
                    StreamPools.Level(along, water.H, pool);
                    for (int i = 0; i < water.Count; i++)
                    {
                        water.Bed[i] = Mathf.Lerp(
                            water.Bed[i],
                            Mathf.Max(water.Bed[i], StreamPools.Half),
                            StreamPools.Share(along[i] - along[pool])
                        );
                    }

                    Vector2 at = water.P[pool];
                    Debug.Log($"IDUKKI_POOL at {at.x:0}, {at.y:0}, {along[pool]:0} m from the source, water at {water.H[pool]:0.0}");
                    dug++;
                }
            }

            Debug.Log($"IDUKKI_POOLS {dug} pools to swim in");
        }

        static bool HasRoom(Vector2 at, List<Run> roads, Dictionary<(int, int), List<(int run, int idx)>> near)
        {
            int x = Mathf.FloorToInt(at.x / RiverWidths.Cell);
            int z = Mathf.FloorToInt(at.y / RiverWidths.Cell);
            for (int k = 0; k < 9; k++)
            {
                if (!near.TryGetValue((x + k % 3 - 1, z + k / 3 - 1), out List<(int run, int idx)> there))
                {
                    continue;
                }

                foreach ((int run, int idx) in there)
                {
                    if (Vector2.Distance(roads[run].P[idx], at) < roads[run].Way.width * 0.5f + RoomBeside)
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
