using Idukki.World;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>Where he comes to after he was knocked out: at the last safe place, or at home when his vehicle has gone up in flames round him.</summary>
    sealed class WakingUp
    {
        const float VehicleOverTheGround = 0.4f;
        const float FeetOverTheGround = 0.05f;

        readonly PlayerWalker _walker;
        readonly LastSafePlace _safe;

        public WakingUp(PlayerWalker walker, LastSafePlace safe)
        {
            _walker = walker;
            _safe = safe;
        }

        public void Up(VehicleController drives)
        {
            if (drives && !PlayersVehicle.Usable(drives) && AtHome())
            {
                return;
            }

            if (!_safe.Known)
            {
                return;
            }

            if (drives)
            {
                drives.Teleport(_safe.Position + Vector3.up * VehicleOverTheGround, Quaternion.Euler(0f, _safe.Heading, 0f));
            }
            else
            {
                _walker.Teleport(_safe.Position + Vector3.up * FeetOverTheGround, _safe.Heading);
            }
        }

        bool AtHome()
        {
            House home = HomeLife.Home();
            if (!home || !_walker.TryGetComponent(out HomeLife life))
            {
                return false;
            }

            life.StandInside(home);
            life.BringVehicleHome();
            return true;
        }
    }
}
