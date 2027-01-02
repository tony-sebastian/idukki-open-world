using System.Collections;
using System.Linq;
using Idukki.Combat;
using Idukki.Life;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.People;
using OpenWorld.Player;
using OpenWorld.Rules.People;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>Fists, people who hit back, vehicles and people, and the police.</summary>
    public sealed partial class DrivingPlayTests
    {
        // The police are switched off in the game for now (Features.Police). The tests were written with them about, and still run so:
        // the session switches them on at its start and remembers how the world was built.
        static bool _policeAsBuilt;

        [UnityTest]
        public IEnumerator InTheWorldAsBuiltThePoliceAreSwitchedOffAndStillThere()
        {
            yield return Frame();
            Assert.IsNotNull(Law.Instance, "they are still built");
            Assert.AreEqual(Idukki.Rules.Features.Police, _policeAsBuilt, "whether the police are on when the game starts");
        }

        static Person Somebody(string kind, Vector3 at, Vector3 facing, Person.Role role = Person.Role.Bystander, int voice = 0)
        {
            GameObject of = Person.All.Select(p => p.gameObject).FirstOrDefault(g => g.name.Contains(kind))
                ?? Resources.FindObjectsOfTypeAll<Person>().First(p => p.name.Contains(kind)).gameObject;
            var made = Object.Instantiate(of, at, Quaternion.LookRotation(facing)).GetComponent<Person>();
            made.name = "Test " + kind;
            made.Configure(role, voice, false, Vector3.zero, 1.47f);
            made.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return made; // no camera sees him here
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator SomeHitBackOthersRunAndAChildIsNeverHit()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(60f, 1f, 60f));
            Urumi.Instance.Draw(false);
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            yield return Seconds(0.5f);
            Law.Instance.CallOff();
            Vector3 before = high + Vector3.forward * 1.0f;
            yield return AChildIsNotHit(before);
            yield return ABraveManHitsBackGoesDownAndGetsUp(before, high);
            walker.Teleport(high + Vector3.up * 0.1f, 0f);
            Person quiet = Somebody("Woman_Saree", before, Vector3.back);
            yield return Seconds(0.3f);
            yield return Punch(1);
            Assert.IsFalse(quiet.Fights);
            Assert.IsTrue(quiet.Afraid, "she runs");
            Object.Destroy(quiet.gameObject);
            Law.Instance.CallOff();
            Object.Destroy(floor);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.3f);
        }

        static IEnumerator Punch(int times)
        {
            for (int i = 0; i < times; i++)
            {
                StrikeButton(true);
                yield return Frame();
                yield return Frame();
                StrikeButton(false);
                yield return Seconds(0.75f);
            }
        }

        static IEnumerator AChildIsNotHit(Vector3 before)
        {
            Person child = Somebody("Boy_School", before, Vector3.back);
            yield return Seconds(0.3f);
            Assert.IsTrue(child.IsChild);
            yield return Punch(4);
            Assert.IsFalse(child.Dead || child.Down || child.Fights || child.Afraid, "nothing happens to a child");
            Object.Destroy(child.gameObject);
            yield return null;
        }

        IEnumerator ABraveManHitsBackGoesDownAndGetsUp(Vector3 before, Vector3 high)
        {
            Person brave = Somebody("Man_Young", before, Vector3.back, voice: 1);
            Assert.IsTrue(brave.Brave);
            yield return Seconds(0.3f);
            yield return Punch(1);
            Assert.IsTrue(brave.Fights, "he hits back");
            _health.Restore();
            var fighter = brave.GetComponent<Fighter>();
            yield return Until(() => fighter.Landed > 0, 12f);
            Assert.Greater(fighter.Landed, 0, "and hits");
            Assert.Less(_health.Current, PlayerHealth.Max);
            yield return ShowMe("fight", high + new Vector3(3.2f, 1.7f, 0.6f), high + new Vector3(0f, 1.1f, 0.6f));
            _health.Restore();
            for (int i = 0; i < 10 && !brave.Down; i++)
            {
                Vector3 to = brave.transform.position - _player.transform.position;
                to.y = 0f;
                Vector3 near = brave.transform.position - to.normalized * 0.9f + Vector3.up * 0.05f;
                _player.GetComponent<PlayerWalker>().Teleport(near, Quaternion.LookRotation(to).eulerAngles.y);
                yield return Seconds(0.1f);
                yield return Punch(1);
                _health.Restore();
            }

            Assert.IsTrue(brave.Down, "enough of it knocks him down");
            Assert.IsFalse(brave.Dead);
            yield return Seconds(1.6f);
            Vector3 he = brave.transform.position;
            yield return ShowMe("knocked_down", he + new Vector3(2.4f, 1.6f, 1.2f), he + Vector3.up * 0.2f);
            yield return Until(() => !brave.Down, 22f);
            Assert.IsFalse(brave.Down, "and he gets up again");
            Object.Destroy(brave.gameObject);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PeopleStepOutOfAVehiclesWayAndAChildIsNeverTouched()
        {
            yield return Settled();
            Vector3 high = _startPosition + Vector3.up * 60f;
            GameObject floor = Platform(high, new Vector3(16f, 1f, 160f));
            var body = _vehicle.GetComponent<Rigidbody>();
            Law.Instance.CallOff();
            foreach (string kind in new[] { "Man_Mundu", "Boy_School", "Girl_School" })
            {
                Person who = Somebody(kind, high + Vector3.forward * 20f + Vector3.right * 0.3f, Vector3.right);
                _vehicle.Teleport(high + new Vector3(0f, 0.7f, -30f), Quaternion.identity);
                yield return Seconds(0.8f);
                float least = 99f;
                Hold(Key.W);
                body.linearVelocity = Vector3.forward * 9f;
                for (int i = 0; i < 7 * FramesPerSecond && _vehicle.transform.position.z < high.z + 40f; i++)
                {
                    yield return Frame();
                    Vector3 d = who.transform.position - _vehicle.transform.position;
                    least = Mathf.Min(least, d.magnitude);
                }
                Hold();
                Assert.IsFalse(who.Dead || who.Down, kind + " is unhurt");
                Assert.Greater(Mathf.Abs(who.transform.position.x - high.x), 0.95f, kind + " has stepped aside");
                Object.Destroy(who.gameObject);
                yield return null;
            }
            // Even when there is no time to look: a child is let by, a man is knocked down.
            Person child = Somebody("Boy_School", high + Vector3.forward * 5f, Vector3.right),
                man = Somebody("Man_Mundu", high + Vector3.forward * 9f, Vector3.right);
            yield return null;
            child.RunInto(Vector3.forward * 15f, 15f, BodyPart.Chest);
            Assert.IsFalse(child.Dead || child.Down);
            man.RunInto(Vector3.forward * 8f, 8f, BodyPart.Chest);
            Assert.IsTrue(man.Down);
            Assert.IsFalse(man.Dead);
            man.RunInto(Vector3.forward * 20f, 20f, BodyPart.Chest);
            Assert.IsFalse(man.Dead, "he already lies there");
            Object.Destroy(child.gameObject);
            Object.Destroy(man.gameObject);
            Object.Destroy(floor);
            _vehicle.Teleport(_startPosition + Vector3.up * 0.2f, _startRotation);
            yield return Seconds(0.5f);
        }

        /// <summary>The way from the east goes round a turn of more than a right angle onto a bridge: he who cuts it lands in the river.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator APatrolComesRoundTheSharpTurnOntoTheBridge()
        {
            yield return OnFoot();
            yield return SetDown(RiverBridge());
            Vector3 quarry = _player.transform.position;
            GameObject kind = Resources
                .FindObjectsOfTypeAll<OpenWorld.Vehicles.TrafficDriver>()
                .First(t => t.name.Contains("Police") && !t.gameObject.scene.IsValid())
                .gameObject;
            RoadGraph road = RoadGraph.Instance;
            var way = new System.Collections.Generic.List<int>();
            Assert.IsTrue(Route.Find(road, quarry, _startPosition, way));
            float back = 0f;
            int from = 0;
            while (from + 1 < way.Count && back < 220f)
            {
                back += Vector3.Distance(road.Point(way[from]), road.Point(way[from + 1]));
                from++;
            } // he stands at the bridge, the patrol comes from the town's side
            Assert.IsTrue(Route.Find(road, road.Point(way[from]), quarry, way));
            var jeep = Object
                .Instantiate(kind, new Vector3(0f, -500f, 0f), Quaternion.identity)
                .GetComponent<OpenWorld.Vehicles.TrafficDriver>();
            yield return null;
            jeep.Hunting = quarry;
            jeep.SetOff(way[0], way[1], 3);
            float took = 0f;
            float least = 999f;
            float off = 0f;
            for (int i = 0; i < 110 * FramesPerSecond && least > 24f; i++)
            {
                yield return Frame();
                took += 1f / FramesPerSecond;
                least = Mathf.Min(least, Vector3.Distance(jeep.transform.position, quarry));
                off = Mathf.Max(off, jeep.OffLine);
                if (i % (5 * FramesPerSecond) == 0 || took is > 20f and < 34f && i % (FramesPerSecond / 2) == 0)
                {
                    Debug.Log($"IDUKKI_PATROL {took:0.0} s: {jeep.State}");
                }
            }
            Debug.Log($"IDUKKI_PATROL there after {took:0} s, at most {off:0.0} m off its line");
            string state = jeep.State;
            Object.Destroy(jeep.gameObject);
            Assert.Less(least, 24f, state);
            Assert.Less(off, 9f, "and never far off the road");
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator ThePoliceComeByJeepTakeHimInAndGiveUpWhenHeHides()
        {
            yield return OnFoot();
            yield return Settled();
            Law law = Law.Instance;
            Assert.IsNotNull(law);
            law.CallOff();
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + _startRotation * Vector3.forward * 14f + Vector3.up * 1f, 0f);
            yield return Seconds(0.5f);
            int had = Idukki.Core.SaveGame.Current.Money;
            law.Want(1);
            Assert.AreEqual(1, law.Level);
            yield return ThePatrolComes(law);
            yield return TheyTakeHimIn(law);
            Assert.AreEqual(had - 2000, Idukki.Core.SaveGame.Current.Money, "the fine");
            Idukki.Core.SaveGame.Current.Money = had;
            yield return TheyGiveUpWhereNobodySeesHim(law);
        }

        IEnumerator ThePatrolComes(Law law)
        {
            float came = 0f;
            for (int i = 0; i < 150 * FramesPerSecond && law.Officers.Count == 0; i++)
            {
                yield return Frame();
                came += 1f / FramesPerSecond;
                if (i % 30 == 0)
                {
                    _health.Restore();
                }

                if (i % (10 * FramesPerSecond) == 0)
                {
                    Debug.Log($"IDUKKI_PATROL {came:0} s: {Patrols()}");
                }
            }

            Assert.Greater(law.Officers.Count, 0, "constables have got down; " + Patrols());
            Debug.Log($"IDUKKI_POLICE there after {came:0} s");
            yield return Seconds(1.2f);
            Person officer = law.Officers[0];
            Assert.AreEqual(Person.Role.Police, officer.Is);
            Transform o = officer.transform;
            yield return ShowMe(
                "police",
                o.position + o.forward * 4.2f + Vector3.up * 1.9f + o.right * 1.5f,
                o.position + Vector3.up * 1.1f
            );
        }

        // Every vehicle that hunts him, for the report.
        string Patrols() =>
            string.Join(
                ", ",
                Object
                    .FindObjectsByType<OpenWorld.Vehicles.TrafficDriver>()
                    .Where(j => j.Hunting != null)
                    .Select(j =>
                        $"{j.name} {Vector3.Distance(j.transform.position, _player.transform.position):0} m away, stuck for {j.StuckFor:0} s, "
                        + $"{j.GetComponent<OpenWorld.Vehicles.VehicleController>().SpeedKmh:0} km/h, {j.State}"
                    )
            );

        // He stands still: they take him in, he pays and is let go in the nearest town.
        IEnumerator TheyTakeHimIn(Law law)
        {
            int arrests = law.Arrests;
            yield return Until(() => law.Arrests != arrests, 90f);
            string officers = string.Join("; ", law.Officers.Select(x => x ? Said(x) : "gone"));
            Assert.AreEqual(
                arrests + 1,
                law.Arrests,
                $"taken in; he has {_health.Current:0} left, is down {_health.IsDown}, level {law.Level}, at {_player.transform.position:0.0}: "
                    + officers
            );
            yield return Seconds(4f);
            Assert.AreEqual(0, law.Level);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 1f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Vector3 station = Law.Station(_player.transform.position);
            Assert.Less(Vector3.Distance(station, _player.transform.position), 6f, "at the station");
        }

        static string Said(Person officer)
        {
            var fighter = officer.GetComponent<Fighter>();
            return $"{officer.transform.position:0.0} down {officer.Down} hits {(fighter ? fighter.Landed : -1)} active {fighter && fighter.Active}";
        }

        IEnumerator TheyGiveUpWhereNobodySeesHim(Law law)
        {
            var walker = _player.GetComponent<PlayerWalker>();
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Settled();
            law.Want(1);
            GameObject up = Platform(_startPosition + Vector3.up * 300f, new Vector3(20f, 1f, 20f));
            walker.Teleport(_startPosition + Vector3.up * 300.3f, 0f);
            yield return Until(() => law.Level == 0, 180f);
            Assert.AreEqual(0, law.Level, "they have given up");
            Object.Destroy(up);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            yield return Seconds(0.3f);
        }
    }
}
