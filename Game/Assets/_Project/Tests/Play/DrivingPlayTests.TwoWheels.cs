using System.Collections;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        // At speed as at rest (P-0126): aimed a picture behind, an arm came round over the top to its grip.
        static void HisElbowsHangDown(Animator his, Transform machine)
        {
            for (int side = 0; side < 2; side++)
            {
                bool left = side == 0;
                Vector3 elbow = his.GetBoneTransform(left ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm).position;
                Vector3 shoulder = his.GetBoneTransform(left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm).position;
                Assert.Less(Vector3.Dot(elbow - shoulder, machine.up), -0.12f, left ? "left elbow" : "right elbow");
                Assert.Greater(Mathf.Abs(machine.InverseTransformPoint(elbow).x), 0.22f, "and beside him");
            }
        }

        /// <summary>The motorcycle in his yard: on its stand alone, upright under him, leaning into a bend, and never on its side.</summary>
        [UnityTest]
        public IEnumerator HisMotorcycleStandsInTheYardAndRides()
        {
            var two = Object.FindAnyObjectByType<TwoWheels>();
            Assert.IsNotNull(two, "a motorcycle stands at his house");
            yield return Seconds(1f);
            Assert.That(two.Lean, Is.InRange(-13f, -5f), "on its stand, over to the left");
            VehicleController it = two.GetComponent<VehicleController>();
            Vector3 home = it.transform.position;
            Quaternion stood = it.transform.rotation;
            Assert.Less(it.SpeedKmh, 0.5f, "and it does not creep");
            yield return Tap(Key.F);
            _vehicle.gameObject.SetActive(false);
            it.Teleport(_startPosition + Vector3.up * 0.1f, _startRotation);
            _player.GetInto(it);
            yield return Seconds(1.5f);
            Assert.That(two.Lean, Is.InRange(-3f, 3f), "upright with him on it");
            TheFistIsRound(Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>(), it.GetComponent<VehicleCabin>().Steering);
            GameObject floor = Platform(_startPosition + Vector3.up * 60f, new Vector3(400f, 1f, 400f));
            it.Teleport(_startPosition + new Vector3(0f, 61f, -150f), Quaternion.identity);
            yield return Seconds(1f);
            Hold(Key.W);
            yield return Seconds(6f);
            Assert.That(it.SpeedKmh, Is.InRange(45f, 115f), "it pulls away as such a machine does");
            Assert.That(two.Lean, Is.InRange(-4f, 4f), "straight on it stands up");
            HisElbowsHangDown(Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>(), it.transform);
            float most = 0f;
            float least = 1f;
            Hold(Key.W, Key.D);
            for (int i = 0; i < 180; i++)
            {
                yield return Frame();
                most = Mathf.Max(most, two.Lean);
                least = Mathf.Min(least, it.transform.up.y);
            }

            Hold();
            Assert.That(most, Is.InRange(12f, 50f), "it leans into the bend");
            Assert.Greater(least, 0.6f, "and does not lie down");
            Hold(Key.Space);
            yield return Seconds(5f);
            Hold();
            Assert.Less(it.SpeedKmh, 3f);
            Assert.That(two.Lean, Is.InRange(-4f, 4f), "he holds it up when it stands");
            yield return Tap(Key.F);
            yield return Seconds(1.5f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "and gets off");
            Assert.Less(two.Lean, -5f, "it is on its stand again");
            it.Teleport(home + Vector3.up * 0.1f, stood);
            Object.Destroy(floor);
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        /// <summary>However he leaves it, he stands and walks as always at once (P-0127): unhurt, badly hurt, burning, thrown off.</summary>
        [UnityTest]
        public IEnumerator HoweverHeLeavesAVehicleHeMovesAsAlways()
        {
            VehicleController machine = Object.FindAnyObjectByType<TwoWheels>().GetComponent<VehicleController>();
            Animator his = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>();
            Vector3 home = machine.transform.position;
            Quaternion stood = machine.transform.rotation;
            GameObject floor = Platform(_startPosition + Vector3.up * 60f, new Vector3(200f, 1f, 200f));
            foreach (string how in new[] { "the jeep", "the motorcycle", "hurt", "burning", "lying" })
            {
                _health.Restore();
                VehicleController it = how == "the jeep" ? _vehicle : machine;
                it.GetComponent<VehicleDamage>().Repair();
                // Each in a place of its own: set down in the jeep, the machine was thrown against him (P-0133).
                it.Teleport(_startPosition + new Vector3(it == machine ? 0f : 40f, 61f, 0f), Quaternion.identity);
                _player.GetInto(it);
                yield return Seconds(3f);
                _health.Set(how == "hurt" ? 8f : 100f);
                for (int i = 0; i < 12 && how == "burning" && !it.GetComponent<VehicleDamage>().OnFire; i++)
                {
                    it.GetComponent<VehicleDamage>().Hit(it.transform.position, Vector3.forward, 12f);
                }

                if (how == "lying")
                {
                    it.Teleport(it.transform.position + Vector3.up * 0.3f, Quaternion.Euler(0f, 0f, 85f));
                    yield return Seconds(0.6f);
                    Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "he comes off by himself");
                    yield return Seconds(1.2f);
                }
                else
                {
                    yield return Tap(Key.F);
                }

                yield return Seconds(0.6f);
                yield return WalksAsAlways(his, how);
            }

            machine.Teleport(home + Vector3.up * 0.1f, stood); // not left where the jeep begins the next test
            _vehicle.Teleport(_startPosition, _startRotation);
            Object.Destroy(floor);
            _health.Restore();
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        IEnumerator WalksAsAlways(Animator his, string how)
        {
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, how);
            Assert.IsTrue(
                his.GetCurrentAnimatorStateInfo(0).IsName("Locomotion"),
                $"{how}: the movement of every day, nothing left of the seat"
            );
            Hold(Key.W);
            yield return Seconds(0.6f);
            float least = 9f;
            float most = -9f;
            for (int i = 0; i < 2 * FramesPerSecond; i++)
            {
                yield return Frame();
                float foot = his.transform.InverseTransformPoint(his.GetBoneTransform(HumanBodyBones.LeftFoot).position).z;
                least = Mathf.Min(least, foot);
                most = Mathf.Max(most, foot);
                float head = his.transform.InverseTransformPoint(his.GetBoneTransform(HumanBodyBones.Head).position).y;
                Assert.Greater(head, 1.35f, $"{how}: he walks upright");
            }

            Hold();
            Assert.Greater(most - least, 0.3f, $"{how}: his legs walk");
            yield return Seconds(0.3f);
        }
    }
}
