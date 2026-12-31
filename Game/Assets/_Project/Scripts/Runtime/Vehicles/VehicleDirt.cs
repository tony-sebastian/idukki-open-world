using Idukki.World;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// The red earth of the hills on a vehicle: it gathers from bare ground, fast from mud, slowly from a wet road; rain and deep water wash it off again. The
    /// paint shader (Idukki/Coachwork) shows it, each vehicle its own.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class VehicleDirt : MonoBehaviour
    {
        const float Every = 0.4f;
        const float FullSpeedKmh = 35f;
        const float FromEarth = 1f / 150f;
        const float FromMud = 1f / 22f;
        const float FromWetRoad = 1f / 420f;
        const float RainWashes = 1f / 260f;
        const float WaterWashes = 1f / 9f;
        static readonly int Id = Shader.PropertyToID("_Dirt");

        [SerializeField, Range(0f, 1f)]
        float _amount = 0.12f;

        [SerializeField]
        Renderer[] _painted = System.Array.Empty<Renderer>();

        VehicleController _vehicle;
        VehicleInWater _water;
        MaterialPropertyBlock _look;
        float _next;
        float _shown = -1f;

        /// <summary>0 washed, 1 covered.</summary>
        public float Amount
        {
            get => _amount;
            set
            {
                _amount = Mathf.Clamp01(value);
                Show();
            }
        }

        public void Configure(Renderer[] painted) => _painted = painted;

        void Awake()
        {
            _vehicle = GetComponent<VehicleController>();
            _water = GetComponent<VehicleInWater>();
        }

        void Start()
        {
            // Everybody else's has been on the road for a while, some longer than others.
            if (!name.Contains("Jeep_A"))
            {
                Vector3 p = transform.position;
                _amount = 0.05f + 0.55f * Mathf.PerlinNoise(p.x * 0.713f + 5f, p.z * 0.713f + 9f);
            }
            Show();
        }

        void Update()
        {
            if ((_next -= Time.deltaTime) > 0f)
            {
                return;
            }

            _next = Every;
            float speed = Mathf.Clamp01(_vehicle.SpeedKmh / FullSpeedKmh);
            float wet = Weather.Instance ? Weather.Instance.Wet : 0f;
            float rain = Weather.Instance ? Weather.Instance.Raining : 0f;
            float gathers =
                speed
                * (
                    _vehicle.OffTheTarmac * Mathf.Lerp(FromEarth, FromMud, Mathf.Max(_vehicle.SoftGround, wet * 0.5f))
                    + (1f - _vehicle.OffTheTarmac) * wet * FromWetRoad
                );
            float washes = rain * RainWashes + (_water && _water.Submerged > 0.25f ? WaterWashes : 0f);
            _amount = Mathf.Clamp01(_amount + (gathers * (1f - _amount * 0.6f) - washes) * Every);
            if (Mathf.Abs(_amount - _shown) > 0.012f)
            {
                Show();
            }
        }

        void Show()
        {
            _shown = _amount;
            _look ??= new MaterialPropertyBlock();
            foreach (Renderer r in _painted)
            {
                if (r)
                {
                    r.GetPropertyBlock(_look);
                    _look.SetFloat(Id, _amount);
                    r.SetPropertyBlock(_look);
                }
            }
        }
    }
}
