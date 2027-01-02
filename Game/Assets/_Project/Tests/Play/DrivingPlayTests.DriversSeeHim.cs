using System.Collections;
using System.Linq;
using Idukki.Life;
using NUnit.Framework;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>He is in the way of somebody who drives (N56; the owner, 2027-01-02, 15:08).</summary>
    public sealed partial class DrivingPlayTests
    {
        const int PatientMan = 5;

        // A jeep of the traffic, on its own on the road, going.
        static IEnumerator OneComes(Vector3 home, System.Action<TrafficDriver> he)
        {
            Traffic.Instance.On = false;
            TrafficDriver kind = Resources
                .FindObjectsOfTypeAll<TrafficDriver>()
                .First(t => t.gameObject.scene.name == null && t.name.Contains("Jeep") && !t.name.Contains("Police"));
            RoadGraph road = RoadGraph.Instance;
            var near = new System.Collections.Generic.List<int>();
            var next = new System.Collections.Generic.List<int>();
            road.Around(home, 260f, near);
            int at = near.First(i =>
            {
                road.Next(i, next);
                return next.Count == 2 && road.HalfWidth(i) > 2.4f && Vector3.Distance(road.Point(i), home) > 60f;
            });
            road.Next(at, next);
            var driver = Object.Instantiate(kind, new Vector3(0f, -500f, 0f), Quaternion.identity).GetComponent<TrafficDriver>();
            yield return Frame();
            driver.SetOff(at, next[0], PatientMan);
            yield return Seconds(2.5f);
            he(driver);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ADriverStopsForHimLetsHimComeToTheDoorAndHeTakesTheJeep()
        {
            yield return OnFoot();
            var him = _player.GetComponent<PlayerWalker>();
            TrafficDriver driver = null;
            yield return OneComes(_startPosition, d => driver = d);
            var its = driver.GetComponent<VehicleController>();
            him.Teleport(driver.LaneAhead(22f) + Vector3.up * 0.2f, 0f);
            for (int i = 0; i < 8 * FramesPerSecond && (its.SpeedKmh > 1f || i < FramesPerSecond); i++)
            {
                yield return Frame();
            }

            Assert.Less(its.SpeedKmh, 1.5f, driver.State);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "nobody ran into him");
            float gap = driver.transform.InverseTransformPoint(him.transform.position).z;
            Assert.That(gap, Is.InRange(2.2f, 9f), "it stands before him. " + driver.State);
            Vector3 stood = driver.transform.position;
            him.Teleport(driver.transform.TransformPoint(new Vector3(-1.9f, 0.2f, 0.2f)), 0f); // at its side, out of its way
            yield return Seconds(4f);
            Assert.Less(Vector3.Distance(stood, driver.transform.position), 1f, "it does not drive off while he stands at its door");
            Assert.IsTrue(_player.GetIn());
            yield return Seconds(1f);
            Assert.AreSame(its, _player.Vehicle);
            _player.GetInto(_jeep);
            Object.Destroy(driver.gameObject);
            yield return Seconds(1f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator RoundAJeepThatStandsInHisLaneHeDrivesAndDoesNotRunIntoIt()
        {
            TrafficDriver driver = null;
            _jeep.Teleport(_startPosition, _startRotation);
            yield return OneComes(_startPosition, d => driver = d);
            Vector3 lane = driver.LaneAhead(26f);
            Vector3 way = driver.LaneAhead(30f) - lane;
            _jeep.Teleport(lane + Vector3.up * 0.7f, Quaternion.LookRotation(way));
            _player.GetInto(_jeep);
            _health.Restore();
            Vector3 beyond = driver.LaneAhead(48f);
            float nearest = float.MaxValue;
            for (int i = 0; i < 45 * FramesPerSecond && nearest > 9f; i++)
            {
                yield return Frame();
                nearest = Mathf.Min(nearest, Vector3.Distance(driver.transform.position, beyond));
            }

            Assert.Less(nearest, 9.5f, "he came past. " + driver.State);
            Assert.Greater(_health.Current, PlayerHealth.Max - 8f, "without a crash");
            Object.Destroy(driver.gameObject);
            _jeep.Teleport(_startPosition, _startRotation);
            yield return Seconds(1f);
        }

        // A walker stood before a jeep of the police for minutes: it hooted, backed off, came again, and he looked on (P-0152).
        [UnityTest, Timeout(600000)]
        public IEnumerator WhoIsHootedAtMakesRoomToTheSideHeIsOn()
        {
            Vector3 high = _startPosition + Vector3.up * 70f;
            GameObject floor = Platform(high, new Vector3(30f, 1f, 30f));
            Person model = Person.All.First(p => !p.IsChild && p.Is == Person.Role.AutoDriver);
            foreach (float side in new[] { -0.6f, 0.7f })
            {
                Person man = Object.Instantiate(model, high + new Vector3(side, 0.1f, 4f), Quaternion.Euler(0f, 180f, 0f));
                man.Configure(Person.Role.Bystander, 0, false, Vector3.zero, 1.5f);
                yield return Seconds(0.5f);
                ((ISomebody)man).MakeRoom(high, Vector3.forward);
                yield return Seconds(1.2f);
                float aside = man.transform.position.x - high.x;
                Assert.Greater(aside * Mathf.Sign(side), 1.9f, $"he stood {side} m from its middle: he is clear of it now");
                Object.Destroy(man.gameObject);
            }

            Object.Destroy(floor);
            yield return Frame();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator StruckOnFootHeIsThrownAndHurtBySpeedAndAtAWalkOnlyPushed()
        {
            yield return OnFoot();
            var him = _player.GetComponent<PlayerWalker>();
            Vector3 high = _startPosition + Vector3.up * 70f;
            GameObject floor = Platform(high, new Vector3(40f, 1f, 160f));
            var body = _jeep.GetComponent<Rigidbody>();
            float[] hurt = new float[2];
            float[] thrown = new float[2];
            for (int k = 0; k < 2; k++)
            {
                _health.Restore();
                _jeep.Teleport(high + new Vector3(0f, 1.1f, -4f), Quaternion.identity);
                him.Teleport(high + new Vector3(0f, 0.6f, 0f), 180f);
                yield return Seconds(0.5f);
                for (int i = 0; i < 2 * FramesPerSecond && him.transform.position.z - _jeep.transform.position.z > 2.1f; i++)
                {
                    body.linearVelocity = new Vector3(0f, body.linearVelocity.y, k == 0 ? 1.4f : 11f);
                    yield return Frame();
                }

                yield return Seconds(2.5f);
                hurt[k] = PlayerHealth.Max - _health.Current;
                thrown[k] = him.transform.position.z - high.z;
            }

            Object.Destroy(floor);
            _jeep.Teleport(_startPosition, _startRotation);
            _player.GetInto(_jeep);
            _health.Restore();
            yield return Seconds(1f);
            Assert.AreEqual(0f, hurt[0], 0.01f, "at 5 km/h");
            Assert.That(hurt[1], Is.InRange(25f, 75f), "at 40 km/h");
            Assert.Greater(thrown[1], 2.5f);
        }
    }
}
