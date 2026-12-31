using System.Collections.Generic;
using UnityEngine;

namespace Idukki.Editor.World
{
    public static partial class RoadCrossings
    {
        sealed partial class CrossingSearch
        {
            readonly List<Run> _roads;
            readonly List<Run> _waters;
            readonly System.Func<Run, int, float> _channelHalfWidth;
            List<Crossing> _found;
            Dictionary<(int, int), List<(Vector2 p, float h, float half2, bool river)>> _near;

            public CrossingSearch(List<Run> roads, List<Run> waters, System.Func<Run, int, float> channelHalfWidth)
            {
                _roads = roads;
                _waters = waters;
                _channelHalfWidth = channelHalfWidth;
            }

            public List<Crossing> Run()
            {
                GetReady();
                return GoAlongTheRoads();
            }

            void GetReady()
            {
                _found = new List<Crossing>();
                // The water in squares of 32 metres (no channel is wider), so that a road asks only the water beside it.
                _near = WaterBySquare(_waters, _channelHalfWidth);
            }

            List<Crossing> GoAlongTheRoads()
            {
                for (int ri = 0; ri < _roads.Count; ri++)
                {
                    GoAlong(ri);
                }
                return _found;
            }

            void GoAlong(int ri) => new AlongOneRoad(this, ri).Run();
        }
    }
}
