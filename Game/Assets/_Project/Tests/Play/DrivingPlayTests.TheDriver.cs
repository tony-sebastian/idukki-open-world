using System.Collections;
using System.Collections.Generic;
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
        public IEnumerator AHardLandingHurts()
        {
            _vehicle.Teleport(_startPosition + Vector3.up * 9f, _startRotation);
            yield return Seconds(4f);
            Assert.Less(_health.Current, 95f, "a nine-metre drop must hurt");
            Assert.Greater(_health.Current, 0f, "but not kill");
        }

        [UnityTest]
        public IEnumerator NothingOfTheDriverGoesThroughTheFloorOfTheJeepOrTheAuto()
        {
            var body = Object.FindAnyObjectByType<PlayerBody>();
            body.GetComponent<Animator>().cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var wrong = new List<string>();
            foreach (VehicleController vehicle in new[] { _vehicle, _auto })
            {
                _player.GetInto(vehicle);
                vehicle.Teleport(_startPosition + Vector3.up * 0.2f, _startRotation);
                _jeep.gameObject.SetActive(vehicle == _jeep);
                yield return Seconds(1.5f);
                yield return HeStaysInHisPlace(vehicle, body, wrong);
                Hold(Key.Space);
                yield return Seconds(3f);
                Hold();
            }

            _jeep.gameObject.SetActive(true);
            _player.GetInto(_vehicle);
            Assert.IsEmpty(string.Join("; ", wrong));
        }

        // Standing still, foot down, turning.
        IEnumerator HeStaysInHisPlace(VehicleController vehicle, PlayerBody body, List<string> wrong)
        {
            var cabin = vehicle.GetComponent<VehicleCabin>();
            Key[][] does = { System.Array.Empty<Key>(), new[] { Key.W }, new[] { Key.W, Key.A } };
            for (int part = 0; part < does.Length; part++)
            {
                Hold(does[part]);
                yield return Seconds(0.8f);
                wrong.AddRange(FeetThroughTheFloor(vehicle, cabin, body).Select(w => $"{vehicle.Spec.Name} part {part}: {w}"));
                if (part == 0)
                {
                    Picture(vehicle, cabin);
                }

                if (vehicle == _jeep)
                {
                    // The jeep's seat back: its front is 0.31 m behind the middle of the axles; a little of him sinks into the foam, nothing comes out behind.
                    float back = HisBack(body, cabin);
                    Debug.Log($"IDUKKI_SEAT part {part}: his back is at {back:0.000}");
                    if (back < -0.36f)
                    {
                        wrong.Add($"part {part}: his back at {back:0.000} comes through the seat");
                    }
                }
            }
        }

        static IEnumerable<string> FeetThroughTheFloor(VehicleController vehicle, VehicleCabin cabin, PlayerBody body)
        {
            var animator = body.GetComponent<Animator>();
            foreach (
                (HumanBodyBones bone, float above) in new[]
                {
                    (HumanBodyBones.LeftFoot, 0.05f),
                    (HumanBodyBones.RightFoot, 0.05f),
                    (HumanBodyBones.LeftToes, 0.005f),
                    (HumanBodyBones.RightToes, 0.005f),
                    (HumanBodyBones.LeftLowerLeg, 0.2f),
                    (HumanBodyBones.RightLowerLeg, 0.2f),
                }
            )
            {
                Vector3 at = vehicle.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position);
                if (at.y < cabin.Floor + above || at.y > cabin.Floor + 0.75f)
                {
                    yield return $"{bone} at {at:0.00}, floor {cabin.Floor:0.00}";
                }
            }
        }

        // The hindmost point of him at the height of the seat's back.
        static float HisBack(PlayerBody body, VehicleCabin cabin)
        {
            float back = 0f;
            foreach (SkinnedMeshRenderer skin in body.GetComponentsInChildren<SkinnedMeshRenderer>().Where(s => s.enabled))
            {
                var now = new Mesh();
                skin.BakeMesh(now, true);
                foreach (Vector3 v in now.vertices)
                {
                    Vector3 at = cabin.BodySeat + body.transform.InverseTransformPoint(skin.transform.TransformPoint(v));
                    if (at.y > 0.36f && at.y < 0.78f && Mathf.Abs(at.x - 0.367f) < 0.2f)
                    {
                        back = Mathf.Min(back, at.z);
                    }
                }

                Object.Destroy(now);
            }

            return back;
        }

        // The driver from six sides, for looking at: Builds/Previews/seated_[vehicle].png.
        static void Picture(VehicleController vehicle, VehicleCabin cabin)
        {
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.62f, 0.68f, 0.74f);
            eye.farClipPlane = 25f;
            const int w = 640;
            const int h = 480;
            var target = new RenderTexture(w, h, 24);
            eye.targetTexture = target;
            var sheet = new Texture2D(w * 3, h * 2, TextureFormat.RGB24, false);
            Vector3 middle = cabin.BodySeat + new Vector3(0f, 0.65f, 0.25f);
            int n = 0;
            foreach (
                (Vector3 from, Vector3 at, float fov) in new[]
                {
                    (middle + new Vector3(3f, 0.2f, 0f), middle, 32f),
                    (middle + new Vector3(-3f, 0.2f, 0f), middle, 32f),
                    (middle + new Vector3(1.6f, 0.4f, 2.6f), middle, 32f),
                    (middle + new Vector3(-0.6f, 0.35f, 0.75f), middle + new Vector3(0f, -0.25f, 0f), 75f),
                    (middle + new Vector3(-0.55f, 0.55f, -0.55f), middle + new Vector3(0f, -0.1f, 0.2f), 65f),
                    (cabin.DriverEye + new Vector3(0f, 0.02f, 0.14f), cabin.DriverEye + new Vector3(0f, -0.65f, 1f), 70f),
                }
            )
            {
                eye.transform.position = vehicle.transform.TransformPoint(from);
                eye.transform.LookAt(vehicle.transform.TransformPoint(at), vehicle.transform.up);
                eye.fieldOfView = fov;
                eye.nearClipPlane = fov < 50f ? 0.5f : 0.08f;
                eye.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, w, h), n % 3 * w, (1 - n / 3) * h);
                RenderTexture.active = null;
                n++;
            }
            sheet.Apply();
            System.IO.Directory.CreateDirectory("Builds/Previews");
            System.IO.File.WriteAllBytes($"Builds/Previews/seated_{vehicle.name.Replace("(Clone)", "")}.png", sheet.EncodeToPNG());
            Object.Destroy(eye.gameObject);
            Object.Destroy(target);
            Object.Destroy(sheet);
        }

        [UnityTest]
        public IEnumerator TheDriverSitsInsideTheVehicleWithHandsOnTheWheel()
        {
            var body = Object.FindAnyObjectByType<PlayerBody>();
            var animator = body.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Seconds(1.5f);
            Assert.IsTrue(body.SeatedAtTheWheel);
            HeSitsInside(animator);
            BothWristsAreAtTheRim(animator);
            Assert.AreEqual(1f, body.Holding, 0.01f, "holding the wheel");
            TheFistIsRound(animator, _vehicle.GetComponent<VehicleCabin>().Steering);
            float closedLeft = Bent(animator, "LeftIndex");
            float closedRight = Bent(animator, "RightMiddle");
            Hold(Key.W);
            yield return Seconds(3f);
            Hold();
            Dial dial = _vehicle.GetComponentInChildren<Dial>();
            Assert.IsNotNull(dial, "a speedometer on the dashboard");
            Assert.AreEqual(_vehicle.SpeedKmh, dial.Shown, 6f, "the needle shows the speed");
            Hold(Key.Space);
            yield return Seconds(4f);
            Hold();
            yield return Tap(Key.F);
            yield return Seconds(1f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Assert.Greater(closedLeft, Bent(animator, "LeftIndex") + 20f, "the left hand's fingers were closed at the wheel");
            Assert.Greater(closedRight, Bent(animator, "RightMiddle") + 20f, "the right hand's fingers were closed at the wheel");
        }

        void HeSitsInside(Animator animator)
        {
            Vector3 In(HumanBodyBones bone) => _vehicle.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position);
            Assert.That(In(HumanBodyBones.Head).y, Is.InRange(0.55f, 1.15f), "the head is under the roof and above the dashboard");
            Assert.That(In(HumanBodyBones.Hips).y, Is.InRange(0.15f, 0.6f), "the hips are on the seat");
            Assert.That(In(HumanBodyBones.Hips).x, Is.InRange(0.15f, 0.6f), "on the right-hand seat");
            float apart = Mathf.Abs(In(HumanBodyBones.LeftFoot).x) + Mathf.Abs(In(HumanBodyBones.RightFoot).x);
            Assert.Less(apart, 1.4f, "both feet inside the cabin");
        }

        void BothWristsAreAtTheRim(Animator animator)
        {
            Transform column = _vehicle.GetComponent<VehicleCabin>().Steering.transform.parent;
            Vector3 left = column.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.LeftHand).position);
            Vector3 right = column.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightHand).position);
            Assert.That(new Vector2(left.x, left.y).magnitude, Is.InRange(0.12f, 0.30f), "left wrist at the rim");
            Assert.That(new Vector2(right.x, right.y).magnitude, Is.InRange(0.12f, 0.30f), "right wrist at the rim");
            Assert.Less(left.x, -0.08f, "left hand on the left of the wheel");
            Assert.Greater(right.x, 0.08f, "right hand on the right of the wheel");
            Assert.Less(Mathf.Abs(left.z) + Mathf.Abs(right.z), 0.3f, "both wrists in the plane of the wheel, not through it");
        }

        // How far a finger is bent: between its first bone and its last, in degrees.
        static float Bent(Animator animator, string finger)
        {
            Vector3 At(string joint) => animator.GetBoneTransform(System.Enum.Parse<HumanBodyBones>(finger + joint)).position;
            return Vector3.Angle(At("Intermediate") - At("Proximal"), At("Distal") - At("Intermediate"));
        }

        // What he holds goes through the middle of his fist: every joint of his fingers lies round it, 3 to 4.5 cm off as measured on the jeep's wheel and on
        // the auto's bar, and the wrist behind (P-0105). That a wrist is near the wheel says nothing of the hand.
        static void TheFistIsRound(Animator animator, SteeringWheel wheel)
        {
            foreach (bool left in new[] { true, false })
            {
                float Off(string bone) =>
                    Vector3.Distance(
                        animator.GetBoneTransform(System.Enum.Parse<HumanBodyBones>((left ? "Left" : "Right") + bone)).position,
                        wheel.Held(left)
                    );
                foreach (string finger in new[] { "Index", "Middle" })
                {
                    foreach (string joint in new[] { "Proximal", "Intermediate", "Distal" })
                    {
                        Assert.Less(Off(finger + joint), 0.055f, $"{(left ? "left" : "right")} {finger}{joint} round what he holds");
                    }
                }

                Assert.That(Off("Hand"), Is.InRange(0.06f, 0.11f), "the wrist behind it");
            }
        }

        [UnityTest]
        public IEnumerator OrdinaryDrivingDoesNotHurt()
        {
            Hold(Key.W);
            yield return Seconds(3f);
            Hold(Key.S);
            yield return Seconds(2.5f);
            Hold();
            yield return Seconds(0.5f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "accelerating and braking hard must cost nothing");
        }
    }
}
