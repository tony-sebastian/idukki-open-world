using System.Collections.Generic;
using Idukki.Rules.Vehicles;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>Finds a place on a road round the player for a vehicle, where he does not see it appear and nothing stands already
    /// (Rules/Vehicles/RoadTraffic).</summary>
    sealed class PlaceOnTheRoad
    {
        const float RoomNeeded = 1.8f;
        const float LeadsSomewhere = 0.5f;

        readonly List<int> _next = new List<int>();
        readonly List<int> _near = new List<int>();
        readonly System.Random _chance;

        public PlaceOnTheRoad(int seed) => _chance = new System.Random(seed);

        /// <summary>Puts it there and has it set off. False if there was no place this time.</summary>
        public bool Send(TrafficDriver driver, Vector3 player)
        {
            RoadGraph road = RoadGraph.Instance;
            road.Around(player, RoadTraffic.Furthest, _near);
            for (int tries = 0; tries < RoadTraffic.Tries && _near.Count > 0; tries++)
            {
                int at = _near[_chance.Next(_near.Count)];
                Vector3 p = road.Point(at);
                if (!Suits(p, Vector3.Distance(p, player), road.HalfWidth(at), driver))
                {
                    continue;
                }

                road.Next(at, _next);
                if (_next.Count < 2)
                {
                    continue;
                }

                int towards = _next[_chance.Next(2)];
                if ((road.Point(towards) - p).sqrMagnitude < LeadsSomewhere || !Free(p, driver))
                {
                    continue;
                }

                driver.SetOff(at, towards, _chance.Next());
                return true;
            }

            return false;
        }

        static bool Suits(Vector3 p, float away, float halfRoad, TrafficDriver driver)
        {
            return RoadTraffic.FitsThere(away, halfRoad, driver.NeedsHalfWidth) && !(RoadTraffic.WouldBeNoticed(away) && InView.Sees(p));
        }

        static bool Free(Vector3 p, TrafficDriver driver)
        {
            if (WorldStreamer.Instance && !WorldStreamer.Instance.IsLoaded(p))
            {
                return false;
            }

            if (Physics.CheckSphere(p + Vector3.up * 2.2f, RoomNeeded, ~0, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            foreach (VehicleController v in VehicleController.All)
            {
                if (v.gameObject != driver.gameObject && (v.transform.position - p).sqrMagnitude < RoadTraffic.Apart * RoadTraffic.Apart)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
