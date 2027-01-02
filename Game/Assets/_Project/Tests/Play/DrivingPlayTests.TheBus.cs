using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        [UnityTest, Timeout(900000)]
        public IEnumerator ABusDrivesTheRoadStopsAtTheShelterAndCanBeDriven()
        {
            TrafficDriver kind = Resources
                .FindObjectsOfTypeAll<TrafficDriver>()
                .First(t => t.name.Contains("Bus_Minnal") && !t.gameObject.scene.IsValid());
            yield return OnFoot();
            BusStop Nearest() =>
                BusStop.All.OrderBy(b => (b.transform.position - _player.transform.position).sqrMagnitude).FirstOrDefault();
            yield return ThroughTheVillagesUntil(() => Nearest()); // not every village has one
            BusStop stop = Nearest();
            Assert.IsNotNull(stop, "a shelter in one of the nearest villages");
            // Beside the shelter as one who waits. In the road before it the driver sees him, and waits for him to go (P-0147).
            _player.GetComponent<PlayerWalker>().Teleport(stop.transform.position + stop.transform.right * 6f + Vector3.up * 1.5f, 0f);
            yield return Settled();
            (int from, int towards) = TheWayPast(stop);
            TrafficDriver bus = Object.Instantiate(kind, new Vector3(0f, -500f, 0f), Quaternion.identity);
            yield return null;
            bus.SetOff(from, towards, 5);
            yield return ItDrivesAndStopsAtTheShelter(bus);
            var vehicle = bus.GetComponent<VehicleController>();
            yield return ShowBus(vehicle, "bus_at_the_stop", new Vector3(-7f, 2f, 7f), new Vector3(0f, 0.6f, 0f));
            yield return HeTakesItAndDrives(vehicle);
            yield return ShowBus(vehicle, "bus_driver", new Vector3(2.6f, 1.5f, 4.4f), new Vector3(0.7f, 1.05f, 2.8f));
            _player.GetInto(_jeep);
            yield return Seconds(0.3f);
            Object.Destroy(bus.gameObject);
        }

        static IEnumerator ShowBus(VehicleController bus, string what, Vector3 from, Vector3 at) =>
            ShowMe(what, bus.transform.TransformPoint(from), bus.transform.TransformPoint(at));

        // Along the road that passes the shelter, from sixty metres before it: the point of the road and the next towards the shelter.
        static (int From, int Towards) TheWayPast(BusStop stop)
        {
            RoadGraph road = RoadGraph.Instance;
            var near = new List<int>();
            road.Around(stop.transform.position, 14f, near);
            near = near.Where(i => road.HalfWidth(i) >= 2.2f).ToList();
            Assert.IsNotEmpty(near, "a road beside the shelter");
            int at = near.OrderBy(i => (road.Point(i) - stop.transform.position).sqrMagnitude).First();
            float Gone(int i) => (road.Point(i) - road.Point(at)).magnitude;
            int k = at;
            while (k > 0 && road.SameRoad(k, k - 1) && Gone(k) < 60f)
            {
                k--;
            }

            if (Gone(k) >= 25f)
            {
                return (k, k + 1);
            }

            k = at;
            while (k + 1 < road.Count && road.SameRoad(k, k + 1) && Gone(k) < 60f)
            {
                k++;
            }

            return (k, k - 1);
        }

        static IEnumerator ItDrivesAndStopsAtTheShelter(TrafficDriver bus)
        {
            var vehicle = bus.GetComponent<VehicleController>();
            Vector3 from = vehicle.transform.position;
            float fastest = 0f;
            float tilt = 1f;
            bool stood = false;
            yield return Seconds(1.5f);
            for (int i = 0; i < 70 * FramesPerSecond && !stood; i++)
            {
                yield return Frame();
                fastest = Mathf.Max(fastest, vehicle.SpeedKmh);
                tilt = Mathf.Min(tilt, vehicle.transform.up.y);
                stood |= bus.AtStop;
                if (i == 60)
                {
                    yield return ShowBus(vehicle, "bus_on_the_road", new Vector3(-6.5f, 1.4f, 8.5f), new Vector3(0f, 0.6f, 0.4f));
                    yield return ShowBus(vehicle, "bus_inside", new Vector3(0.05f, 1.35f, 2.4f), new Vector3(0f, 0.7f, -3f));
                }
            }

            float went = (vehicle.transform.position - from).magnitude;
            Debug.Log($"IDUKKI_BUS fastest {fastest:0} km/h, least upright {tilt:0.00}, stopped {stood}, went {went:0} m");
            Assert.Greater(fastest, 8f, "it drives");
            Assert.Greater(tilt, 0.8f, "and stays on its wheels");
            Assert.IsTrue(stood, "it stops at the shelter");
        }

        IEnumerator HeTakesItAndDrives(OpenWorld.Vehicles.VehicleController vehicle)
        {
            Assert.IsTrue(_player.GetInto(vehicle));
            yield return Seconds(1f);
            float was = vehicle.SpeedKmh;
            // Straight on from the shelter: what stands across the junction may end it (it did, P-0102), so what counts is the fastest he went.
            float drove = was;
            Hold(Key.W);
            for (int i = 0; i < 5 * FramesPerSecond; i++)
            {
                yield return Frame();
                drove = Mathf.Max(drove, vehicle.SpeedKmh);
            }

            Hold();
            Assert.Greater(drove, was + 4f, "he drives it");
        }
    }
}
