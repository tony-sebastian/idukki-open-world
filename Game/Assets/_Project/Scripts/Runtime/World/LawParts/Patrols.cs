using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using Idukki.Rules.People;
using Idukki.Vehicles;
using UnityEngine;

namespace Idukki.World
{
    /// <summary>The patrol's jeeps: they set out on a road where he does not see them appear, drive to him, and stand empty once the constables are
    /// down.</summary>
    sealed class Patrols
    {
        const float RoadWideEnough = 2f;
        const float Eyes = 1.9f;
        const float EmptyFor = 45f; // seconds an empty jeep stands there when it is over
        const int Tries = 40;

        readonly GameObject _kind;
        readonly Transform _parent;
        readonly Constables _constables;
        readonly List<TrafficDriver> _coming = new List<TrafficDriver>();
        readonly List<TrafficDriver> _empty = new List<TrafficDriver>();

        public Patrols(GameObject kind, Transform parent, Constables constables)
        {
            _kind = kind;
            _parent = parent;
            _constables = constables;
        }

        /// <summary>How many are on their way.</summary>
        public int Coming => _coming.Count;

        public bool See(Vector3 head) => _coming.Any(j => j && Sight.Clear(j.transform.position + Vector3.up * Eyes, head));

        /// <summary>It is over: who is on the way drives on, the empty ones are fetched.</summary>
        public void DriveOn()
        {
            foreach (TrafficDriver jeep in _coming.FindAll(j => j))
            {
                jeep.Hunting = null;
            }

            foreach (TrafficDriver jeep in _empty.FindAll(j => j))
            {
                Object.Destroy(jeep.gameObject, EmptyFor);
            }

            _coming.Clear();
            _empty.Clear();
        }

        /// <param name="men">How many sit in a jeep.</param>
        public void Step(PlayerSession player, int men)
        {
            Vector3 him = player.transform.position;
            _coming.RemoveAll(j => !j);
            _empty.RemoveAll(j => !j);
            foreach (TrafficDriver jeep in _empty.FindAll(j => Pursuit.IsLeftBehind(Far(j, him))))
            {
                Remove(jeep);
            }

            foreach (TrafficDriver jeep in _coming.ToArray())
            {
                Drive(jeep, player, men);
            }
        }

        /// <summary>Sends one from a road some way off. False when there is no road to come by.</summary>
        public bool Send(Vector3 him)
        {
            RoadGraph road = RoadGraph.Instance;
            var starts = new List<int>();
            road.Around(him, Pursuit.SetsOutWithin, starts);
            starts.RemoveAll(i => !StartsAt(road, i, him));
            if (starts.Count == 0)
            {
                return false;
            }

            for (int tries = 0; tries < Tries; tries++)
            {
                Vector3 from = road.Point(starts[Random.Range(0, starts.Count)]);
                bool taken = Physics.CheckSphere(from + Vector3.up * 2.2f, 1.8f, ~0, QueryTriggerInteraction.Ignore);
                if (taken || InView.Sees(from))
                {
                    continue;
                }

                var way = new List<int>();
                if (!Route.Find(road, from, him, way) || way.Count < 3)
                {
                    continue;
                }

                var jeep = Object
                    .Instantiate(_kind, new Vector3(0f, -500f, 0f), Quaternion.identity, _parent)
                    .GetComponent<TrafficDriver>();
                jeep.Hunting = him;
                jeep.SetOff(way[0], way[1], Random.Range(1, 9999));
                _coming.Add(jeep);
                break;
            }

            return true;
        }

        static bool StartsAt(RoadGraph road, int at, Vector3 him)
        {
            Vector3 p = road.Point(at);
            if (Vector3.Distance(p, him) < Pursuit.SetsOutBeyond || road.HalfWidth(at) < RoadWideEnough)
            {
                return false;
            }

            return !WorldStreamer.Instance || WorldStreamer.Instance.IsLoaded(p);
        }

        static float Far(TrafficDriver jeep, Vector3 him) => Vector3.Distance(jeep.transform.position, him);

        void Drive(TrafficDriver jeep, PlayerSession player, int men)
        {
            Vector3 him = player.transform.position;
            jeep.Hunting = him;
            float far = Far(jeep, him);
            float theirs = jeep.GetComponent<VehicleController>().SpeedKmh;
            float his = player.Vehicle ? player.Vehicle.SpeedKmh : 0f;
            if (Pursuit.GetDown(far, player.Vehicle, his, theirs, jeep.StuckFor))
            {
                jeep.Park();
                _coming.Remove(jeep);
                _empty.Add(jeep);
                _constables.GetDownFrom(jeep.transform, men);
            }
            else if (Pursuit.PatrolLost(far, jeep.StuckFor))
            {
                LetGo(jeep);
            }
        }

        // Another is sent for it. One that he looks at does not vanish before his eyes: it goes on by itself until it is over or he is far away.
        void LetGo(TrafficDriver jeep)
        {
            if (!InView.Sees(jeep.transform.position))
            {
                Remove(jeep);
                return;
            }

            jeep.Hunting = null;
            _coming.Remove(jeep);
            _empty.Add(jeep);
        }

        void Remove(TrafficDriver jeep)
        {
            _coming.Remove(jeep);
            _empty.Remove(jeep);
            Object.Destroy(jeep.gameObject);
        }
    }
}
