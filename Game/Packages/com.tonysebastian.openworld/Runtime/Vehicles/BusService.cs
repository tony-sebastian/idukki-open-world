using OpenWorld.Rules.Vehicles;
using OpenWorld.World;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>A bus and the shelters along its road: it stops at each once and stands there a while (Rules/Vehicles/BusStops).</summary>
    public sealed class BusService
    {
        BusStop _served;
        float _stands;

        /// <summary>It stands at a stop.</summary>
        public bool AtStop => _stands > 0f;

        /// <summary>How fast it may be for the next shelter that lies ahead beside the road.</summary>
        public float Speed(Transform bus, float kmh, float dt)
        {
            _stands -= dt;
            if (AtStop)
            {
                return 0f;
            }

            float next = float.MaxValue;
            foreach (BusStop stop in BusStop.All)
            {
                Vector3 to = stop.transform.position - bus.position;
                float ahead = Vector3.Dot(to, bus.forward);
                if (stop == _served)
                {
                    if (BusStops.LeftBehind(to.magnitude))
                    {
                        _served = null;
                    }

                    continue;
                }

                if (!BusStops.Serves(ahead, Vector3.Dot(to, bus.right), to.y))
                {
                    continue;
                }

                if (BusStops.IsThere(ahead, kmh))
                {
                    _stands = BusStops.StandsFor;
                }

                if (AtStop || BusStops.Missed(ahead))
                {
                    _served = stop;
                }
                else
                {
                    next = Mathf.Min(next, BusStops.Speed(ahead));
                }
            }

            return AtStop ? 0f : next;
        }
    }
}
