using System.Linq;
using OpenWorld.Core;
using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>What a tank that goes up does to what stands near: other vehicles are thrown and struck, and the player is hurt
    /// (Rules/Vehicles/Condition).</summary>
    static class Blast
    {
        public static void Of(VehicleController vehicle, Vector3 middle)
        {
            foreach (VehicleController other in VehicleController.All.Where(v => v != vehicle).ToList())
            {
                Throw(other, middle);
            }

            Harm(Him.Here, vehicle, middle);
        }

        static void Throw(VehicleController other, Vector3 middle)
        {
            Vector3 push = other.transform.position - middle;
            float force = Condition.BlastAt(push.magnitude);
            if (force <= 0f)
            {
                return;
            }

            push.Normalize();
            other.GetComponent<Rigidbody>().AddForce((push + Vector3.up * 0.5f) * (other.Spec.MassKg * 5f * force), ForceMode.Impulse);
            if (other.TryGetComponent(out VehicleDamage damage))
            {
                damage.Hit(other.transform.position - push, push, Condition.BlastBlow * force);
            }
        }

        static void Harm(IHim he, VehicleController vehicle, Vector3 middle)
        {
            if (he == null)
            {
                return;
            }

            float harm = Condition.BlastHarm(Vector3.Distance(he.At, middle), Him.Drives(vehicle));
            if (harm > 0f)
            {
                he.Hurt(harm);
            }
        }
    }
}
