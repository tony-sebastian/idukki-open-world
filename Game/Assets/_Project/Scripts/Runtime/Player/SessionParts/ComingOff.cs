using System;
using Idukki.Rules.Vehicles;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>He comes off a motorcycle that goes down. When, is the rule's (Rules/Vehicles/ComesOff).</summary>
    sealed class ComingOff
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
