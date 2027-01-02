using Idukki.Rules.Vehicles;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>The one state bus that is on the roads round the player: the Super Fast by day, the Minnal by night. When, says RoadTraffic.</summary>
    sealed class StateBus
    {
        readonly GameObject _minnal;
        readonly GameObject _superFast;
        TrafficDriver _out;
        bool _isMinnal;

        public StateBus(GameObject minnal, GameObject superFast)
        {
            _minnal = minnal;
            _superFast = superFast;
        }

        static float Hour => Daylight.Instance ? Daylight.Instance.Hour : 12f;

        bool IsOut => _out && _out.enabled;

        GameObject OfThisHour => RoadTraffic.MinnalRuns(Hour) ? _minnal : _superFast;

        /// <summary>What sets out next when so many drive already: the bus, or one of the others.</summary>
        public GameObject Or(GameObject[] others, int driving)
        {
            bool isOut = IsOut;
            return RoadTraffic.BusIsNext(isOut, driving, Hour) && OfThisHour
                ? OfThisHour
                : others[(isOut ? driving - 1 : driving) % others.Length];
        }

        /// <summary>One has set out.</summary>
        public void Note(GameObject kind, TrafficDriver driver)
        {
            if (kind != OfThisHour)
            {
                return;
            }

            _out = driver;
            _isMinnal = RoadTraffic.MinnalRuns(Hour);
        }

        /// <summary>The bus whose hours are over and that nobody would miss, or null.</summary>
        public TrafficDriver GoesHome(Vector3 player)
        {
            if (!IsOut || _isMinnal == RoadTraffic.MinnalRuns(Hour))
            {
                return null;
            }

            Vector3 at = _out.transform.position;
            return RoadTraffic.BusMayGo(Vector3.Distance(at, player), InView.Sees(at)) ? _out : null;
        }
    }
}
