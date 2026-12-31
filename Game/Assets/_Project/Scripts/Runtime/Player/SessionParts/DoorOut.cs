using Idukki.Rules.Vehicles;
using Idukki.Vehicles;
using Idukki.World;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>
    /// Where he comes to stand when he gets out: on the ground beside the vehicle or in the water it is in, where there is room for him. What a place
    /// offers is the rule's (Rules/Vehicles/Alighting).
    /// </summary>
    sealed class DoorOut
    {
        const float LooksDown = 4f;
        const float UprightFrom = 0.7f;

        readonly CharacterController _body;

        public DoorOut(CharacterController body) => _body = body;

        /// <summary>The first place beside the vehicle that takes him.</summary>
        public bool Find(PlayersVehicle from, out Vector3 feet)
        {
            Transform vehicle = from.It.transform;
            bool upright = vehicle.up.y > UprightFrom;
            foreach (Vector3 beside in VehicleDoors.WaysOut(from.It, from.DoorSide, from.Seat.z, upright))
            {
                if (Stands(beside, vehicle.position.y, upright, out feet) && HasRoom(feet))
                {
                    return true;
                }
            }

            feet = default;
            return false;
        }

        static bool Stands(Vector3 beside, float vehicleHeight, bool upright, out Vector3 feet)
        {
            bool hit = Physics.Raycast(beside, Vector3.down, out RaycastHit ground, LooksDown, ~0, QueryTriggerInteraction.Ignore);
            bool solid = hit && !ground.collider.attachedRigidbody;
            WayOut way = Alighting.At(solid, vehicleHeight - ground.point.y, upright, WaterAround.Depth(beside));
            feet = way == WayOut.Swimming ? WaterAround.Afloat(beside) : ground.point + Vector3.up * 0.05f;
            return way != WayOut.None;
        }

        bool HasRoom(Vector3 feet)
        {
            Vector3 low = feet + Vector3.up * (_body.radius + 0.1f);
            Vector3 high = feet + Vector3.up * (_body.height - _body.radius);
            return !Physics.CheckCapsule(low, high, _body.radius * 0.9f, ~0, QueryTriggerInteraction.Ignore);
        }
    }
}
