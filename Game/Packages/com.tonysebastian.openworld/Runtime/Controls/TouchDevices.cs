using System;
using OpenWorld.Rules.Touch;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace OpenWorld.Controls
{
    /// <summary>
    /// The thumbs as a gamepad and a mouse: every action of the game has a button on a gamepad already (<see cref="GameControls"/>), so a phone needs no
    /// controls of its own, and what works with a gamepad works with thumbs.
    /// </summary>
    public sealed class TouchDevices : IDisposable
    {
        static readonly (TouchControl control, GamepadButton button)[] Buttons =
        {
            (TouchControl.Jump, GamepadButton.South),
            (TouchControl.Dive, GamepadButton.East),
            (TouchControl.Talk, GamepadButton.West),
            (TouchControl.Enter, GamepadButton.North),
            (TouchControl.Weapon, GamepadButton.DpadRight),
            (TouchControl.Mundu, GamepadButton.DpadLeft),
            (TouchControl.Handbrake, GamepadButton.South),
            (TouchControl.Horn, GamepadButton.LeftStick),
            (TouchControl.Lamps, GamepadButton.DpadLeft),
            (TouchControl.Work, GamepadButton.DpadDown),
            (TouchControl.Recover, GamepadButton.Select),
            (TouchControl.View, GamepadButton.RightStick),
            (TouchControl.Map, GamepadButton.DpadUp),
            (TouchControl.Menu, GamepadButton.Start),
        };

        readonly Gamepad _pad = InputSystem.AddDevice<Gamepad>("Thumbs");
        readonly Mouse _mouse = InputSystem.AddDevice<Mouse>("Looking thumb");

        /// <param name="look">How far the looking finger went, in the points a mouse would have gone.</param>
        public void Send(TouchHands hands, bool driving, float steer, Vector2 look)
        {
            var state = new GamepadState { leftStick = driving ? new Vector2(steer, 0f) : new Vector2(hands.Stick.X, hands.Stick.Y) };
            state.rightTrigger = hands.IsDown(TouchControl.Gas) || hands.IsDown(TouchControl.Strike) ? 1f : 0f;
            state.leftTrigger = hands.IsDown(TouchControl.Brake) ? 1f : 0f;
            foreach ((TouchControl control, GamepadButton button) in Buttons)
            {
                if (hands.IsDown(control))
                {
                    state = state.WithButton(button);
                }
            }

            if (!driving && hands.Stick.Running)
            {
                state = state.WithButton(GamepadButton.LeftStick);
            }

            InputSystem.QueueStateEvent(_pad, state);
            InputSystem.QueueStateEvent(_mouse, new MouseState { delta = look });
        }

        public void Dispose()
        {
            InputSystem.RemoveDevice(_pad);
            InputSystem.RemoveDevice(_mouse);
        }
    }
}
