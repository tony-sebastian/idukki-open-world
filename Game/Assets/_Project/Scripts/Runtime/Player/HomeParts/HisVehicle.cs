using Idukki.Rules.Home;
using Idukki.World;
using OpenWorld.Vehicles;
using UnityEngine;

namespace Idukki.Player
{
    /// <summary>The vehicle that is his own: it stands whole in the yard of the house he is at when he has slept (Rules/Home/Yard).</summary>
    sealed class HisVehicle
    {
        VehicleController _it;

        public void Is(VehicleController vehicle)
        {
            _it = vehicle;
            if (_it && _it.TryGetComponent(out VehicleDamage damage))
            {
                damage.KeepWhenCleared = true;
            }
        }

        /// <summary>Has it standing in the yard, repaired, unless it is there already and whole.</summary>
        public void BringTo(House home)
        {
            if (!_it || !home)
            {
                return;
            }

            Transform its = _it.transform;
            bool hurt = _it.TryGetComponent(out VehicleDamage damage) && damage.Health < VehicleDamage.Full;
            bool there = Yard.StandsThere(_it.gameObject.activeSelf, Vector3.Distance(its.position, home.Parking.position), its.up.y);
            if (!Yard.MustBeBrought(there, hurt))
            {
                return;
            }

            _it.gameObject.SetActive(true);
            if (damage)
            {
                damage.Repair();
            }

            _it.Refuel();
            _it.Teleport(home.Parking.position, home.Parking.rotation);
        }
    }
}
