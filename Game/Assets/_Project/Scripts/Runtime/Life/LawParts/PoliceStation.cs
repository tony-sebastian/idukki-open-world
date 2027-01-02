using System.Collections.Generic;
using System.Linq;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Life
{
    /// <summary>Where he is let go: before the station, at the side of the road in the nearest town.</summary>
    static class PoliceStation
    {
        const float FromTheEdge = 0.6f;

        public static Vector3 Before(Vector3 from)
        {
            WorldPlace town = Object
                .FindObjectsByType<WorldPlace>()
                .Where(p => p.Kind == "town" && (!WorldStreamer.Instance || WorldStreamer.Instance.Exists(p.transform.position)))
                .OrderBy(p => (p.transform.position - from).sqrMagnitude)
                .FirstOrDefault();
            RoadGraph road = RoadGraph.Instance;
            int at = town && road ? Route.Nearest(road, town.transform.position) : -1;
            if (at < 0)
            {
                return from;
            }

            var next = new List<int>();
            road.Next(at, next);
            Vector3 along = next.Count > 0 ? road.Point(next[0]) - road.Point(at) : Vector3.forward;
            along.y = 0f;
            Vector3 side = Vector3.Cross(Vector3.up, along.sqrMagnitude > 0.01f ? along.normalized : Vector3.forward);
            return road.Point(at) + side * (road.HalfWidth(at) - FromTheEdge) + Vector3.up * 0.15f;
        }
    }
}
