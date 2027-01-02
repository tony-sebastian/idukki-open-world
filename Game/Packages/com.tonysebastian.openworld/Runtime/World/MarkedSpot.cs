using System.Collections.Generic;
using OpenWorld.Rules.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace OpenWorld.World
{
    /// <summary>The spot he has marked on the map, and the way there by road, which is kept up as he goes. What becomes of it is a rule (<see
    /// cref="MarkedWay"/>).</summary>
    public static partial class MarkedSpot
    {
        [AutoStaticsCleanup]
        public static Vector3? Goal { get; private set; }

        [AutoStaticsCleanup]
        public static readonly List<Vector3> Way = new List<Vector3>();

        /// <summary>Goes up each time the way changes, so that whoever draws it knows.</summary>
        [AutoStaticsCleanup]
        public static int Version { get; private set; }

        public static void Mark(Vector3 at, Vector3 me)
        {
            Goal = at;
            Find(me);
        }

        public static void Clear()
        {
            Goal = null;
            Way.Clear();
            Version++;
        }

        /// <summary>He is here now.</summary>
        public static void Follow(Vector3 me)
        {
            if (Goal is not { } goal)
            {
                return;
            }

            int nearest = Nearest(me, out float away);
            Vector3 left = goal - me;
            left.y = 0f;
            switch (MarkedWay.Judge(left.magnitude, nearest, away))
            {
                case WayNews.Reached:
                    Clear();
                    break;
                case WayNews.Lost:
                    Find(me);
                    break;
                case WayNews.Shorter:
                    Way.RemoveRange(0, nearest);
                    Version++;
                    break;
            }
        }

        static int Nearest(Vector3 me, out float away)
        {
            int nearest = -1;
            away = float.MaxValue;
            for (int i = 0; i < Way.Count; i++)
            {
                float metres = Vector3.Distance(Way[i], me);
                if (metres >= away)
                {
                    continue;
                }

                away = metres;
                nearest = i;
            }

            return nearest;
        }

        static void Find(Vector3 me)
        {
            Way.Clear();
            if (RoadGraph.Instance && Goal is { } goal)
            {
                Route.Find(RoadGraph.Instance, me, goal, Way);
            }

            Version++;
        }
    }
}
