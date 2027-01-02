using UnityEngine;

namespace OpenWorld.Vehicles
{
    /// <summary>
    /// An instrument with a needle: the speedometer on a dashboard or a handlebar. It reads the vehicle it is fitted to, so what
    /// the dial says and what the HUD says can never differ. The object faces away from the driver (its +Z points into the dial);
    /// the needle is a child whose own "up" is the way it points.
    /// </summary>
    public sealed class Dial : MonoBehaviour
    {
        public enum Reading
        {
            Speed,
            Revs,
            Fuel,
            Heat,
            Charge,
            Oil,
        }

        [SerializeField]
        VehicleController _vehicle;

        [SerializeField]
        Transform _needle;

        [SerializeField]
        Reading _reading = Reading.Speed;

        [SerializeField]
        float _fullScale = 120f; // the value at the end of the scale (km/h, or rpm)

        [SerializeField]
        float _sweep = 270f; // degrees from the zero mark round to full scale

        [SerializeField]
        float _settle = 9f; // how briskly the needle follows

        float _shown;

        public void Configure(VehicleController vehicle, Transform needle, Reading reading, float fullScale, float sweep = 270f)
        {
            _vehicle = vehicle;
            _needle = needle;
            _reading = reading;
            _fullScale = fullScale;
            _sweep = sweep;
            if (reading is not (Reading.Speed or Reading.Revs))
            {
                _settle = 2f;
            }
        }

        public Reading Shows => _reading;

        /// <summary>Needle angle in degrees clockwise from straight up, as the driver sees it, for a value on a scale.</summary>
        public static float AngleFor(float value, float fullScale, float sweep) =>
            Mathf.Lerp(-sweep * 0.5f, sweep * 0.5f, Mathf.Clamp01(value / Mathf.Max(1e-3f, fullScale)));

        /// <summary>What the needle is showing now, in the dial's own units.</summary>
        public float Shown => _shown;

        void LateUpdate()
        {
            if (!_vehicle || !_needle)
            {
                return;
            }

            float value = _reading switch
            {
                Reading.Speed => _vehicle.SpeedKmh,
                Reading.Fuel => _vehicle.Occupied ? _vehicle.Fuel : 0f,
                Reading.Heat => _vehicle.Occupied ? _vehicle.Heat : 0f,
                Reading.Charge => !_vehicle.Occupied ? 0.5f : 0.52f + 0.14f * Mathf.InverseLerp(700f, 2200f, _vehicle.EngineRpm),
                Reading.Oil => !_vehicle.Occupied ? 0f : 0.38f + 0.34f * Mathf.InverseLerp(500f, 2400f, _vehicle.EngineRpm),
                _ => _vehicle.Occupied ? _vehicle.EngineRpm : 0f,
            };
            _shown = Mathf.Lerp(_shown, value, 1f - Mathf.Exp(-_settle * Time.deltaTime));
            float a = AngleFor(_shown, _fullScale, _sweep) * Mathf.Deg2Rad;
            _needle.localRotation = Quaternion.LookRotation(Vector3.forward, new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0f));
        }
    }
}
