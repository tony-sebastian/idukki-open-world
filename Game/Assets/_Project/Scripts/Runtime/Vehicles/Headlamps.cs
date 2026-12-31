using System;
using System.Collections.Generic;
using Idukki.Controls;
using Idukki.Player;
using Idukki.Rendering;
using Idukki.Rules.Vehicles;
using Idukki.World;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// The lamps of a vehicle. Drivers switch them on when it gets dark; the player's come on by themselves too, until he uses the switch. Both head lamps
    /// are one light, thrown forward and a little down; the glass glows on every vehicle, but only the nearest ones light the road. When they are on and how
    /// bright is the rule's (Rules/Vehicles/Lamps); here the glass is lit and the beam made.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class Headlamps : MonoBehaviour
    {
        [NoAutoStaticsCleanup]
        public static readonly List<Headlamps> All = new List<Headlamps>();

        const float FullBeam = 1500f;

        // A little higher than the glass: grazing light from lamp height hardly shows on tar.
        static readonly Vector3 OverTheGlass = new Vector3(0f, 0.55f, 0.35f);

        [SerializeField]
        Glass[] _glass = Array.Empty<Glass>();

        [SerializeField]
        Vector3 _at;

        [SerializeField]
        float _strength = 1f;

        readonly Lamps _lamps = new Lamps();
        VehicleController _vehicle;
        VehicleDamage _damage;
        LampGlass _glows;

        public static bool AnyOn
        {
            get
            {
                foreach (Headlamps h in All)
                {
                    if (h.On)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        public Light Light { get; private set; }

        public bool On => _lamps.On;

        bool IsHis
        {
            get
            {
                PlayerSession player = PlayerSession.Instance;
                return player && player.Vehicle == _vehicle;
            }
        }

        public void Configure(Glass[] glass, Vector3 at, float strength)
        {
            _glass = glass;
            _at = at;
            _strength = strength;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => All.Clear();

        void Awake()
        {
            _vehicle = GetComponent<VehicleController>();
            _damage = GetComponent<VehicleDamage>();
            _glows = new LampGlass(_glass);
        }

        void OnEnable() => All.Add(this);

        void OnDisable()
        {
            All.Remove(this);
            if (Light)
            {
                Light.enabled = false;
            }
        }

        void Update()
        {
            bool his = IsHis;
            bool dead = (_damage && _damage.Wrecked) || _vehicle.Drowned;
            _lamps.Step(Daylight.Dark, his && GameControls.Instance.Lamps.WasPressedThisFrame(), dead, _vehicle.Occupied);
            _glows.Glow(On, Lamps.Tail(On, _vehicle.Braking, _vehicle.Occupied, dead));
            Shine(On && (his || IsAmongTheNearest()));
        }

        void Shine(bool lights)
        {
            if (lights && !Light)
            {
                Light = Beam();
            }

            if (!Light)
            {
                return;
            }

            Light.enabled = lights;
            Light.intensity = FullBeam * _strength * Lamps.Beam(Daylight.Dark);
        }

        Light Beam()
        {
            var go = new GameObject("Beam");
            go.transform.SetParent(transform, false);
            go.transform.SetLocalPositionAndRotation(_at + OverTheGlass, Quaternion.Euler(3.2f, 0f, 0f));
            var beam = go.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.range = 75f;
            beam.spotAngle = 56f;
            beam.innerSpotAngle = 8f;
            beam.color = new Color(1f, 0.93f, 0.80f);
            beam.shadows = LightShadows.None;
            beam.renderMode = LightRenderMode.ForcePixel;
            return beam;
        }

        // Of those that are on, one of the so many nearest to the camera.
        bool IsAmongTheNearest()
        {
            Camera eye = Camera.main;
            if (!eye)
            {
                return false;
            }

            Vector3 from = eye.transform.position;
            float own = Vector3.Distance(transform.position, from);
            int nearer = 0;
            foreach (Headlamps h in All)
            {
                if (h.On && Vector3.Distance(h.transform.position, from) < own)
                {
                    nearer++;
                }
            }

            QualityLevels levels = QualityLevels.Instance;
            return Lamps.BeamLit(own, nearer, Lamps.MostBeams(levels ? (int)levels.Current : 2));
        }

        [Serializable]
        public struct Glass
        {
            public Renderer Of;
            public int Part;
            public bool Tail;
        }
    }
}
