using System.Collections;
using Idukki.Core;
using Idukki.Player;
using Idukki.UI;
using Idukki.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace Idukki.Tests.Play
{
    /// <summary>
    /// Play tests: the real scene, running, driven through the real keyboard path. They prove the game can be played: the jeep sits on
    /// the road, drives, steers, stops; Esc pauses; a fall hurts. The world is not drawn (the camera sees no layers) and time advances
    /// a fixed 1/50 s per frame, so the tests run the same on any machine however slow.
    /// </summary>
    public sealed class DrivingPlayTests
    {
        const int FramesPerSecond = 50;
        static bool _loaded; static Vector3 _startPosition, _autoPosition; static Quaternion _startRotation, _autoRotation; static VehicleController _jeep, _auto;
        // The Input System's own test harness: without it the editor gives the game no input unless its window has the keyboard's
        // attention, which a build machine never has. One harness for the whole class, set up before the scene creates its controls.
        static InputTestFixture _input; static int _inputUpdates;
        VehicleController _vehicle; PlayerHealth _health; PlayerSession _player; PauseMenu _menu; Keyboard _keys;

        [UnitySetUp] public IEnumerator Prepare()
        {
            if (!_loaded)
            {
                _input = new InputTestFixture(); _input.Setup(); InputSystem.onAfterUpdate += CountInputUpdate;
                // The harness switches on an experimental value cache and a self-check for it. The game ships with neither, so test it as shipped.
                InputSystem.settings.SetInternalFeatureFlag("USE_READ_VALUE_CACHING", false); InputSystem.settings.SetInternalFeatureFlag("PARANOID_READ_VALUE_CACHING_CHECKS", false);
                // On a build machine the editor window never has the keyboard's attention; without these two the input would be
                // handed to the editor instead of the game.
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
                yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            }
            Time.captureFramerate = FramesPerSecond;
            _keys = Keyboard.current ?? InputSystem.AddDevice<Keyboard>();
            _health = Object.FindFirstObjectByType<PlayerHealth>(); _player = Object.FindFirstObjectByType<PlayerSession>(); if (!_loaded) _jeep = _player.Vehicle; _vehicle = _jeep; _menu = Object.FindFirstObjectByType<PauseMenu>();
            Assert.IsNotNull(_vehicle, "vehicle"); Assert.IsNotNull(_health, "player health"); Assert.IsNotNull(_menu, "pause menu"); Assert.IsNotNull(_player, "player");
            Camera view = Camera.main; if (view) { view.cullingMask = 0; view.clearFlags = CameraClearFlags.SolidColor; }

            Hold(); _menu.Show(PauseMenu.Page.Closed);
            if (!_loaded)
            {
                _loaded = true; yield return Seconds(2f); _startPosition = _vehicle.transform.position; _startRotation = _vehicle.transform.rotation;
                foreach (VehicleController v in VehicleController.All) if (v != _jeep && v.name.Contains("start")) { _auto = v; _autoPosition = v.transform.position; _autoRotation = v.transform.rotation; }
            }
            else
            {
                // Every test starts the same way: in the jeep at the start, with the auto back where it was parked.
                _player.GetInto(_vehicle); _health.Restore();
                if (_auto) _auto.Teleport(_autoPosition + Vector3.up * 0.05f, _autoRotation);
                _vehicle.Teleport(_startPosition + Vector3.up * 0.15f, _startRotation); yield return Seconds(1.5f);
            }
        }

        [TearDown] public void LetGo() { Hold(); Time.timeScale = 1f; if (_jeep) _jeep.gameObject.SetActive(true); }

        [OneTimeTearDown] public void RestoreInput()
        {
            Time.captureFramerate = 0; InputSystem.onAfterUpdate -= CountInputUpdate; if (_input != null) { _input.TearDown(); _input = null; }
            _loaded = false;
        }

        static void CountInputUpdate() => _inputUpdates++;

        void Hold(params Key[] keys) => InputSystem.QueueStateEvent(_keys, new KeyboardState(keys));

        // One frame. Under the test harness nothing pumps input by itself, so it is pumped here, once, at the end of the frame;
        // if something else already did, it is left alone (two pumps in a frame would swallow "pressed this frame").
        static IEnumerator Frame() { int before = _inputUpdates; yield return null; if (_inputUpdates == before) InputSystem.Update(); }
        static IEnumerator Seconds(float seconds) { for (int i = 0; i < Mathf.CeilToInt(seconds * FramesPerSecond); i++) yield return Frame(); }
        IEnumerator Tap(Key key) { Hold(key); yield return Frame(); yield return Frame(); Hold(); yield return Frame(); yield return Frame(); }

        [UnityTest] public IEnumerator TheJeepRestsOnItsWheels()
        {
            yield return Seconds(1f);
            Assert.IsTrue(_vehicle.AllWheelsGrounded, "all four wheels on the ground"); Assert.Greater(_vehicle.transform.up.y, 0.95f, "upright"); Assert.Less(_vehicle.SpeedKmh, 1.5f, "standing still");
        }

        [UnityTest] public IEnumerator AcceleratingDrivesItForwardThroughTheGears()
        {
            Hold(Key.W); yield return Seconds(5f);
            float travelled = Vector3.Distance(_vehicle.transform.position, _startPosition);
            Assert.Greater(_vehicle.SpeedKmh, 22f, "speed after five seconds of full throttle"); Assert.Less(_vehicle.SpeedKmh, 60f, "a 63 hp jeep is not that quick");
            Assert.Greater(travelled, 12f, "distance covered"); Assert.GreaterOrEqual(_vehicle.Gear, 2, "changed up"); Assert.Greater(_vehicle.transform.up.y, 0.8f, "still upright");
            Assert.Greater(Vector3.Dot(_vehicle.transform.position - _startPosition, _startRotation * Vector3.forward), 8f, "went forwards, not backwards");
        }

        [UnityTest] public IEnumerator TheHandbrakeStopsIt()
        {
            Hold(Key.W); yield return Seconds(3.5f); Assert.Greater(_vehicle.SpeedKmh, 12f);
            Hold(Key.Space); yield return Seconds(5f); Assert.Less(_vehicle.SpeedKmh, 2f, "stopped by the handbrake");
        }

        [UnityTest] public IEnumerator SteeringRightTurnsRight()
        {
            var wheel = _vehicle.GetComponent<VehicleCabin>().Steering; Quaternion wheelBefore = wheel.transform.localRotation;
            Hold(Key.W); yield return Seconds(1.5f); float before = _vehicle.transform.eulerAngles.y;
            Hold(Key.W, Key.D); yield return Seconds(1f); float turned = Mathf.DeltaAngle(before, _vehicle.transform.eulerAngles.y);
            Assert.Greater(_vehicle.SteerAngle, 5f, "front wheels turned right");
            Assert.That(turned, Is.InRange(4f, 100f), "one second of right lock turns the vehicle right, and by a believable amount");
            Assert.Greater(Quaternion.Angle(wheelBefore, wheel.transform.localRotation), 20f, "the steering wheel in the cabin turned");
        }

        [UnityTest] public IEnumerator EscapePausesTheWorldAndResumesIt()
        {
            yield return Tap(Key.Escape);
            Assert.AreEqual(PauseMenu.Page.Pause, _menu.Current); Assert.AreEqual(0f, Time.timeScale); Assert.IsTrue(GameState.MenuOpen);
            Vector3 held = _vehicle.transform.position; Hold(Key.W); yield return Seconds(1f); Hold();
            Assert.Less(Vector3.Distance(held, _vehicle.transform.position), 0.05f, "nothing moves while paused");
            yield return Tap(Key.Escape);
            Assert.AreEqual(PauseMenu.Page.Closed, _menu.Current); Assert.AreEqual(1f, Time.timeScale); Assert.IsFalse(GameState.MenuOpen);
        }

        [UnityTest] public IEnumerator AHardLandingHurts()
        {
            _vehicle.Teleport(_startPosition + Vector3.up * 9f, _startRotation); yield return Seconds(4f);
            Assert.Less(_health.Current, 95f, "a nine-metre drop must hurt"); Assert.Greater(_health.Current, 0f, "but not kill");
        }

        [UnityTest] public IEnumerator GettingOutPutsThePlayerOnFootBesideTheVehicle()
        {
            yield return Tap(Key.F); yield return Seconds(1f);
            Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current); Assert.IsNull(_player.Vehicle, "not driving");
            float apart = Vector3.Distance(_player.transform.position, _vehicle.transform.position);
            Assert.That(apart, Is.InRange(0.8f, 3f), "standing beside the vehicle"); Assert.IsTrue(_player.GetComponent<PlayerWalker>().Grounded, "feet on the ground");
            Vector3 parked = _vehicle.transform.position; Hold(Key.W); yield return Seconds(1f); Hold();
            Assert.Less(Vector3.Distance(parked, _vehicle.transform.position), 0.3f, "the empty vehicle stays where it was left");
        }

        [UnityTest] public IEnumerator OnFootThePlayerWalksAndRunsAtAPersonsSpeed()
        {
            yield return Tap(Key.F); yield return Seconds(0.5f); Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Vector3 from = _player.transform.position; Hold(Key.W); yield return Seconds(3f); float walked = Flat(_player.transform.position - from);
            from = _player.transform.position; Hold(Key.W, Key.LeftShift); yield return Seconds(3f); float ran = Flat(_player.transform.position - from); Hold();
            Assert.That(walked, Is.InRange(2.5f, 5.5f), "three seconds of walking, in metres"); Assert.That(ran, Is.InRange(8f, 16f), "three seconds of running, in metres");
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "walking about costs nothing");
        }

        [UnityTest] public IEnumerator ThePlayerCanGetBackInAndDriveAway()
        {
            yield return Tap(Key.F); yield return Seconds(0.5f); Assert.IsTrue(_player.CanGetIn, "the door is within reach");
            yield return Tap(Key.F); Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current);
            Hold(Key.W); yield return Seconds(4f); Assert.Greater(_vehicle.SpeedKmh, 15f, "driving again");
        }

        [UnityTest] public IEnumerator PeopleWalkTurnToThePlayerAndAnswerWhenSpokenTo()
        {
            Idukki.People.Person walker = null, driver = null;
            foreach (Idukki.People.Person p in Idukki.People.Person.All) { if (p.Walks && !walker) walker = p; if (p.Is == Idukki.People.Person.Role.AutoDriver && p.name.Contains("start")) driver = p; }
            Assert.IsNotNull(walker, "somebody walking"); Assert.IsNotNull(driver, "the driver of the auto near the start");
            // The walker is far away and not drawn; go and stand where he can be seen, then watch him cover ground.
            yield return Tap(Key.F); Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current); var feet = _player.GetComponent<PlayerWalker>(); var talk = _player.GetComponent<Idukki.People.Talk>();
            feet.Teleport(walker.transform.position + walker.transform.right * 9f + Vector3.up * 0.3f, 0f); yield return Seconds(1f); Vector3 was = walker.transform.position;
            yield return Seconds(7f); float covered = Vector3.Distance(was, walker.transform.position);
            Assert.That(covered, Is.InRange(3f, 12f), "he walks his beat at a walking pace"); Assert.IsFalse(walker.Attending, "and takes no notice of somebody nine metres off");
            // Walk up to the auto driver: he turns, the HUD offers to talk, and he answers.
            Vector3 front = driver.transform.position + driver.transform.right * 1.6f; feet.Teleport(front + Vector3.up * 0.1f, Quaternion.LookRotation(driver.transform.position - front).eulerAngles.y);
            yield return Seconds(2f); Assert.IsTrue(driver.Attending, "he notices the player");
            Vector3 toPlayer = (_player.transform.position - driver.transform.position); toPlayer.y = 0f; Assert.Greater(Vector3.Dot(driver.transform.forward, toPlayer.normalized), 0.8f, "and turns to face him");
            Assert.AreSame(driver, talk.Near, "the player can speak to him"); var hud = Object.FindFirstObjectByType<Hud>(); StringAssert.Contains("Talk", hud.Root.Q<UnityEngine.UIElements.Label>("prompt").text);
            yield return Tap(Key.E); Assert.IsTrue(talk.Speaking, "he answers"); Assert.IsNotEmpty(talk.Said); Assert.IsNotEmpty(talk.Means); string first = talk.Said;
            yield return Frame(); Assert.AreEqual(first, hud.Root.Q<UnityEngine.UIElements.Label>("said").text, "his words are on the screen");
            talk.Speak(driver); Assert.AreNotEqual(first, talk.Said, "he does not say the same thing twice running");
            yield return Seconds(5f); Assert.IsFalse(talk.Speaking, "the subtitle goes after a few seconds");
        }

        [UnityTest] public IEnumerator BirdsAreSeenInTheSkyAndHeardInTheTrees()
        {
            var sky = Idukki.Nature.BirdLife.Instance; var song = Object.FindFirstObjectByType<Idukki.Audio.NatureSound>(); Assert.IsNotNull(sky, "bird life"); Assert.IsNotNull(song, "bird song");
            yield return Seconds(20f);
            Assert.GreaterOrEqual(sky.InTheAir, 3, "kites circling and at least one party crossing"); Assert.GreaterOrEqual(song.CallsStarted, 1, "birds have called"); Assert.IsNotEmpty(song.LastBird);
            Transform flapper = null; Quaternion before = Quaternion.identity; Vector3 was = Vector3.zero; bool soaring = false;
            foreach ((string kind, Transform body, Transform left, Transform right) in sky.Birds())
            {
                Assert.Greater(body.position.y - Idukki.Nature.BirdLife.Ground(body.position), 5f, kind + " is clear of the ground");
                Assert.Less(Vector3.Distance(body.position, _vehicle.transform.position), 450f, kind + " is within sight");
                Assert.AreEqual(Quaternion.Angle(Quaternion.identity, left.localRotation), Quaternion.Angle(Quaternion.identity, right.localRotation), 0.5f, kind + ": both wings do the same");
                if (kind.Contains("kite") || kind.Contains("eagle")) soaring = true; else if (!flapper) { flapper = right; before = right.localRotation; was = body.position; }
            }
            Assert.IsTrue(soaring, "a kite or an eagle is up"); Assert.IsNotNull(flapper, "a party of smaller birds is crossing");
            float moved = 0f; for (int i = 0; i < 12 && flapper; i++) { yield return Frame(); moved = Mathf.Max(moved, Quaternion.Angle(before, flapper.localRotation)); }
            Assert.Greater(moved, 8f, "its wings beat"); if (flapper) Assert.Greater(Vector3.Distance(was, flapper.parent.position), 1f, "and it flies");
        }

        [UnityTest] public IEnumerator ThePlayerCanTakeAnAutoRickshaw()
        {
            VehicleController auto = _auto;
            Assert.IsNotNull(auto, "an auto near the start"); Assert.IsFalse(auto.Occupied); VehicleCabin cabin = auto.GetComponent<VehicleCabin>();
            yield return Seconds(1f); Assert.Greater(auto.transform.up.y, 0.97f, "it stands level on its three wheels"); Assert.Less(auto.SpeedKmh, 1f, "and does not roll away");
            yield return Tap(Key.F); Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            _player.GetComponent<PlayerWalker>().Teleport(auto.transform.TransformPoint(new Vector3(cabin.DoorSide, -0.36f, cabin.SeatPoint.z)), auto.transform.eulerAngles.y);
            yield return Seconds(0.3f); Assert.AreSame(auto, _player.Nearby, "standing beside the auto"); Assert.IsTrue(_player.CanGetIn);
            yield return Tap(Key.F); Assert.AreSame(auto, _player.Vehicle, "at the auto's handlebar"); Assert.IsTrue(auto.Occupied); Assert.IsFalse(_vehicle.Occupied, "the jeep is left empty");
            var body = Object.FindFirstObjectByType<PlayerBody>(); var animator = body.GetComponent<Animator>(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // It is parked at the edge of the road, where a blind straight run ends in the verge. Give it the jeep's place, and the road to itself.
            _vehicle.gameObject.SetActive(false); auto.Teleport(_startPosition + Vector3.up * 0.1f, _startRotation); yield return Seconds(1f);
            Hold(Key.W); yield return Seconds(7f);
            Assert.That(auto.SpeedKmh, Is.InRange(18f, 70f), $"it pulls away and stays within what an auto can do (gear {auto.Gear}, {auto.EngineRpm:0} rpm, nose {auto.transform.forward.y:+0.00;-0.00}, throttle {auto.Throttle01:0.0})"); Assert.Greater(auto.transform.up.y, 0.9f, "upright");
            Assert.Less(Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.LeftHand).position, cabin.Steering.GripWorld(true)), 0.15f, "left hand on its grip");
            Assert.Less(Vector3.Distance(animator.GetBoneTransform(HumanBodyBones.RightHand).position, cabin.Steering.GripWorld(false)), 0.15f, "right hand on its grip");
            Assert.Less(Mathf.Abs(auto.transform.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.Hips).position).x), 0.12f, "the driver sits in the middle");
            Hold(Key.W, Key.D); yield return Seconds(3f); Hold();
            Assert.Greater(auto.transform.up.y, 0.85f, "full lock at speed does not tip it over");
            Hold(Key.Space); yield return Seconds(4f); Hold(); yield return Tap(Key.F); Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "and the driver can step out again");
        }

        [UnityTest] public IEnumerator NobodyGetsOutOfAMovingVehicleOrIntoAFarOne()
        {
            Hold(Key.W); yield return Seconds(3f); yield return Tap(Key.F);
            Assert.AreEqual(PlayerSession.Mode.Driving, _player.Current, "still at the wheel at speed");
            Hold(Key.Space); yield return Seconds(4f); Hold(); yield return Tap(Key.F); Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Hold(Key.S); yield return Seconds(4f); Hold(); Assert.IsFalse(_player.CanGetIn, "walked away from it");
            yield return Tap(Key.F); Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current, "too far to get in");
        }

        [UnityTest] public IEnumerator AHighFallOnFootHurtsAndALowOneDoesNot()
        {
            yield return Tap(Key.F); yield return Seconds(0.5f); var walker = _player.GetComponent<PlayerWalker>(); Vector3 ground = _player.transform.position;
            walker.Teleport(ground + Vector3.up * 1.2f, 0f); yield return Seconds(1.5f); Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "a 1.2 m drop");
            walker.Teleport(ground + Vector3.up * 7f, 0f); yield return Seconds(2.5f); Assert.That(_health.Current, Is.InRange(20f, 80f), "a 7 m drop");
        }

        [UnityTest] public IEnumerator ThePlayersBodyKeepsHumanProportionsWhileWalking()
        {
            var body = Object.FindFirstObjectByType<PlayerBody>(); Assert.IsNotNull(body, "the player's body"); var animator = body.GetComponent<Animator>(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Tap(Key.F); yield return Seconds(0.5f); Hold(Key.W); yield return Seconds(2.5f);
            Vector3 At(HumanBodyBones bone) => animator.GetBoneTransform(bone).position; float feet = body.transform.position.y;
            Assert.That(Vector3.Distance(At(HumanBodyBones.LeftUpperArm), At(HumanBodyBones.LeftLowerArm)), Is.InRange(0.2f, 0.36f), "upper arm length");
            Assert.That(Vector3.Distance(At(HumanBodyBones.LeftLowerArm), At(HumanBodyBones.LeftHand)), Is.InRange(0.18f, 0.33f), "forearm length");
            Assert.That(Vector3.Distance(At(HumanBodyBones.LeftUpperLeg), At(HumanBodyBones.LeftLowerLeg)), Is.InRange(0.33f, 0.52f), "thigh length");
            Assert.That(Vector3.Distance(At(HumanBodyBones.LeftHand), At(HumanBodyBones.LeftIndexDistal)), Is.InRange(0.08f, 0.2f), "hand to fingertip");
            Assert.That(At(HumanBodyBones.Head).y - feet, Is.InRange(1.35f, 1.7f), "head above the feet");
            Assert.Less(At(HumanBodyBones.LeftHand).y, At(HumanBodyBones.LeftUpperArm).y - 0.25f, "arms hang by the sides, not out like wings"); Assert.Less(At(HumanBodyBones.RightHand).y, At(HumanBodyBones.RightUpperArm).y - 0.25f);
            Assert.That(Mathf.Min(At(HumanBodyBones.LeftFoot).y, At(HumanBodyBones.RightFoot).y) - feet, Is.InRange(-0.05f, 0.25f), "a foot on the ground");
            Assert.Greater(animator.GetFloat("Speed"), 0.8f, "the walk animation follows the movement"); Assert.IsFalse(body.SeatedAtTheWheel);
        }

        [UnityTest] public IEnumerator FeetFollowTheGroundOnASlopeAndTheBodyTurnsWhereItWalks()
        {
            yield return Tap(Key.F); yield return Seconds(0.5f); var walker = _player.GetComponent<PlayerWalker>(); var body = Object.FindFirstObjectByType<PlayerBody>(); var animator = body.GetComponent<Animator>(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            // A ramp of 20 degrees, well above everything else, to stand on sideways: one foot has to be higher than the other.
            var ramp = GameObject.CreatePrimitive(PrimitiveType.Cube); ramp.transform.localScale = new Vector3(8f, 0.5f, 8f); ramp.transform.SetPositionAndRotation(_startPosition + Vector3.up * 40f, Quaternion.Euler(0f, 0f, 20f)); Physics.SyncTransforms();
            walker.Teleport(ramp.transform.position + Vector3.up * 0.8f, 0f); yield return Seconds(2f);
            float Above(HumanBodyBones bone) { Vector3 p = animator.GetBoneTransform(bone).position; return Physics.Raycast(p + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 1f, ~0, QueryTriggerInteraction.Ignore) ? p.y - hit.point.y : 9f; }
            float left = Above(HumanBodyBones.LeftFoot), right = Above(HumanBodyBones.RightFoot); float step = Mathf.Abs(animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y - animator.GetBoneTransform(HumanBodyBones.RightFoot).position.y);
            Assert.That(left, Is.InRange(0.02f, 0.16f), "left ankle above the slope"); Assert.That(right, Is.InRange(0.02f, 0.16f), "right ankle above the slope"); Assert.Greater(step, 0.03f, "one foot is higher than the other");
            Object.Destroy(ramp); walker.Teleport(_startPosition + Vector3.up * 0.3f, _startRotation.eulerAngles.y); yield return Seconds(1f);
            Hold(Key.D); yield return Seconds(1.5f); Vector3 going = walker.Velocity; going.y = 0f;
            Assert.Greater(going.magnitude, 0.5f, "walking to the right"); Assert.Less(Vector3.Angle(body.transform.forward, going), 20f, "he faces the way he walks, he does not slide sideways"); Hold();
        }

        [UnityTest] public IEnumerator TheDriverSitsInsideTheVehicleWithHandsOnTheWheel()
        {
            var body = Object.FindFirstObjectByType<PlayerBody>(); var animator = body.GetComponent<Animator>(); animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            yield return Seconds(1.5f); Assert.IsTrue(body.SeatedAtTheWheel);
            Vector3 In(HumanBodyBones bone) => _vehicle.transform.InverseTransformPoint(animator.GetBoneTransform(bone).position);
            Assert.That(In(HumanBodyBones.Head).y, Is.InRange(0.55f, 1.15f), "the head is under the roof and above the dashboard");
            Assert.That(In(HumanBodyBones.Hips).y, Is.InRange(0.15f, 0.6f), "the hips are on the seat"); Assert.That(In(HumanBodyBones.Hips).x, Is.InRange(0.15f, 0.6f), "on the right-hand seat");
            Transform column = _vehicle.GetComponent<VehicleCabin>().Steering.transform.parent;
            Vector3 left = column.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.LeftHand).position), right = column.InverseTransformPoint(animator.GetBoneTransform(HumanBodyBones.RightHand).position);
            Assert.That(new Vector2(left.x, left.y).magnitude, Is.InRange(0.12f, 0.30f), "left wrist at the rim"); Assert.That(new Vector2(right.x, right.y).magnitude, Is.InRange(0.12f, 0.30f), "right wrist at the rim");
            Assert.Less(left.x, -0.08f, "left hand on the left of the wheel"); Assert.Greater(right.x, 0.08f, "right hand on the right of the wheel");
            Assert.Less(Mathf.Abs(left.z) + Mathf.Abs(right.z), 0.3f, "both wrists in the plane of the wheel, not through it");
            Assert.Less(Mathf.Abs(In(HumanBodyBones.LeftFoot).x) + Mathf.Abs(In(HumanBodyBones.RightFoot).x), 1.4f, "both feet inside the cabin");
            // Fingers closed round the rim at the wheel, open again on foot.
            float Reach(HumanBodyBones tip, HumanBodyBones wrist) => Vector3.Distance(animator.GetBoneTransform(tip).position, animator.GetBoneTransform(wrist).position);
            Assert.AreEqual(1f, body.Holding, 0.01f, "holding the wheel");
            // Unity's own reading of the pose: a finger's "Stretched" muscle is +1 with the finger straight out and -1 with it closed into the palm.
            var pose = new HumanPose(); var reader = new HumanPoseHandler(animator.avatar, animator.transform); reader.GetHumanPose(ref pose); reader.Dispose();
            foreach (string muscle in new[] { "Left Index 1 Stretched", "Left Middle 2 Stretched", "Right Index 1 Stretched", "Right Middle 2 Stretched" })
                Assert.Less(pose.muscles[System.Array.IndexOf(HumanTrait.MuscleName, muscle)], -0.25f, muscle + ": the fingers close towards the palm, not backwards"); float closedLeft = Reach(HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftHand), closedRight = Reach(HumanBodyBones.RightMiddleDistal, HumanBodyBones.RightHand);
            Hold(Key.W); yield return Seconds(3f); Hold();
            Dial dial = _vehicle.GetComponentInChildren<Dial>(); Assert.IsNotNull(dial, "a speedometer on the dashboard"); Assert.AreEqual(_vehicle.SpeedKmh, dial.Shown, 6f, "the needle shows the speed");
            Hold(Key.Space); yield return Seconds(4f); Hold(); yield return Tap(Key.F); yield return Seconds(1f); Assert.AreEqual(PlayerSession.Mode.OnFoot, _player.Current);
            Assert.Less(closedLeft, 0.8f * Reach(HumanBodyBones.LeftIndexDistal, HumanBodyBones.LeftHand), "the left hand's fingers were closed at the wheel");
            Assert.Less(closedRight, 0.8f * Reach(HumanBodyBones.RightMiddleDistal, HumanBodyBones.RightHand), "the right hand's fingers were closed at the wheel");
        }

        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        [UnityTest] public IEnumerator OrdinaryDrivingDoesNotHurt()
        {
            Hold(Key.W); yield return Seconds(3f); Hold(Key.S); yield return Seconds(2.5f); Hold(); yield return Seconds(0.5f);
            Assert.AreEqual(PlayerHealth.Max, _health.Current, 0.01f, "accelerating and braking hard must cost nothing");
        }
    }
}
