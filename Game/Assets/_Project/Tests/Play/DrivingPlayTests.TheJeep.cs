using System.Collections;
using System.Linq;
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
        [UnityTest]
        public IEnumerator TheJeepRestsOnItsWheels()
        {
            yield return Seconds(1f);
            Assert.IsTrue(_vehicle.AllWheelsGrounded, "all four wheels on the ground");
            Assert.Greater(_vehicle.transform.up.y, 0.95f, "upright");
            Assert.Less(_vehicle.SpeedKmh, 1.5f, "standing still");
        }

        [UnityTest]
        public IEnumerator AcceleratingDrivesItForwardThroughTheGears()
        {
            Hold(Key.W);
            yield return Seconds(5f);
            float travelled = Vector3.Distance(_vehicle.transform.position, _startPosition);
            Assert.Greater(_vehicle.SpeedKmh, 22f, "speed after five seconds of full throttle");
            Assert.Less(_vehicle.SpeedKmh, 60f, "a 63 hp jeep is not that quick");
            Assert.Greater(travelled, 12f, "distance covered");
            Assert.GreaterOrEqual(_vehicle.Gear, 2, "changed up");
            Assert.Greater(_vehicle.transform.up.y, 0.8f, "still upright");
            Assert.Greater(
                Vector3.Dot(_vehicle.transform.position - _startPosition, _startRotation * Vector3.forward),
                8f,
                "went forwards, not backwards"
            );
        }

        [UnityTest]
        public IEnumerator TheHandbrakeStopsIt()
        {
            Hold(Key.W);
            yield return Seconds(3.5f);
            Assert.Greater(_vehicle.SpeedKmh, 12f);
            Hold(Key.Space);
            yield return Seconds(5f);
            Assert.Less(_vehicle.SpeedKmh, 2f, "stopped by the handbrake");
        }

        [UnityTest]
        public IEnumerator SteeringRightTurnsRight()
        {
            var wheel = _vehicle.GetComponent<VehicleCabin>().Steering;
            Quaternion wheelBefore = wheel.transform.localRotation;
            Hold(Key.W);
            yield return Seconds(1.5f);
            float before = _vehicle.transform.eulerAngles.y;
            Hold(Key.W, Key.D);
            yield return Seconds(1f);
            float turned = Mathf.DeltaAngle(before, _vehicle.transform.eulerAngles.y);
            Assert.Greater(_vehicle.SteerAngle, 5f, "front wheels turned right");
            Assert.That(turned, Is.InRange(4f, 100f), "one second of right lock turns the vehicle right, and by a believable amount");
            Assert.Greater(Quaternion.Angle(wheelBefore, wheel.transform.localRotation), 20f, "the steering wheel in the cabin turned");
        }

        /// <summary>
        /// A vehicle he has driven goes with him out of its square of the world. When that square is loaded again it must not bring the same vehicle a second
        /// time
        /// (two autos stood inside each other at the start, and on GitHub both blew up and were gone).
        /// </summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator AVehicleHeHasTakenIsThereOnlyOnceWhenHeComesBack()
        {
            Assert.IsNotNull(_auto, "an auto near the start");
            string name = _auto.name;
            int Count() => VehicleController.All.Count(v => v && v.name == name);
            Assert.AreEqual(1, Count());
            _player.GetInto(_auto);
            yield return Seconds(0.5f);
            _player.GetInto(_jeep);
            yield return Seconds(0.5f);
            var world = OpenWorld.World.WorldStreamer.Instance;
            // Far enough for the start's square to go: the nearest named place more than three kilometres off that has a square.
            var far = Object
                .FindObjectsByType<OpenWorld.World.WorldPlace>()
                .Where(w => world.Exists(w.transform.position) && Vector3.Distance(w.transform.position, _startPosition) > 3000f)
                .OrderBy(w => Vector3.Distance(w.transform.position, _startPosition))
                .FirstOrDefault();
            Assert.IsNotNull(far, "a place far away");
            // He hangs high over it, held still: what stands at that place (a house, a lake) is nothing to this test.
            Vector3 there = far.transform.position;
            Rigidbody body = _jeep.GetComponent<Rigidbody>();
            _jeep.Teleport(there + Vector3.up * 400f, Quaternion.identity);
            yield return Frame();
            body.isKinematic = true;
            for (int i = 0; i < 6000 && world.IsLoaded(_startPosition); i++)
            {
                yield return Frame();
            }

            Assert.IsFalse(world.IsLoaded(_startPosition), "the start's square has gone");
            yield return Settled();
            body.isKinematic = false;
            _jeep.Teleport(_startPosition + Vector3.up * 0.15f, _startRotation);
            yield return Settled();
            yield return Seconds(1f);
            Assert.IsTrue(_auto, "the auto he drove is still there");
            Assert.AreEqual(1, Count(), $"and it is the only {name}");
        }

        [UnityTest]
        public IEnumerator ThePlayerCanTakeAnAutoRickshaw()
        {
            Assert.IsNotNull(_auto, "an auto near the start");
            var animator = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return HeGetsIntoTheAuto();
            // It is parked at the edge of the road, where a blind straight run ends in the verge. Give it the jeep's place, and the road to itself.
            _vehicle.gameObject.SetActive(false);
            _auto.Teleport(_startPosition + Vector3.up * 0.1f, _startRotation);
            yield return Seconds(1f);
            TheFistIsRound(animator, _auto.GetComponent<VehicleCabin>().Steering); // standing: a moving auto is ahead of the bones between two pictures
            yield return TheAutoPullsAway();
            Vector3 hips = _auto.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.Hips).position);
            Assert.Less(Mathf.Abs(hips.x), 0.12f, "the driver sits in the middle");
            yield return FullLockDoesNotTipTheAuto();
            _player.GetComponent<PlayerWalker>().Teleport(_startPosition + Vector3.up * 0.3f, 0f);
        }

        IEnumerator HeGetsIntoTheAuto()
        {
            Assert.IsFalse(_auto.Occupied);
            yield return Seconds(1f);
            Assert.Greater(_auto.transform.up.y, 0.97f, "it stands level on its three wheels");
            Assert.Less(_auto.SpeedKmh, 1f, "and does not roll away");
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            VehicleCabin cabin = _auto.GetComponent<VehicleCabin>();
            Vector3 beside = _auto.transform.TransformPoint(new Vector3(cabin.DoorSide, -0.36f, cabin.SeatPoint.z));
            _player.GetComponent<PlayerWalker>().Teleport(beside, _auto.transform.eulerAngles.y);
            yield return Seconds(0.3f);
            Assert.AreSame(_auto, _player.Nearby, "standing beside the auto");
            Assert.IsTrue(_player.CanGetIn);
            yield return Tap(Key.F);
            Assert.AreSame(_auto, _player.Vehicle, "at the auto's handlebar");
            Assert.IsTrue(_auto.Occupied);
            Assert.IsFalse(_vehicle.Occupied, "the jeep is left empty");
        }

        IEnumerator TheAutoPullsAway()
        {
            string log = "";
            Hold(Key.W);
            for (int i = 0; i < 14; i++)
            {
                yield return Seconds(0.5f);
                log +=
                    $"{_auto.SpeedKmh:0}/{_auto.Gear}/{_auto.EngineRpm:0}/{_auto.transform.position:0.0}/{_auto.transform.eulerAngles.y:0} ";
            }

            Assert.That(
                _auto.SpeedKmh,
                Is.InRange(18f, 70f),
                $"it pulls away and stays within what an auto can do (gear {_auto.Gear}, {_auto.EngineRpm:0} rpm, nose "
                    + $"{_auto.transform.forward.y:+0.00;-0.00}, throttle {_auto.Throttle01:0.0}; km/h, gear, rpm, place, heading every half "
                    + $"second: {log})"
            );
            Assert.Greater(_auto.transform.up.y, 0.9f, "upright");
        }

        // At speed, on a wide level floor: beside the road he would meet the hillside before the auto could tip.
        IEnumerator FullLockDoesNotTipTheAuto()
        {
            GameObject floor = Platform(_startPosition + Vector3.up * 60f, new Vector3(260f, 1f, 260f));
            _auto.Teleport(_startPosition + new Vector3(0f, 60.6f, -100f), Quaternion.identity);
            yield return Seconds(1f);
            Hold(Key.W);
            yield return Seconds(9f);
            float fast = _auto.SpeedKmh;
            float lean = 1f;
            Hold(Key.W, Key.D);
            for (int i = 0; i < 200; i++)
            {
                yield return Frame();
                lean = Mathf.Min(lean, _auto.transform.up.y);
            }

            Hold();
            Assert.Greater(fast, 25f, "it was going at a good speed");
            Assert.Greater(lean, 0.95f, $"full lock at {fast:0} km/h does not tip it over");
            Hold(Key.Space);
            yield return Seconds(4f);
            Hold();
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "and the driver can step out again");
            Object.Destroy(floor);
        }

        [UnityTest]
        public IEnumerator NobodyGetsOutOfAMovingVehicleOrIntoAFarOne()
        {
            Hold(Key.W);
            yield return Seconds(3f);
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current, "still at the wheel at speed");
            Hold(Key.Space);
            yield return Seconds(4f);
            Hold();
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            // No other vehicle may stand where he happens to walk to.
            var others = VehicleController
                .All.Where(v => v && v != _jeep && (v.transform.position - _jeep.transform.position).magnitude < 40f)
                .ToArray();
            foreach (var v in others)
            {
                v.gameObject.SetActive(false);
            }

            Hold(Key.S);
            yield return Seconds(4f);
            Hold();
            bool near = _player.CanGetIn;
            Vector3 to = _player.transform.position;
            yield return Tap(Key.F);
            bool got = _player.Current == PlayerSession.Mode.Driving;
            foreach (var v in others)
            {
                if (v)
                {
                    v.gameObject.SetActive(true);
                }
            }

            Assert.IsFalse(near, $"walked away from it, to {to}");
            Assert.IsFalse(got, "too far to get in");
        }
    }
}
