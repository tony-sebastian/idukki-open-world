using System.Collections.Generic;
using System.Linq;
using Idukki.Rules.Work;
using OpenWorld.People;
using OpenWorld.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>Who would like to ride: grown people standing by a road, not too near and not too far; not those who are at work.</summary>
    static class ByTheRoad
    {
        const float Nearest = 40f;
        const float Furthest = 900f;
        const float NearerThanHeStops = 3f;

        public static bool Waits(Person p) => p && p.isActiveAndEnabled && !p.Dead && !p.IsChild && !p.Afraid;

        /// <summary>One of them, the nearer ones more often; null when there is nobody.</summary>
        public static Person Somebody(Vector3 me, System.Random dice)
        {
            RoadGraph road = RoadGraph.Instance;
            if (!road)
            {
                return null;
            }

            List<Person> all = Person.All.Where(p => Waits(p) && p.Is == Person.Role.Bystander && Stands(p, me, road)).ToList();
            return all.OrderBy(p => SomewhereToGo.Flat(p.transform.position - me) * (0.6f + (float)dice.NextDouble())).FirstOrDefault();
        }

        static bool Stands(Person p, Vector3 me, RoadGraph road)
        {
            float away = SomewhereToGo.Flat(p.transform.position - me);
            return away > Nearest && away < Furthest && Route.Nearest(road, p.transform.position, Ride.StopWithin - NearerThanHeStops) >= 0;
        }
    }
}
