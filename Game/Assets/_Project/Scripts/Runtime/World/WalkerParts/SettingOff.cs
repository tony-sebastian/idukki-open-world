using System.Collections.Generic;
using Idukki.Rules.People;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>Sets somebody, or two together, on a road round the player where he does not see them appear (Rules/People/RoadWalkers).</summary>
    sealed class SettingOff
    {
        const int Tries = 24;
        const float FlatEnough = 0.7f;

        readonly WalkersAtHand _people;
        readonly System.Random _dice;
        readonly List<int> _near = new List<int>();
        readonly List<int> _next = new List<int>();

        public SettingOff(WalkersAtHand people, System.Random dice)
        {
            _people = people;
            _dice = dice;
        }

        public void Somebody(Vector3 player, List<WalkAlongARoad> into)
        {
            RoadGraph road = RoadGraph.Instance;
            road.Around(player, RoadWalkers.Furthest, _near);
            for (int go = 0; go < Tries && _near.Count > 0; go++)
            {
                int at = _near[_dice.Next(_near.Count)];
                if (!CanAppear(road.Point(at), player))
                {
                    continue;
                }

                road.Next(at, _next);
                if (_next.Count == 0)
                {
                    continue;
                }

                int on = _next[_dice.Next(Mathf.Min(2, _next.Count))];
                Vector3 way = road.Point(on) - road.Point(at);
                if (!WalkAlongARoad.Leads(way))
                {
                    continue;
                }

                Together(at, on, way, into);
                return;
            }
        }

        static bool CanAppear(Vector3 at, Vector3 player)
        {
            bool loaded = !WorldStreamer.Instance || WorldStreamer.Instance.IsLoaded(at);
            return loaded && RoadWalkers.FarEnoughToAppear(Vector3.Distance(at, player)) && !InView.Sees(at);
        }

        // One, or two together, one a little behind the other.
        void Together(int from, int to, Vector3 way, List<WalkAlongARoad> into)
        {
            int together = RoadWalkers.Pair(_dice.Next(5)) ? 2 : 1;
            float side = RoadWalkers.Side(_dice.Next(4));
            Quaternion facing = Quaternion.LookRotation(new Vector3(way.x, 0f, way.z));
            for (int k = 0; k < together; k++)
            {
                var walk = new WalkAlongARoad(from, to, way, side);
                if (!Stands(walk.Spot - way.normalized * (0.2f + 0.9f * k), out Vector3 feet))
                {
                    return;
                }

                walk.Begin(_people.Take(feet, facing));
                into.Add(walk);
            }
        }

        // On ground that is neither steep nor moving, with room for him.
        static bool Stands(Vector3 at, out Vector3 feet)
        {
            bool hit = Physics.Raycast(at + Vector3.up * 3f, Vector3.down, out RaycastHit ground, 6f, ~0, QueryTriggerInteraction.Ignore);
            feet = ground.point;
            if (!hit || ground.normal.y < FlatEnough || ground.collider.attachedRigidbody)
            {
                return false;
            }

            return !Physics.CheckSphere(feet + Vector3.up, 0.3f, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
