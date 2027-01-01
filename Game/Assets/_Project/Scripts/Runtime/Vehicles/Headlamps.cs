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
    /// are one light, thrown forward and a little down, except on the vehicle he drives: there each lamp throws its own (P-0116). The glass glows on every
    /// vehicle, but only the nearest ones light the road. When they are on and how bright is the rule's (Rules/Vehicles/Lamps); here the glass is lit and the
    /// beam made.
    /// </summary>
    [RequireComponent(typeof(VehicleController))]
    public sealed class Headlamps : MonoBehaviour
    {
        [NoAutoStaticsCleanup]
        public static readonly List<Headlamps> All = new List<Headlamps>();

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
        LampBeams _beams;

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

        /// <summary>The beams thrown, none before the first evening.</summary>
        public IReadOnlyList<Light> Beams => _beams.All;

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
            _beams = new LampBeams(transform, _glass, _at, _strength);
        }

        void OnEnable() => All.Add(this);

        void OnDisable()
        {
            All.Remove(this);
            _beams.PutOut();
        }

        void Update()
        {
            bool his = IsHis;
            bool dead = (_damage && _damage.Wrecked) || _vehicle.Drowned;
            _lamps.Step(Daylight.Dark, his && GameControls.Instance.Lamps.WasPressedThisFrame(), dead, _vehicle.Occupied);
            _glows.Glow(
                On,
                Lamps.Tail(On, _vehicle.Braking, _vehicle.Occupied, dead),
                Lamps.Backwards(_vehicle.Gear, _vehicle.Occupied, dead)
            );
            if (On && (his || IsAmongTheNearest()))
            {
                _beams.Shine(his, Lamps.Beam(Daylight.Dark));
            }
            else
            {
                _beams.PutOut();
            }
        }

        /// <summary>Adds the beams to a list, without making garbage: it is asked at every picture.</summary>
        public void Tell(List<Light> shining)
        {
            for (int i = 0; i < _beams.All.Count; i++)
            {
                shining.Add(_beams.All[i]);
            }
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
            public bool Reverse;

            /// <summary>At the front: it throws light on the road.</summary>
            public bool Front => !Tail && !Reverse;
        }
    }
}
