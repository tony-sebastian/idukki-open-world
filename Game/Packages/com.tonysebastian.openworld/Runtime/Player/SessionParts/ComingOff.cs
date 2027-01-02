using System;
using OpenWorld.Rules.Vehicles;
using OpenWorld.Vehicles;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>He comes off a motorcycle that goes down. When, is the rule's (Rules/Vehicles/ComesOff).</summary>
    public sealed class ComingOff
    {
        readonly ComesOff _rule = new ComesOff();
        readonly DoorOut _door;
        readonly PlayerWalker _walker;
        readonly Action<Vector3, float> _stand;

        /// <param name="stand">Puts him on foot at a place, facing so many degrees.</param>
        public ComingOff(DoorOut door, PlayerWalker walker, Action<Vector3, float> stand)
        {
            _door = door;
            _walker = walker;
            _stand = stand;
        }

        public void Step(PlayersVehicle his, VehicleController drives, float dt)
        {
            bool rides = drives && drives.TryGetComponent(out TwoWheels _);
            if (_rule.Step(rides, rides ? drives.transform.up.y : 1f, dt) && _door.Beside(his, out Vector3 feet) != WayOut.None)
            {
                _stand(feet, his.Heading);
                _walker.Rolls();
            }
        }
    }
}
