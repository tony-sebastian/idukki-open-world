using OpenWorld.Rules.Vehicles;
using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>The door of a bus: it opens when the bus stands at a stop, and for the player when he has stopped. When and how fast is the rule's
    /// (Rules/Vehicles/FoldingDoor).</summary>
    public sealed class BusDoor : MonoBehaviour
    {
        [SerializeField]
        VehicleController _bus;

        [SerializeField]
        Transform _second;

        readonly FoldingDoor _door = new FoldingDoor();
        TrafficDriver _driver;
        Quaternion _shut;

        /// <summary>0 shut, 1 open.</summary>
        public float Open => _door.Open;

        /// <param name="second">The other leaf, hanging on this one.</param>
        public void Configure(VehicleController bus, Transform second)
        {
            _bus = bus;
            _second = second;
        }

        void Start()
        {
            _shut = transform.localRotation;
            _driver = _bus.GetComponent<TrafficDriver>();
        }

        void Update()
        {
            bool atAStop = _driver && _driver.enabled ? _driver.AtStop : _bus.Occupied;
            if (_door.Step(atAStop, _bus.SpeedKmh, Time.deltaTime))
            {
                transform.localRotation = Quaternion.Euler(0f, _door.Degrees, 0f) * _shut;
                _second.localRotation = Quaternion.Euler(0f, _door.SecondDegrees, 0f);
            }
        }
    }
}
