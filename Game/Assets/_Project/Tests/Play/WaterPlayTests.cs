using System.Collections;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.Rendering;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Vehicles;
using OpenWorld.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>
    /// The physics of water, measured in a tank high over the world, whose depth and current are known: a person floats, swims, dives, runs out of air and is
    /// carried along; a jeep fords the shallows, floats, drowns, fills and sinks, and starts again when it is dry.
    /// </summary>
    public sealed partial class DrivingPlayTests
    {
        GameObject _tank;
        GameObject _tankFloor;
        Vector3 _tankTop;

        // A straight channel 100 m long and 40 m wide with a level floor, its water falling by so much a metre along +z.
        void Tank(float depth, float fall = 0f)
        {
            Vector3 at = Vector3.zero;
            bool dry = false;
            for (int k = 0; k < 40 && !dry; k++)
            {
                at = _startPosition + new Vector3(45f * (k % 7 - 3), 80f, 45f * (k / 7 - 3));
                dry = true;
                for (int z = -50; z <= 50 && dry; z += 10)
                {
                    dry = !WaterMap.Find(at + Vector3.forward * z, out Water _);
                }
            }
            Assert.IsTrue(dry, "a place for the tank");
            _tankTop = at;
            _tankFloor = Platform(at - Vector3.up * depth, new Vector3(60f, 1f, 120f));
            _tank = new GameObject("Tank");
            var points = new Vector4[51];
            for (int i = 0; i < 51; i++)
            {
                points[i] = new Vector4(at.x, at.y - i * 2f * fall + 50f * fall, at.z - 50f + i * 2f, 20f);
            }

            _tank.AddComponent<WaterMap>().Configure(points);
            Physics.SyncTransforms();
        }

        IEnumerator Drained()
        {
            Hold();
            Object.Destroy(_tank);
            Object.Destroy(_tankFloor);
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, 0f);
            _health.Restore();
            yield return Seconds(0.5f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator HeFloatsSwimsDivesAndNeedsAir()
        {
            yield return OnFoot();
            var him = _player.GetComponent<PlayerWalker>();
            Tank(9f);
            him.Teleport(_tankTop + Vector3.up * 0.6f, 0f);
            yield return Seconds(5f);
            Assert.AreEqual(Doing.Swimming, him.Now);
            Assert.That(him.WaterDepth, Is.InRange(1.3f, 1.55f), "afloat upright, head out");
            Assert.Less(Mathf.Abs(him.Velocity.y), 0.15f, "at rest");
            Assert.IsFalse(him.Under);
            Hold(Key.W);
            yield return Seconds(4f);
            Vector3 v = him.Velocity;
            Assert.That(new Vector2(v.x, v.z).magnitude, Is.InRange(1.0f, 1.6f), "an easy crawl, a strong swimmer's");
            Assert.That(him.WaterDepth, Is.InRange(0.9f, 1.2f), "stretched out on the surface");
            Hold(Key.W, Key.LeftShift);
            yield return Seconds(4f);
            v = him.Velocity;
            Assert.That(new Vector2(v.x, v.z).magnitude, Is.InRange(1.7f, 2.3f), "all out");
            Hold();
            yield return Seconds(4f);
            v = him.Velocity;
            Assert.Less(new Vector2(v.x, v.z).magnitude, 0.12f, "the water stops him");
            Hold(Key.LeftCtrl);
            yield return Seconds(4f);
            float deep = him.WaterDepth;
            Assert.That(deep, Is.InRange(3.5f, 7f), "dived");
            Assert.IsTrue(him.Under);
            Assert.Less(him.Breath, 0.99f);
            Hold();
            float before = him.WaterDepth;
            yield return Seconds(4f);
            Assert.Less(him.WaterDepth, before, "his lungs lift him");
            Hold(Key.Space);
            yield return Seconds(7f);
            Hold();
            yield return Seconds(2f);
            Assert.That(him.WaterDepth, Is.InRange(1.2f, 1.6f), "up again");
            Assert.IsFalse(him.Under);
            yield return Seconds(3f);
            Assert.Greater(him.Breath, 0.8f, "breathing");
            Hold(Key.LeftCtrl);
            yield return Seconds(10f);
            Assert.That(him.WaterDepth, Is.InRange(8.6f, 9.2f), "on the bottom, not through it");
            yield return Seconds(38f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "he can hold his breath three quarters of a minute");
            yield return Seconds(7f);
            Assert.Less(_health.Current, PlayerHealth.Max - 5f, "then he begins to drown");
            yield return Drained();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator RingsRunFromASwimmerAndTheWaterComesToRest()
        {
            yield return OnFoot();
            var rings = Object.FindAnyObjectByType<WaterRings>();
            Assert.IsNotNull(rings, "the scene has them");
            bool on = WaterRings.On;
            WaterRings.On = true;
            Tank(9f);
            _player.GetComponent<PlayerWalker>().Teleport(_tankTop + Vector3.up * 0.6f, 0f);
            yield return Seconds(2f);
            Assert.IsTrue(rings.Alive, "he has fallen in");
            Assert.IsNotNull(rings.Heights);
            WaterRings.On = false; // as when another graphics level is chosen with rings on the water
            yield return null;
            yield return null;
            Assert.IsTrue(!rings.Heights, "put away");
            WaterRings.On = true;
            yield return Seconds(0.5f); // an error in the log would end the test here
            yield return Drained();
            yield return Seconds(9f);
            Assert.IsFalse(rings.Alive, "nothing stirs it");
            Assert.IsTrue(!rings.Heights, "and it costs nothing any more");
            WaterRings.On = on;
        }

        [UnityTest]
        public IEnumerator AJumpFromHighUpTakesHimDeepAndTheCurrentCarriesHim()
        {
            yield return OnFoot();
            var him = _player.GetComponent<PlayerWalker>();
            Tank(12f);
            him.Teleport(_tankTop + Vector3.up * 8f, 0f);
            float deepest = 0f;
            float spray = 0f;
            for (int i = 0; i < 300; i++)
            {
                yield return Frame();
                deepest = Mathf.Max(deepest, him.WaterDepth);
                spray = Mathf.Max(spray, WaterEffects.Alive);
            }
            Assert.That(deepest, Is.InRange(2.6f, 5.5f), "how deep a jump from eight metres goes");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "the water broke his fall");
            Assert.Greater(spray, 30, "a splash");
            yield return Drained();
            Tank(6f, 0.003f);
            him.Teleport(_tankTop + new Vector3(0f, 0.2f, -30f), 0f);
            yield return Seconds(4f);
            Assert.IsTrue(WaterMap.Find(him.transform.position, out Water water));
            Assert.Greater(water.Flow.z, 0.8f, "it runs downhill");
            Assert.That(him.Velocity.z, Is.InRange(water.Flow.z * 0.8f, water.Flow.z * 1.2f), "he drifts as fast as the river");
            Assert.That(him.WaterDepth, Is.InRange(1.3f, 1.6f));
            yield return Drained();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator OutOfAJeepTheRiverCarriesHeGetsAndSwims()
        {
            // The owner's find of 2026-12-30: he drove into the river and sat locked in until the jeep lay on the bed (rule: Rules/Vehicles/Alighting).
            if (_player.Current != PlayerSession.Mode.Driving)
            {
                _player.GetInto(_jeep);
            }

            _vehicle = _jeep;
            var him = _player.GetComponent<PlayerWalker>();
            var body = _jeep.GetComponent<Rigidbody>();
            Tank(6f, 0.0015f);
            _jeep.Teleport(_tankTop + new Vector3(0f, 0.8f, -45f), Quaternion.identity);
            yield return Seconds(2.5f);
            body.linearVelocity = new Vector3(0f, body.linearVelocity.y, 3f);
            yield return Frame(); // carried along at 11 km/h: faster than he may get out on land
            Assert.IsTrue(_player.CanGetOut, "in water he can swim in he may get out of a vehicle that moves");
            Assert.IsTrue(_player.GetOut(), "and he does");
            yield return Seconds(3f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Assert.AreEqual(Doing.Swimming, him.Now, "he swims beside it");
            Assert.Greater(_tankTop.y - him.transform.position.y, 0.8f, "in the water, not standing on it");
            Object.Destroy(_tank);
            Object.Destroy(_tankFloor);
            _jeep.Teleport(_startPosition, _startRotation);
            _player.GetInto(_jeep);
            _health.Restore();
            yield return Seconds(9f);
            Assert.IsFalse(_jeep.Drowned, "dry again");
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheJeepFordsShallowWaterButDrownsAndSinksInDeep()
        {
            if (_player.Current != PlayerSession.Mode.Driving)
            {
                _player.GetInto(_jeep);
            }

            _vehicle = _jeep;
            var wet = _jeep.GetComponent<VehicleInWater>();
            Assert.IsNotNull(wet);
            var body = _jeep.GetComponent<Rigidbody>();
            Tank(0.45f);
            _jeep.Teleport(_tankTop + new Vector3(0f, 0.4f, -40f), Quaternion.identity);
            yield return Seconds(3f);
            Assert.IsTrue(_jeep.EngineRunning, "ticking over in a ford");
            float start = _jeep.transform.position.z;
            Hold(Key.W);
            yield return Seconds(8f);
            Hold();
            Assert.Greater(_jeep.transform.position.z - start, 15f, "it drives through");
            Assert.IsFalse(_jeep.Drowned);
            yield return Drained();
            if (_player.Current != PlayerSession.Mode.Driving)
            {
                _player.GetInto(_jeep);
            }

            Tank(6f, 0.0015f);
            _jeep.Teleport(_tankTop + new Vector3(0f, 0.8f, -45f), Quaternion.identity);
            yield return Seconds(1f);
            Assert.Less(_tankTop.y - _jeep.transform.position.y, 1.5f, "the water takes its fall");
            Assert.Less(Vector3.Angle(_jeep.transform.up, Vector3.up), 40f, "more or less upright");
            float z = _jeep.transform.position.z;
            yield return Seconds(9f); // the owner, 2027-01-02: it is to go down at once, not to float about
            Assert.Greater(_jeep.transform.position.z - z, 0.3f, "the current takes it");
            Assert.Greater(_tankTop.y - _jeep.transform.position.y, 4f, "down already");
            yield return Seconds(6f);
            Assert.IsTrue(_jeep.Drowned, "water in the intake");
            Assert.IsFalse(_jeep.EngineRunning);
            Assert.Greater(wet.Flooded, 0.95f);
            Assert.Greater(_tankTop.y - _jeep.transform.position.y, 4f, "full, it lies on the bottom");
            Assert.Less(body.linearVelocity.magnitude, 0.6f);
            Object.Destroy(_tank);
            Object.Destroy(_tankFloor);
            if (_player.Current != PlayerSession.Mode.Driving)
            {
                _player.GetInto(_jeep);
            }

            _jeep.Teleport(_startPosition, _startRotation);
            yield return Seconds(9f);
            Assert.IsFalse(_jeep.Drowned, "dry again");
            Assert.IsTrue(_jeep.EngineRunning, "and it starts");
            Assert.Less(wet.Flooded, 0.05f);
        }

        [UnityTest]
        public IEnumerator UnderWaterHeSeesAndHearsThatHeIsUnderWater()
        {
            yield return OnFoot();
            var him = _player.GetComponent<PlayerWalker>();
            var view = Camera.main.GetComponent<UnderwaterView>();
            Assert.IsNotNull(view);
            Assert.IsFalse(view.LensOn, "dry");
            Tank(9f);
            him.Teleport(_tankTop - Vector3.up * 3f, 0f);
            Hold(Key.LeftCtrl);
            yield return Seconds(4f);
            Assert.Greater(view.Depth, 1f, "the camera went down with him");
            Assert.IsTrue(view.LensOn);
            var dull = view.GetComponent<AudioLowPassFilter>();
            Assert.IsNotNull(dull);
            Assert.IsTrue(dull.enabled);
            Assert.Less(dull.cutoffFrequency, 1000f, "sounds are dull");
            yield return Drained();
            yield return Seconds(1f);
            Assert.IsFalse(view.LensOn, "and clear again on land");
            Assert.IsFalse(dull.enabled);
        }
    }
}
