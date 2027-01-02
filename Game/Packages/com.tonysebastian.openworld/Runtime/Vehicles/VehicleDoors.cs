using System.Collections.Generic;
using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>Where the doors of the vehicles are, seen by somebody who wants in or out (Rules/Vehicles: Boarding, Alighting).</summary>
    public static class VehicleDoors
    {
        /// <summary>Beside the driver's door of a vehicle that has no cabin of its own.</summary>
        public const float UsualSide = 1.45f;

        const float High = 1.2f;

        /// <summary>The nearest vehicle whose door, on either side, is within reach of a man who stands there; or null.</summary>
        public static VehicleController Nearest(Vector3 feet)
        {
            VehicleController best = null;
            float least = float.MaxValue;
            foreach (VehicleController v in VehicleController.All)
            {
                if (Boarding.GoesBy(v.SpeedKmh))
                {
                    continue;
                }

                bool overturned = VehicleRighting.Overturned(v);
                float away = overturned ? Mathf.Sqrt(VehicleRighting.Box(v).SqrDistance(feet + Vector3.up * 0.8f)) : ToTheDoor(v, feet);
                if (away >= least || !Boarding.InReach(away, overturned))
                {
                    continue;
                }

                least = away;
                best = v;
            }

            return best;
        }

        /// <summary>
        /// The places where he may get out, the best first: the driver's side, then across the cabin; with somebody standing at both, round the ends.
        /// Out of one that has rolled over, wherever there is room round it.
        /// </summary>
        public static List<Vector3> WaysOut(VehicleController v, float side, float along, bool upright)
        {
            var ways = new List<Vector3>();
            if (upright)
            {
                foreach (float further in new[] { 0f, -1.1f, 1.1f })
                {
                    float out_ = further == 0f ? side : side * 1.15f;
                    ways.Add(v.transform.TransformPoint(new Vector3(out_, High, along + further)));
                    ways.Add(v.transform.TransformPoint(new Vector3(-out_, High, along + further)));
                }

                return ways;
            }

            Vector3 roof = VehicleRighting.PushFrom(v);
            for (int i = 0; i < 8; i++)
            {
                ways.Add(v.transform.position + Quaternion.Euler(0f, i * 45f, 0f) * roof * 2.5f + Vector3.up * 1.6f);
            }

            return ways;
        }

        static float ToTheDoor(VehicleController v, Vector3 feet)
        {
            var cabin = v.GetComponent<VehicleCabin>();
            float side = cabin ? cabin.DoorSide : UsualSide;
            float along = cabin ? cabin.SeatPoint.z : -0.2f;
            float right = Vector3.Distance(v.transform.TransformPoint(new Vector3(side, 0f, along)), feet);
            float left = Vector3.Distance(v.transform.TransformPoint(new Vector3(-side, 0f, along)), feet);
            return Mathf.Min(right, left);
        }
    }
}
