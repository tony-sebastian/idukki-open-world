using System;
using System.Collections.Generic;
using NUnit.Framework;
using OpenWorld.Controls;
using OpenWorld.Rules.Touch;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Idukki.Tests
{
    /// <summary>From the thumb on the glass to the pedal: what a phone's screen reports, what the rules make of it, and what the game's controls then
    /// read.</summary>
    public sealed class TouchToPedalTests : IDisposable
    {
        const float Wide = 4f / 3f;

        InputTestFixture _input;
        GameControls _controls;
        TouchDevices _devices;
        TouchHands _hands;
        TouchLayout _layout;

        [SetUp]
        public void Make()
        {
            _input = new InputTestFixture();
            _input.Setup();
            InputSystem.AddDevice<Keyboard>();
            _controls = new GameControls(false) { Mode = ControlContext.OnFoot };
            _devices = new TouchDevices();
            _hands = new TouchHands();
            _layout = TouchLayout.Read("");
        }

        [TearDown]
        public void Dispose()
        {
            _devices.Dispose();
            _controls.Asset.Disable();
            Object.DestroyImmediate(_controls.Asset);
            _input.TearDown();
        }

        static TouchSight Sight(bool driving) =>
            new TouchSight(driving, false, false, false, false, false, driving, false, false, false, Steering.Arrows);

        void Read(bool driving, params TouchControl[] pressed)
        {
            var fingers = new List<Finger>();
            foreach (TouchControl control in pressed)
            {
                TouchPlace place = _layout.Of(control);
                fingers.Add(new Finger(10 + (int)control, TouchLayout.FromLeft(place, Wide), place.Up));
            }

            _hands.Read(fingers, _layout, Sight(driving), Wide);
            _devices.Send(_hands, driving, _hands.Steer(Steering.Arrows, 0f), Vector2.zero);
            InputSystem.Update();
        }

        [Test]
        public void GasBrakeAndSteeringReachTheVehicleAfterHeWasOnFoot()
        {
            Read(false, TouchControl.Jump);
            Read(false);
            _controls.Mode = ControlContext.Driving;
            Read(true);
            Read(true, TouchControl.Gas);
            Assert.AreEqual(1f, _controls.Throttle.ReadValue<float>(), 0.01f, "gas");
            Read(true, TouchControl.Gas, TouchControl.SteerRight);
            Assert.AreEqual(1f, _controls.Steer.ReadValue<float>(), 0.05f, "to the right");
            Read(true, TouchControl.Brake);
            Assert.AreEqual(-1f, _controls.Throttle.ReadValue<float>(), 0.01f, "brake");
            Assert.IsFalse(_controls.Handbrake.IsPressed(), "and nobody pulled the handbrake");
        }

        [Test]
        public void AThumbThatLiesStillStaysDown()
        {
            var glass = InputSystem.AddDevice<Touchscreen>();
            InputSystem.QueueStateEvent(
                glass,
                new TouchState
                {
                    touchId = 4,
                    position = new Vector2(300f, 80f),
                    phase = TouchPhase.Began,
                }
            );
            for (int i = 0; i < 200; i++)
            {
                InputSystem.Update();
                bool down = false;
                foreach (UnityEngine.InputSystem.Controls.TouchControl touch in glass.touches)
                {
                    down |= touch.press.isPressed;
                }

                Assert.IsTrue(down, "after " + i + " pictures");
            }
        }
    }
}
