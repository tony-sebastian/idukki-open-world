using System.Collections;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.Rules.OnFoot;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    /// <summary>
    /// He is never locked in a vehicle, whatever it does (the owner, 2027-01-02, 14:00; the table in docs/standards/AROUND_AN_OBJECT.md): out of one that
    /// flies, that goes, that lies on the bed of a river.
    /// </summary>
    public sealed partial class DrivingPlayTests
    {
        IEnumerator InHisJeep(Vector3 at, Vector3 speed)
        {
            if (_player.Current != PlayerSession.Mode.Driving || _player.Vehicle != _jeep)
            {
                _player.GetInto(_jeep);
            }

            _vehicle = _jeep;
            _health.Restore();
            _jeep.Teleport(at, Quaternion.identity);
            yield return Frame();
            _jeep.GetComponent<Rigidbody>().linearVelocity = speed;
            yield return Frame();
        }

        IEnumerator JeepHome()
        {
            Hold();
            Object.Destroy(_tank);
            Object.Destroy(_tankFloor);
            _jeep.Teleport(_startPosition, _startRotation);
            _player.GetInto(_jeep);
            _health.Restore();
            yield return Seconds(6f);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator FlyingIntoTheRiverHeLeapsOffInTheAirAndSwims()
        {
            var him = _player.GetComponent<PlayerWalker>();
            Tank(9f);
            yield return InHisJeep(_tankTop + new Vector3(0f, 9f, -40f), new Vector3(0f, 0f, 12f));
            Hold(Key.F); // one press: in the air there is no time to hold it
            yield return Frame();
            yield return Frame();
            Hold();
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "off it while it flies");
            Assert.Greater(him.transform.position.y, _tankTop.y + 6f, "in the air beside it, not in the river at once");
            Assert.That(him.Velocity.z, Is.InRange(10f, 13f), "with its speed");
            float deepest = 0f;
            for (int i = 0; i < 200; i++)
            {
                yield return Frame();
                deepest = Mathf.Max(deepest, him.WaterDepth);
            }

            Assert.AreEqual(Doing.Swimming, him.Now);
            Assert.Greater(deepest, 1.8f, "he went under first");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "the water broke his fall");
            yield return JeepHome();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator OffAJeepThatGoesHeLeapsWhenTheKeyIsHeldAndItRollsOn()
        {
            var him = _player.GetComponent<PlayerWalker>();
            Tank(0.01f); // its floor is the road here
            Object.Destroy(_tank);
            yield return InHisJeep(_tankTop + new Vector3(0f, 0.6f, -50f), new Vector3(0f, 0f, 13f));
            yield return Seconds(0.6f);
            Hold(Key.F);
            yield return Frame();
            yield return Frame();
            Hold();
            yield return Seconds(0.3f);
            Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current, "a touch by mistake throws nobody off");
            float before = _jeep.SpeedKmh;
            Hold(Key.F);
            yield return Seconds(0.6f);
            Hold();
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "held, he leaps");
            Assert.Greater(him.Velocity.z, 4f, "with its speed");
            yield return Seconds(0.5f);
            Assert.Greater(_jeep.SpeedKmh, before * 0.5f, "nobody brakes it");
            yield return Seconds(2f);
            Assert.That(_health.Current, Is.InRange(40f, PlayerHealth.Max - 3f), "bruised, not dead");
            Assert.AreEqual(Doing.Walking, him.Now, "and on his feet");
            // Along the ground: on his feet he is always pressed to it a little (2 m/s down), so as not to hop down a slope.
            Assert.Less(new Vector2(him.Velocity.x, him.Velocity.z).magnitude, 1f);
            yield return JeepHome();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator InAJeepOnTheBedHisAirGoesAndHeComesOutDownThereAndSwimsUp()
        {
            var him = _player.GetComponent<PlayerWalker>();
            Tank(7f);
            yield return InHisJeep(_tankTop + new Vector3(0f, 0.5f, 0f), Vector3.zero);
            yield return Seconds(14f);
            Assert.Greater(_tankTop.y - _jeep.transform.position.y, 4.5f, "it lies on the bed");
            Assert.That(him.Breath, Is.InRange(0.5f, 0.97f), "he holds his breath in it");
            Assert.IsTrue(_player.GetOut());
            yield return Frame();
            yield return Frame();
            Assert.Greater(him.WaterDepth, 4f, "beside it, far down, not at the surface");
            Assert.AreEqual(Doing.Swimming, him.Now);
            Hold(Key.Space);
            yield return Seconds(8f);
            Hold();
            yield return Seconds(2f);
            Assert.IsFalse(him.Under, "up by himself");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f);
            yield return JeepHome();
        }
    }
}
