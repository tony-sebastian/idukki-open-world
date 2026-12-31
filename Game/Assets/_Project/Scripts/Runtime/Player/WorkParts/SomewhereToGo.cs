using System;
using System.Collections.Generic;
using System.Linq;
using Idukki.UI;
using Idukki.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Idukki.Player
{
    /// <summary>A place that work leads to: some place with a road to it, not too near and not too far; and the mark on the map that shows the way.</summary>
    sealed class SomewhereToGo
    {
        const float AsTheCrowFlies = 0.6f; // a road is about this much longer than the straight way

        readonly System.Random _dice = new System.Random();
        readonly List<Vector3> _way = new List<Vector3>();

        public Vector3 At { get; private set; }

        public string Name { get; private set; } = "";

        public float MetresByRoad { get; private set; }

        /// <param name="longest">As the crow flies, in metres.</param>
        /// <param name="tries">So many places are asked for a road; each costs time.</param>
        public bool Find(Vector3 from, float shortest, float longest, float longestByRoad, int tries, Func<WorldPlace, bool> suits)
        {
            RoadGraph road = RoadGraph.Instance;
            if (!road)
            {
                return false;
            }

            bool InReach(WorldPlace p) =>
                Flat(p.transform.position - from) > shortest * AsTheCrowFlies && Flat(p.transform.position - from) < longest;
            foreach (
                WorldPlace place in Object
                    .FindObjectsByType<WorldPlace>()
                    .Where(suits)
                    .Where(InReach)
                    .OrderBy(_ => _dice.Next())
                    .Take(tries)
            )
            {
                if (!Route.Find(road, from, place.transform.position, _way))
                {
                    continue;
                }

                MetresByRoad = Route.Length(_way);
                if (MetresByRoad < shortest || MetresByRoad > longestByRoad)
                {
                    continue;
                }

                At = _way[^1];
                Name = place.DisplayName;
                return true;
            }

            return false;
        }

        public static void Mark(Vector3 at)
        {
            if (!WorldMap.Instance)
            {
                return;
            }

            WorldMap.Instance.Clear();
            WorldMap.Instance.Mark(at);
        }

        public static void Unmark()
        {
            if (WorldMap.Instance)
            {
                WorldMap.Instance.Clear();
            }
        }

        /// <summary>A way over the ground, without its height.</summary>
        public static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
    }
}
