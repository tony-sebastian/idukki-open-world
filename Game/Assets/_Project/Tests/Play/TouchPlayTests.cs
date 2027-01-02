using System.Collections;
using System.Collections.Generic;
using Idukki.UI;
using NUnit.Framework;
using OpenWorld.Player;
using OpenWorld.Rules.Touch;
using OpenWorld.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Idukki.Tests.Play
{
    /// <summary>The game with nothing but thumbs on a glass (docs/briefs/four-platforms.md): he walks, runs, looks about, jumps, gets in and drives.</summary>
    public sealed partial class DrivingPlayTests
    {
        readonly Dictionary<int, Vector2> _onTheGlass = new Dictionary<int, Vector2>();

        // A finger at a place given in screen heights from the bottom left.
        void Put(Touchscreen glass, int id, float x, float y)
        {
            var at = new Vector2(x, y) * Screen.height;
            bool there = _onTheGlass.TryGetValue(id, out Vector2 before);
            _onTheGlass[id] = at;
            InputSystem.QueueStateEvent(
                glass,
                new TouchState
                {
                    touchId = id,
                    position = at,
                    delta = there ? at - before : Vector2.zero,
                    phase = there ? TouchPhase.Moved : TouchPhase.Began,
                }
            );
        }

        void Lift(Touchscreen glass, int id)
        {
            InputSystem.QueueStateEvent(
                glass,
                new TouchState
                {
                    touchId = id,
                    position = _onTheGlass[id],
                    phase = TouchPhase.Ended,
                }
            );
            _onTheGlass.Remove(id);
        }

        void PutOn(Touchscreen glass, int id, TouchControl control)
        {
            TouchPlace place = TouchScreen.Instance.Layout.Of(control);
            Put(glass, id, TouchLayout.FromLeft(place, Screen.width / (float)Screen.height), place.Up);
        }

        IEnumerator TheOtherThumbLooksAbout(Touchscreen glass)
        {
            float heading = Camera.main.transform.eulerAngles.y;
            // Where no button lies, on a narrow screen too (at 1.2 and 0.6 the thumb came down on the button for the mundu).
            Put(glass, 2, 0.72f, 0.75f);
            yield return Seconds(0.1f);
            for (int i = 1; i <= 10; i++)
            {
                Put(glass, 2, 0.72f + i * 0.03f, 0.75f);
                yield return Frame();
            }

            yield return Seconds(0.5f);
            Assert.Greater(
                Mathf.Abs(Mathf.DeltaAngle(heading, Camera.main.transform.eulerAngles.y)),
                15f,
                "the other thumb looks about while he runs"
            );
            Lift(glass, 2);
        }

        [UnityTest, Timeout(900000)]
        public IEnumerator WithThumbsAloneHeWalksRunsLooksJumpsAndDrives()
        {
            yield return OnFoot();
            string kept = PlayerPrefs.GetString("Idukki.Touch.Layout", "");
            PlayerPrefs.DeleteKey("Idukki.Touch.Layout");
            var glass = InputSystem.AddDevice<Touchscreen>();
            TouchScreen screen = TouchScreen.Make();
            Assert.IsNotNull(screen, "the controls on the glass");
            var him = _player.GetComponent<PlayerWalker>();
            BesideTheJeep(him);
            yield return Seconds(1f);
            float walking = 0f;
            yield return TheStickWalksHimAndTheButtonMakesHimRun(glass, him, pace => walking = pace);
            BesideTheJeep(him);
            yield return SlidUpHeRunsOnByHimself(glass, him, walking);
            yield return TheButtonMakesHimJump(glass, him);
            yield return TheThumbsDriveTheJeep(glass, screen);
            InputSystem.RemoveDevice(glass);
            Object.Destroy(screen.gameObject);
            if (kept.Length > 0)
            {
                PlayerPrefs.SetString("Idukki.Touch.Layout", kept);
            }

            _jeep.Teleport(_startPosition, _startRotation);
            yield return Seconds(1f);
        }

        // Never in it.
        static void BesideTheJeep(PlayerWalker him) =>
            him.Teleport(_startPosition + _startRotation * Vector3.right * 2.4f + Vector3.up * 0.3f, _startRotation.eulerAngles.y);

        static float Pace(PlayerWalker him) => new Vector2(him.Velocity.x, him.Velocity.z).magnitude;

        IEnumerator TheStickWalksHimAndTheButtonMakesHimRun(Touchscreen glass, PlayerWalker him, System.Action<float> tell)
        {
            Put(glass, 1, 0.4f, 0.3f);
            yield return Seconds(0.2f);
            Put(glass, 1, 0.4f, 0.41f);
            yield return Seconds(2f);
            Assert.That(Pace(him), Is.InRange(0.5f, 2.2f), "half pushed, he walks");
            Put(glass, 1, 0.4f, 0.55f);
            yield return Seconds(2f);
            float walking = Pace(him);
            tell(walking);
            Assert.That(walking, Is.InRange(1.0f, 2.2f), "the stick only walks him, to its rim too");
            PutOn(glass, 7, TouchControl.Sprint);
            yield return Seconds(0.1f);
            Lift(glass, 7);
            yield return Seconds(2f);
            Assert.Greater(Pace(him), walking + 1f, "the button for it makes him run");
            yield return TheOtherThumbLooksAbout(glass);
            Lift(glass, 1);
            yield return Seconds(1.5f);
            Assert.Less(Pace(him), 0.3f, "both thumbs off: he stands");
        }

        IEnumerator SlidUpHeRunsOnByHimself(Touchscreen glass, PlayerWalker him, float walking)
        {
            Put(glass, 1, 0.4f, 0.3f);
            yield return Seconds(0.2f);
            Put(glass, 1, 0.4f, 0.75f);
            yield return Seconds(0.2f);
            Lift(glass, 1);
            yield return Seconds(1.5f);
            Assert.Greater(Pace(him), walking + 1f, "slid up and let go, he runs on by himself");
            Put(glass, 1, 0.4f, 0.3f);
            yield return Seconds(0.2f);
            Lift(glass, 1);
            yield return Seconds(1.5f);
            Assert.Less(Pace(him), 0.3f, "touched again, he stands");
        }

        IEnumerator TheButtonMakesHimJump(Touchscreen glass, PlayerWalker him)
        {
            float ground = him.transform.position.y;
            PutOn(glass, 3, TouchControl.Jump);
            float high = 0f;
            for (int i = 0; i < 40; i++)
            {
                yield return Frame();
                high = Mathf.Max(high, him.transform.position.y - ground);
            }

            Lift(glass, 3);
            Assert.Greater(high, 0.25f, "he jumps");
            yield return Seconds(1f);
        }

        IEnumerator TheThumbsDriveTheJeep(Touchscreen glass, TouchScreen screen)
        {
            _jeep.Teleport(_startPosition, _startRotation);
            _player.GetInto(_jeep);
            yield return Seconds(2f);
            Vector3 from = _jeep.transform.position;
            PutOn(glass, 4, TouchControl.Gas);
            float fastest = 0f;
            for (float t = 0f; t < 3f; t += Time.deltaTime)
            {
                yield return Frame();
                fastest = Mathf.Max(fastest, _jeep.SpeedKmh);
            }

            Gamepad thumbs = Gamepad.current;
            string how =
                $"{_player.Current}, throttle {_jeep.Throttle01:0.00}, trigger "
                + $"{(thumbs == null ? -1f : thumbs.rightTrigger.ReadValue()):0.00}, fingers {screen.Fingers.Count}, "
                + $"engine {_jeep.EngineRunning}, jeep's health {_jeep.GetComponent<VehicleDamage>().Health:0}, gear {_jeep.Gear}, went "
                + $"{(_jeep.transform.position - from).magnitude:0.0} m, at {_jeep.transform.position}, upright {_jeep.transform.up.y:0.00}";
            Assert.Greater(fastest, 6f, "the right thumb gives gas: " + how);
            PutOn(glass, 5, TouchControl.SteerRight);
            yield return Seconds(0.8f);
            Assert.Greater(_jeep.SteerAngle, 2f, "the left thumb steers");
            Lift(glass, 5);
            Lift(glass, 4);
            PutOn(glass, 6, TouchControl.Brake);
            yield return Seconds(2f);
            Lift(glass, 6);
            Assert.Greater((_jeep.transform.position - from).magnitude, 3f, "it went");
        }
    }
}
