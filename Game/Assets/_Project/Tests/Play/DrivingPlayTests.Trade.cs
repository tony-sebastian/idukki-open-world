using System.Collections;
using System.Linq;
using Idukki.People;
using Idukki.Player;
using Idukki.UI;
using Idukki.Vehicles;
using Idukki.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        [UnityTest, Timeout(600000)]
        public IEnumerator SomebodySweepsAYardWithTheBroomOnTheGround()
        {
            yield return OnFoot();
            Person one = Person
                .All.Where(p => p.Does == Person.Habit.Sweep)
                .OrderBy(p => (p.transform.position - _startPosition).sqrMagnitude)
                .FirstOrDefault();
            Assert.IsNotNull(one, "somebody sweeps");
            Vector3 at = one.transform.position;
            _player.GetComponent<PlayerWalker>().Teleport(at + one.transform.forward * 9f + Vector3.up * 2f, 0f);
            yield return Settled();
            one = Person.All.Where(p => p.Does == Person.Habit.Sweep).OrderBy(p => (p.transform.position - at).sqrMagnitude).First();
            one.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Seconds(2f);
            var broom = one.GetComponentInChildren<Broom>();
            Assert.IsNotNull(broom);
            float worst = 0f;
            Vector3 was = broom.transform.position;
            float moved = 0f;
            for (int i = 0; i < 4 * FramesPerSecond; i++)
            {
                yield return Frame();
                worst = Mathf.Max(worst, Mathf.Abs(broom.transform.TransformPoint(Vector3.down * 0.82f).y - one.transform.position.y));
                moved += (broom.transform.position - was).magnitude;
                was = broom.transform.position;
            }
            Debug.Log($"IDUKKI_BROOM at most {worst:0.00} m off the ground, moved {moved:0.0} m");
            Assert.Greater(moved, 1f, "it is moved");
            yield return ShowMe(
                "sweeping",
                one.transform.TransformPoint(new Vector3(1.9f, 1.3f, 2.6f)),
                one.transform.TransformPoint(new Vector3(0f, 0.75f, 0.2f))
            );
            Assert.Less(worst, 0.35f, "its ribs are on the ground");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ALoadIsTakenFromATraderAndPaidForWhole()
        {
            var work = _player.GetComponent<GoodsWork>();
            var fares = _player.GetComponent<FareWork>();
            Assert.AreEqual(116, GoodsWork.PayFor(1000f, false));
            Assert.AreEqual(70, GoodsWork.PayFor(1000f, true));
            string[] trades =
            {
                "Cardamom traders",
                "Pepper and coffee",
                "Rice and flour mill",
                "Seeds and manure",
                "Vegetables and fruits",
            };
            Shop Trader() =>
                Shop
                    .All.Where(s => trades.Contains(s.Trade))
                    .OrderBy(s => (s.transform.position - _vehicle.transform.position).sqrMagnitude)
                    .FirstOrDefault();
            var go = MapTravel.Make();
            foreach (
                var village in Object
                    .FindAnyObjectByType<MapNames>()
                    .Entries.Where(e => e.What is MapNames.Kind.Place or MapNames.Kind.Important)
                    .Select(e => new Vector3(e.At.x, _startPosition.y, e.At.y))
                    .Where(WorldStreamer.Instance.Exists)
                    .OrderBy(p => (p - _startPosition).sqrMagnitude)
                    .Take(24)
            )
            {
                if (Trader())
                {
                    break;
                }

                go.Go(village);
                yield return null;
                for (int i = 0; i < 4000 && go.Going; i++)
                {
                    yield return null;
                }

                yield return Settled();
            }
            Shop shop = Trader();
            Assert.IsNotNull(shop, "a trader in one of the nearest villages");
            RoadGraph road = RoadGraph.Instance;
            void Put(Vector3 near)
            {
                int at = Route.Nearest(road, near);
                var on = new System.Collections.Generic.List<int>();
                road.Next(at, on);
                Vector3 way = on.Count > 0 ? road.Point(on[0]) - road.Point(at) : Vector3.forward;
                way.y = 0f;
                _vehicle.Teleport(road.Point(at) + Vector3.up * 0.7f, Quaternion.LookRotation(way));
            }
            Put(shop.transform.position);
            yield return Settled();
            Hold(Key.Space);
            yield return Seconds(3f);
            Assert.IsNotEmpty(
                work.Offer,
                $"he stands {Vector3.Distance(shop.transform.position, _vehicle.transform.position):0} m from {shop.Trade}"
            );
            Assert.AreEqual(work.Offer, fares.Offer);
            int money = Idukki.Core.SaveGame.Current.Money;
            Hold();
            yield return Tap(Key.T);
            Assert.AreEqual(GoodsWork.Stage.Loading, work.Now);
            Assert.AreEqual(FareWork.Stage.Off, fares.Now);
            yield return Seconds(6f);
            Assert.AreEqual(GoodsWork.Stage.Carrying, work.Now);
            Assert.IsNotEmpty(work.DestinationName);
            Assert.IsNotNull(WorldMap.Goal);
            yield return ShowMe(
                "load",
                _vehicle.transform.TransformPoint(new Vector3(-2.6f, 1.7f, -4.2f)),
                _vehicle.transform.TransformPoint(new Vector3(0f, 0.4f, -0.8f))
            );
            int pay = work.Pay;
            Put(work.Destination);
            yield return Settled();
            for (int i = 0; i < 300 && work.Now != GoodsWork.Stage.None; i++)
            {
                yield return Frame();
            }

            Assert.AreEqual(GoodsWork.Stage.None, work.Now, "handed over");
            Assert.That(Idukki.Core.SaveGame.Current.Money - money, Is.InRange(Mathf.RoundToInt(pay * 0.3f), pay));
            Idukki.Core.SaveGame.Current.Money = money;
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ABusDrivesTheRoadStopsAtTheShelterAndCanBeDriven()
        {
            GameObject kind = Resources
                .FindObjectsOfTypeAll<TrafficDriver>()
                .First(t => t.name.Contains("Bus_Minnal") && !t.gameObject.scene.IsValid())
                .gameObject;
            RoadGraph road = RoadGraph.Instance;
            yield return OnFoot();
            // The nearest village with a shelter: not every one has one.
            BusStop stop = null;
            var go = MapTravel.Make();
            foreach (
                var village in Object
                    .FindAnyObjectByType<MapNames>()
                    .Entries.Where(e => e.What is MapNames.Kind.Place or MapNames.Kind.Important)
                    .Select(e => new Vector3(e.At.x, _startPosition.y, e.At.y))
                    .Where(WorldStreamer.Instance.Exists)
                    .OrderBy(p => (p - _startPosition).sqrMagnitude)
                    .Take(24)
            )
            {
                stop = BusStop.All.OrderBy(b => (b.transform.position - _player.transform.position).sqrMagnitude).FirstOrDefault();
                if (stop)
                {
                    break;
                }

                go.Go(village);
                yield return null;
                for (int i = 0; i < 4000 && go.Going; i++)
                {
                    yield return null;
                }

                yield return Settled();
            }
            Assert.IsNotNull(stop, "a shelter in one of the nearest villages");
            // Beside the shelter as one who waits. In the road before it the driver sees him, and waits for him to go (P-0147).
            _player.GetComponent<PlayerWalker>().Teleport(stop.transform.position + stop.transform.right * 6f + Vector3.up * 1.5f, 0f);
            yield return Settled();
            // It comes along the road that passes the shelter, from seventy metres before it.
            var near = new System.Collections.Generic.List<int>();
            var next = new System.Collections.Generic.List<int>();
            road.Around(stop.transform.position, 14f, near);
            near = near.Where(i => road.HalfWidth(i) >= 2.2f).ToList();
            Assert.IsNotEmpty(near, "a road beside the shelter");
            int at = near.OrderBy(i => (road.Point(i) - stop.transform.position).sqrMagnitude).First();
            int towards = at;
            int dir = 1;
            int k = at;
            while (k > 0 && road.SameRoad(k, k - 1) && (road.Point(k) - road.Point(at)).magnitude < 60f)
            {
                k--;
            }

            if ((road.Point(k) - road.Point(at)).magnitude < 25f)
            {
                k = at;
                dir = -1;
                while (k + 1 < road.Count && road.SameRoad(k, k + 1) && (road.Point(k) - road.Point(at)).magnitude < 60f)
                {
                    k++;
                }
            }
            towards = k + dir;
            var bus = Object.Instantiate(kind, new Vector3(0f, -500f, 0f), Quaternion.identity).GetComponent<TrafficDriver>();
            yield return null;
            bus.SetOff(k, towards, 5);
            var vehicle = bus.GetComponent<VehicleController>();
            float fastest = 0f;
            float tilt = 1f;
            bool stood = false;
            Vector3 from = road.Point(k);
            yield return Seconds(1.5f);
            for (int i = 0; i < 70 * FramesPerSecond && !stood; i++)
            {
                yield return Frame();
                fastest = Mathf.Max(fastest, vehicle.SpeedKmh);
                tilt = Mathf.Min(tilt, vehicle.transform.up.y);
                stood |= bus.AtStop;
                if (i == 60)
                {
                    Transform b = vehicle.transform;
                    yield return ShowMe(
                        "bus_on_the_road",
                        b.TransformPoint(new Vector3(-6.5f, 1.4f, 8.5f)),
                        b.TransformPoint(new Vector3(0f, 0.6f, 0.4f))
                    );
                    yield return ShowMe(
                        "bus_inside",
                        b.TransformPoint(new Vector3(0.05f, 1.35f, 2.4f)),
                        b.TransformPoint(new Vector3(0f, 0.7f, -3f))
                    );
                }
            }
            Debug.Log(
                $"IDUKKI_BUS fastest {fastest:0} km/h, least upright {tilt:0.00}, stopped {stood}, went {(vehicle.transform.position - from).magnitude:0} m"
            );
            Assert.Greater(fastest, 8f, "it drives");
            Assert.Greater(tilt, 0.8f, "and stays on its wheels");
            Assert.IsTrue(stood, "it stops at the shelter");
            yield return ShowMe(
                "bus_at_the_stop",
                vehicle.transform.TransformPoint(new Vector3(-7f, 2f, 7f)),
                vehicle.transform.TransformPoint(new Vector3(0f, 0.6f, 0f))
            );
            yield return HeTakesItAndDrives(vehicle);
            yield return ShowMe(
                "bus_driver",
                vehicle.transform.TransformPoint(new Vector3(2.6f, 1.5f, 4.4f)),
                vehicle.transform.TransformPoint(new Vector3(0.7f, 1.05f, 2.8f))
            );
            _player.GetInto(_jeep);
            yield return Seconds(0.3f);
            Object.Destroy(bus.gameObject);
        }

        IEnumerator HeTakesItAndDrives(Idukki.Vehicles.VehicleController vehicle)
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
