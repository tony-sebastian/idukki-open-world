using System.Collections;
using System.Linq;
using Idukki.Player;
using NUnit.Framework;
using OpenWorld.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Idukki.Tests.Play
{
    public sealed partial class DrivingPlayTests
    {
        [UnityTest]
        public IEnumerator GettingOutPutsThePlayerOnFootBesideTheVehicle()
        {
            yield return Tap(Key.F);
            yield return Seconds(1f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Assert.IsNull(_player.Vehicle, "not driving");
            float apart = Vector3.Distance(_player.transform.position, _vehicle.transform.position);
            Assert.That(apart, Is.InRange(0.8f, 3f), "standing beside the vehicle");
            Assert.IsTrue(_player.GetComponent<PlayerWalker>().Grounded, "feet on the ground");
            Vector3 parked = _vehicle.transform.position;
            Hold(Key.W);
            yield return Seconds(1f);
            Hold();
            Assert.Less(Vector3.Distance(parked, _vehicle.transform.position), 0.3f, "the empty vehicle stays where it was left");
        }

        [UnityTest]
        public IEnumerator OnFootThePlayerWalksAndRunsAtAPersonsSpeed()
        {
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            MunduUp();
            Vector3 from = _player.transform.position;
            Hold(Key.W);
            yield return Seconds(3f);
            float walked = Flat(_player.transform.position - from);
            from = _player.transform.position;
            Hold(Key.W, Key.LeftShift);
            yield return Seconds(3f);
            float ran = Flat(_player.transform.position - from);
            Hold();
            Assert.That(walked, Is.InRange(2.5f, 5.5f), "three seconds of walking, in metres");
            Assert.That(ran, Is.InRange(8f, 16f), "three seconds of running, in metres");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "walking about costs nothing");
        }

        [UnityTest]
        public IEnumerator ThePlayerCanGetBackInAndDriveAway()
        {
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            Assert.IsTrue(_player.CanGetIn, "the door is within reach");
            yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current);
            Hold(Key.W);
            yield return Seconds(4f);
            Assert.Greater(_vehicle.SpeedKmh, 15f, "driving again");
        }

        [UnityTest]
        public IEnumerator AHighFallOnFootHurtsAndALowOneDoesNot()
        {
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            var walker = _player.GetComponent<PlayerWalker>();
            Vector3 ground = _player.transform.position;
            walker.Teleport(ground + Vector3.up * 1.2f, 0f);
            yield return Seconds(1.5f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "a 1.2 m drop");
            walker.Teleport(ground + Vector3.up * 7f, 0f);
            yield return Seconds(2.5f);
            Assert.That(_health.Current, Is.InRange(20f, 80f), "a 7 m drop");
        }

        [UnityTest]
        public IEnumerator ThePlayersBodyKeepsHumanProportionsWhileWalking()
        {
            var body = Object.FindAnyObjectByType<PlayerBody>();
            Assert.IsNotNull(body, "the player's body");
            var animator = body.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            Hold(Key.W);
            yield return Seconds(2.5f);
            Vector3 At(HumanBodyBones bone) => animator.GetBoneTransform(bone).position;
            float feet = body.transform.position.y;
            Assert.That(
                Vector3.Distance(At(HumanBodyBones.LeftUpperArm), At(HumanBodyBones.LeftLowerArm)),
                Is.InRange(0.2f, 0.36f),
                "upper arm length"
            );
            Assert.That(
                Vector3.Distance(At(HumanBodyBones.LeftLowerArm), At(HumanBodyBones.LeftHand)),
                Is.InRange(0.18f, 0.33f),
                "forearm length"
            );
            Assert.That(
                Vector3.Distance(At(HumanBodyBones.LeftUpperLeg), At(HumanBodyBones.LeftLowerLeg)),
                Is.InRange(0.33f, 0.52f),
                "thigh length"
            );
            Assert.That(
                Vector3.Distance(At(HumanBodyBones.LeftHand), At(HumanBodyBones.LeftIndexDistal)),
                Is.InRange(0.08f, 0.2f),
                "hand to fingertip"
            );
            Assert.That(At(HumanBodyBones.Head).y - feet, Is.InRange(1.35f, 1.7f), "head above the feet");
            Assert.Less(
                At(HumanBodyBones.LeftHand).y,
                At(HumanBodyBones.LeftUpperArm).y - 0.25f,
                "arms hang by the sides, not out like wings"
            );
            Assert.Less(At(HumanBodyBones.RightHand).y, At(HumanBodyBones.RightUpperArm).y - 0.25f);
            Assert.That(
                Mathf.Min(At(HumanBodyBones.LeftFoot).y, At(HumanBodyBones.RightFoot).y) - feet,
                Is.InRange(-0.05f, 0.25f),
                "a foot on the ground"
            );
            Assert.Greater(animator.GetFloat("Speed"), 0.8f, "the walk animation follows the movement");
            Assert.IsFalse(body.SeatedAtTheWheel);
        }

        // ---- What a person can do on foot.

        IEnumerator OnFoot()
        {
            for (int i = 0; i < 4 && _player.Current == PlayerSession.Mode.Driving; i++)
            {
                yield return Tap(Key.F);
                yield return Seconds(0.5f);
            }
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            MunduUp();
        }

        /// <summary>Folded up already: he need not do it before he runs.</summary>
        static void MunduUp()
        {
            var worn = Object.FindAnyObjectByType<PlayerBody>().GetComponent<Idukki.People.Mundu>();
            if (worn)
            {
                worn.Wear(true);
            }
        }

        static GameObject Platform(Vector3 at, Vector3 size)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.transform.localScale = size;
            g.transform.position = at - Vector3.up * (size.y * 0.5f);
            Physics.SyncTransforms();
            return g;
        }

        /// <summary>Put down somewhere facing a given way, his body faces that way at once, whichever way he stood before.</summary>
        [UnityTest]
        public IEnumerator SetDownSomewhereHeFacesTheWayHeIsSetDown()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            Transform body = Object.FindAnyObjectByType<PlayerBody>().transform;
            Vector3 at = _startPosition + Vector3.up * 0.2f;
            foreach (float way in new[] { 0f, 170f, -60f })
            {
                walker.Teleport(at, way);
                yield return Seconds(0.2f);
                Assert.Less(
                    Mathf.Abs(Mathf.DeltaAngle(body.eulerAngles.y, way)),
                    2f,
                    $"set down facing {way}, he faces {body.eulerAngles.y:0}"
                );
            }
        }

        /// <summary>He stands; the player turns the mouse. The view goes round to his face and he does not turn away from it. As soon as he walks he goes the
        /// way that is looked.</summary>
        [UnityTest]
        public IEnumerator StandingStillHeLetsTheViewGoRoundToHisFace()
        {
            yield return OnFoot();
            yield return Seconds(0.5f);
            var body = Object.FindAnyObjectByType<PlayerBody>().transform;
            Mouse mouse = Mouse.current ?? InputSystem.AddDevice<Mouse>();
            float stood = body.eulerAngles.y;
            float view = _player.transform.eulerAngles.y;
            _ = body.position;
            for (int i = 0; i < 400 && Mathf.Abs(Mathf.DeltaAngle(view, _player.transform.eulerAngles.y)) < 172f; i++)
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(14f, 0f) });
                yield return Frame();
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(stood, body.eulerAngles.y)), 3f, "he stays as he stands");
            }
            InputSystem.QueueStateEvent(mouse, new MouseState());
            yield return Seconds(1.5f);
            Assert.Greater(Mathf.Abs(Mathf.DeltaAngle(view, _player.transform.eulerAngles.y)), 165f, "the view went round");
            Assert.Less(Mathf.Abs(Mathf.DeltaAngle(stood, body.eulerAngles.y)), 3f, "and he still stands as he stood");
            Vector3 eye = Camera.main.transform.position - body.position;
            eye.y = 0f;
            Assert.Greater(Vector3.Dot(eye.normalized, body.forward), 0.9f, "the camera is before him");
            yield return ShowMe("his_face", Camera.main.transform.position, body.position + Vector3.up * 1.45f);
            Hold(Key.W);
            yield return Seconds(1.2f);
            Hold();
            Assert.Less(
                Mathf.Abs(Mathf.DeltaAngle(_player.transform.eulerAngles.y, body.eulerAngles.y)),
                25f,
                "walking, he turns to where he goes"
            );
        }

        [UnityTest]
        public IEnumerator EveryStepSoundsLikeTheGroundItIsOn()
        {
            yield return OnFoot();
            var walker = _player.GetComponent<PlayerWalker>();
            var steps = _player.GetComponent<OpenWorld.Player.FootstepAudio>();
            var sounds = OpenWorld.Core.SoundSet.Instance;
            Assert.IsNotNull(sounds, "the recordings");
            foreach (
                string group in new[]
                {
                    "Step_Tarmac",
                    "Step_Gravel",
                    "Step_Soil",
                    "Step_Leaves",
                    "Step_Grass",
                    "Step_Concrete",
                    "Step_Water",
                }
            )
            {
                OpenWorld.Core.SoundSet.Group g = sounds.Find(group);
                Assert.IsNotNull(g, group);
                Assert.GreaterOrEqual(g.Clips.Length, 5, group);
                AudioClip last = null;
                for (int i = 0; i < 30; i++)
                {
                    AudioClip clip = sounds.Pick(group);
                    Assert.AreNotSame(last, clip, group + ": never the same one twice running");
                    last = clip;
                }
            }
            foreach (
                string group in new[] { "Splash_Big", "Splash_Small", "Swim", "Knock", "Crash", "Crash_Hard", "Glass", "Fire", "Explosion" }
            )
            {
                Assert.Greater(sounds.Find(group)?.Clips.Length ?? 0, 0, group);
            }

            walker.Teleport(_startPosition - _startRotation * Vector3.forward * 6f + Vector3.up * 0.3f, _startRotation.eulerAngles.y);
            yield return Seconds(0.6f);
            Hold(Key.S);
            yield return Seconds(1.5f);
            Hold();
            Assert.AreEqual("Tarmac", steps.LastGround);
            var home = Idukki.World.House.All.First(h => h.Price == 0);
            walker.Teleport(home.Outside.position, 0f);
            yield return Seconds(0.4f);
            Hold(Key.S);
            yield return Seconds(0.7f);
            Hold();
            Assert.AreEqual("Concrete", steps.LastGround);
        }

        [UnityTest]
        public IEnumerator FeetFollowTheGroundOnASlopeAndTheBodyTurnsWhereItWalks()
        {
            yield return Tap(Key.F);
            yield return Seconds(0.5f);
            var walker = _player.GetComponent<PlayerWalker>();
            var body = Object.FindAnyObjectByType<PlayerBody>();
            var animator = body.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // A ramp of 20 degrees, well above everything else, to stand on sideways: one foot has to be higher than the other.
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ramp.transform.localScale = new Vector3(8f, 0.5f, 8f);
            ramp.transform.SetPositionAndRotation(_startPosition + Vector3.up * 40f, Quaternion.Euler(0f, 0f, 20f));
            Physics.SyncTransforms();
            walker.Teleport(ramp.transform.position + Vector3.up * 0.8f, 0f);
            yield return Seconds(2f);
            float Above(HumanBodyBones bone)
            {
                Vector3 p = animator.GetBoneTransform(bone).position;
                return Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore)
                    ? p.y - hit.point.y
                    : 9f;
            }
            float left = Above(HumanBodyBones.LeftFoot);
            float right = Above(HumanBodyBones.RightFoot);
            float step = Mathf.Abs(
                animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y
                    - animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y
            );
            Assert.That(left, Is.InRange(0.02f, 0.16f), "left ankle above the slope");
            Assert.That(right, Is.InRange(0.02f, 0.16f), "right ankle above the slope");
            Assert.Greater(step, 0.03f, "one foot is higher than the other");
            Object.Destroy(ramp);
            walker.Teleport(_startPosition + Vector3.up * 0.3f, _startRotation.eulerAngles.y);
            yield return Seconds(1f);
            Hold(Key.D);
            yield return Seconds(1.5f);
            Vector3 going = walker.Velocity;
            going.y = 0f;
            Assert.Greater(going.magnitude, 0.5f, "walking to the right");
            Assert.Less(Vector3.Angle(body.transform.forward, going), 20f, "he faces the way he walks, he does not slide sideways");
            Hold();
        }
    }
}
