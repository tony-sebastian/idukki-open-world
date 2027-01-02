using System;
using OpenWorld.Core;
using OpenWorld.Rules.Vehicles;
using OpenWorld.Rules.Water;
using UnityEngine;

namespace OpenWorld.Player
{
    /// <summary>
    /// He leaves his vehicle, whatever it does: steps out, swims out, or leaps off it with its speed. Which of them, and how, are rules
    /// (Rules/Vehicles: Alighting, AskingOut).
    /// </summary>
    public sealed class LeavingIt
    {
        readonly AskingOut _asks = new AskingOut();
        readonly DoorOut _door;
        readonly PlayerWalker _walker;
        readonly Action<Vector3, float> _stand;

        /// <param name="stand">Puts him on foot at a place, facing so many degrees.</param>
        public LeavingIt(DoorOut door, PlayerWalker walker, Action<Vector3, float> stand)
        {
            _door = door;
            _walker = walker;
            _stand = stand;
        }

        /// <summary>What his key for it says.</summary>
        public void Asked(PlayersVehicle his, bool pressed, bool holds, float dt)
        {
            bool atOnce = Alighting.AtOnce(his.It.SpeedKmh, DoorOut.WaterIn(his), his.It.AnyWheelGrounded);
            if (_asks.Step(pressed, holds, atOnce, dt))
            {
                Goes(his);
            }
        }

        /// <summary>He goes. False only where there is no room for him anywhere round it.</summary>
        public bool Goes(PlayersVehicle his)
        {
            WayOut way = _door.Leave(his, out Vector3 feet);
            if (way == WayOut.None)
            {
                return false;
            }

            Vector3 speed = his.Body.linearVelocity;
            Vector3 outwards = Vector3.ProjectOnPlane(feet - his.It.transform.position, Vector3.up).normalized;
            _stand(feet, his.Heading);
            if (way == WayOut.Leaping)
            {
                his.GoesOnAlone();
                _walker.Leaps(Alighting.Leap(speed.ToRule(), outwards.ToRule()).ToEngine(), Time.deltaTime);
            }
            else if (way == WayOut.Swimming)
            {
                _walker.Floats(Wading.BrokenFall(speed.ToRule()).ToEngine());
            }

            return true;
        }
    }
}
