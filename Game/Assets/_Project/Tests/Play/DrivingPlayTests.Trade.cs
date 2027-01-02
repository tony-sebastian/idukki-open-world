using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Idukki.Player;
using Idukki.UI;
using Idukki.World;
using NUnit.Framework;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.World;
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
            yield return ThroughTheVillagesUntil(() => NearestTrader(_vehicle.transform.position));
            Shop shop = NearestTrader(_vehicle.transform.position);
            Assert.IsNotNull(shop, "a trader in one of the nearest villages");
            OnTheRoadBy(shop.transform.position);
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
            OnTheRoadBy(work.Destination);
            yield return Settled();
            yield return Until(() => work.Now == GoodsWork.Stage.None, 300f / FramesPerSecond);
            Assert.AreEqual(GoodsWork.Stage.None, work.Now, "handed over");
            Assert.That(Idukki.Core.SaveGame.Current.Money - money, Is.InRange(Mathf.RoundToInt(pay * 0.3f), pay));
            Idukki.Core.SaveGame.Current.Money = money;
        }

        static Shop NearestTrader(Vector3 to)
        {
            string[] trades =
            {
                "Cardamom traders",
                "Pepper and coffee",
                "Rice and flour mill",
                "Seeds and manure",
                "Vegetables and fruits",
            };
            return Shop.All.Where(s => trades.Contains(s.Trade)).OrderBy(s => (s.transform.position - to).sqrMagnitude).FirstOrDefault();
        }

        // From one named place to the next, the nearest first, until it is so.
        static IEnumerator ThroughTheVillagesUntil(System.Func<bool> so)
        {
            Vector3[] villages = Object
                .FindAnyObjectByType<MapNames>()
                .Entries.Where(e => e.What is MapNames.Kind.Place or MapNames.Kind.Important)
                .Select(e => new Vector3(e.At.x, _startPosition.y, e.At.y))
                .Where(WorldStreamer.Instance.Exists)
                .OrderBy(p => (p - _startPosition).sqrMagnitude)
                .Take(24)
                .ToArray();
            for (int i = 0; i < villages.Length && !so(); i++)
            {
                yield return Travels(villages[i]);
                yield return Settled();
            }
        }

        // The map's way of taking him to a place.
        static IEnumerator Travels(Vector3 to)
        {
            MapTravel go = MapTravel.Make();
            go.Go(to);
            yield return null;
            for (int i = 0; i < 4000 && go.Going; i++)
            {
                yield return null;
            }
        }

        void OnTheRoadBy(Vector3 near)
        {
            RoadGraph road = RoadGraph.Instance;
            int at = Route.Nearest(road, near);
            var on = new List<int>();
            road.Next(at, on);
            Vector3 way = on.Count > 0 ? road.Point(on[0]) - road.Point(at) : Vector3.forward;
            way.y = 0f;
            _vehicle.Teleport(road.Point(at) + Vector3.up * 0.7f, Quaternion.LookRotation(way));
        }
    }
}
