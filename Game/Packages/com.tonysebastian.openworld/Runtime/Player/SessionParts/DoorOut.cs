using OpenWorld.Rules.Vehicles;
using OpenWorld.Vehicles;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>
    /// Where he is when he has got out: on the ground beside the vehicle, in the water it is in, or in the air beside one that goes or flies; always where
    /// there is room for him. What a place offers is the rule's (Rules/Vehicles/Alighting).
    /// </summary>
    public sealed class DoorOut
    {
        const float LooksDown = 4f;
        const float UprightFrom = 0.7f;
        const float DoorOverFeet = 0.9f; // the places beside it are told at the height of the door

        readonly CharacterController _body;

        public DoorOut(CharacterController body) => _body = body;

        /// <summary>How deep the water is that the vehicle is in; 0 on land, and over water that it has not reached yet.</summary>
        public static float WaterIn(PlayersVehicle from) =>
            Alighting.IsIn(-WaterAround.Under(from.It.transform.position)) ? WaterAround.Depth(from.AtTheDoor) : 0f;

        /// <summary>He leaves it in whatever way there is now.</summary>
        public WayOut Leave(PlayersVehicle from, out Vector3 feet)
        {
            WayOut way = Alighting.Steps(from.It.SpeedKmh, WaterIn(from)) ? Beside(from, out feet) : Nowhere(out feet);
            return way == WayOut.None ? Off(from, out feet) : way;
        }

        /// <summary>The first place beside the vehicle that takes him.</summary>
        public WayOut Beside(PlayersVehicle from, out Vector3 feet)
        {
            Transform vehicle = from.It.transform;
            bool upright = vehicle.up.y > UprightFrom;
            bool wet = Alighting.IsIn(-WaterAround.Under(vehicle.position));
            foreach (Vector3 beside in VehicleDoors.WaysOut(from.It, from.DoorSide, from.Seat.z, upright))
            {
                WayOut way = Stands(beside, vehicle.position.y, upright, wet, out feet);
                if (way != WayOut.None && HasRoom(feet))
                {
                    return way;
                }
            }

            return Nowhere(out feet);
        }

        static WayOut Nowhere(out Vector3 feet)
        {
            feet = default;
            return WayOut.None;
        }

        // Off it, at the height of its floor; with a wall on both sides, or the ground, over its roof.
        WayOut Off(PlayersVehicle from, out Vector3 feet)
        {
            bool upright = from.It.transform.up.y > UprightFrom;
            foreach (Vector3 beside in VehicleDoors.WaysOut(from.It, from.DoorSide, from.Seat.z, upright))
            {
                feet = beside + Vector3.down * DoorOverFeet;
                if (HasRoom(feet))
                {
                    return WayOut.Leaping;
                }
            }

            Bounds box = VehicleRighting.Box(from.It);
            feet = new Vector3(box.center.x, box.max.y + 0.1f, box.center.z);
            return HasRoom(feet) ? WayOut.Leaping : WayOut.None;
        }

        static WayOut Stands(Vector3 beside, float vehicleHeight, bool upright, bool wet, out Vector3 feet)
        {
            bool hit = Physics.Raycast(beside, Vector3.down, out RaycastHit ground, LooksDown, ~0, QueryTriggerInteraction.Ignore);
            bool solid = hit && !ground.collider.attachedRigidbody;
            float deep = wet ? WaterAround.Depth(beside) : 0f;
            WayOut way = Alighting.At(solid, vehicleHeight - ground.point.y, upright, deep);
            feet = ground.point + Vector3.up * 0.05f;
            if (way == WayOut.Swimming)
            {
                float surface = beside.y + WaterAround.Under(beside);
                feet = new Vector3(beside.x, Alighting.AfloatAt(surface, vehicleHeight, surface - deep), beside.z);
            }

            return way;
        }

        bool HasRoom(Vector3 feet)
        {
            Vector3 low = feet + Vector3.up * (_body.radius + 0.1f);
            Vector3 high = feet + Vector3.up * (_body.height - _body.radius);
            return !Physics.CheckCapsule(low, high, _body.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
