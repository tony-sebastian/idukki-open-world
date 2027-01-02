using System;
using System.Collections.Generic;
using OpenWorld.Core;
using OpenWorld.Rules.Display;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>Hands on the large map: a mouse or a finger drags it, the wheel or two fingers zoom, a short press marks. Keys and a gamepad do the
    /// same.</summary>
    sealed class MapHands
    {
        const float WheelStep = 1.18f;
        const float ShortPress = 10f;
        const float KeysSlide = 900f; // points a second
        const float KeysGrow = 3f; // times larger in a second

        readonly VisualElement _window;
        readonly MapSheet _sheet;
        readonly Action _moved;
        readonly Action<Vector2> _pressed;
        readonly Dictionary<int, Vector2> _down = new Dictionary<int, Vector2>();
        Vector2 _from;
        bool _short;

        /// <param name="moved">The sheet lies otherwise now.</param>
        /// <param name="pressed">A short press at a place in the window.</param>
        public MapHands(VisualElement window, MapSheet sheet, Action moved, Action<Vector2> pressed)
        {
            _window = window;
            _sheet = sheet;
            _moved = moved;
            _pressed = pressed;
            window.RegisterCallback<WheelEvent>(Wheel);
            window.RegisterCallback<PointerDownEvent>(Down);
            window.RegisterCallback<PointerMoveEvent>(Move);
            window.RegisterCallback<PointerUpEvent>(Up);
            window.RegisterCallback<PointerCancelEvent>(e => _down.Remove(e.pointerId));
        }

        public void LetGo()
        {
            foreach (int id in _down.Keys)
            {
                _window.ReleasePointer(id);
            }

            _down.Clear();
        }

        /// <summary>The keys and the gamepad's sticks, read every picture while the map is open.</summary>
        public void Step(float dt)
        {
            Keyboard k = Keyboard.current;
            Gamepad g = Gamepad.current;
            Vector2 push = Vector2.zero;
            float grow = 0f;
            if (k != null)
            {
                push.x = Of(k.dKey, k.rightArrowKey) - Of(k.aKey, k.leftArrowKey);
                push.y = Of(k.sKey, k.downArrowKey) - Of(k.wKey, k.upArrowKey);
                grow = Of(k.equalsKey, k.numpadPlusKey) - Of(k.minusKey, k.numpadMinusKey);
            }

            if (g != null)
            {
                Vector2 stick = g.leftStick.ReadValue();
                push += new Vector2(stick.x, -stick.y);
                grow += g.rightStick.y.ReadValue();
            }

            if (push == Vector2.zero && grow == 0f)
            {
                return;
            }

            _sheet.Slide((-KeysSlide * dt * push).ToRule());
            _sheet.Grow(Mathf.Pow(KeysGrow, grow * dt), _sheet.Window * 0.5f);
            _moved();
        }

        static float Of(ButtonControl one, ButtonControl other) => Mathf.Max(one.ReadValue(), other.ReadValue());

        void Wheel(WheelEvent e)
        {
            _sheet.Grow(e.delta.y > 0f ? 1f / WheelStep : WheelStep, e.localMousePosition.ToRule());
            _moved();
            e.StopPropagation();
        }

        void Down(PointerDownEvent e)
        {
            Vector2 at = e.localPosition;
            _short = _down.Count == 0; // a second finger makes no mark
            _from = at;
            _down[e.pointerId] = at;
            _window.CapturePointer(e.pointerId);
        }

        void Move(PointerMoveEvent e)
        {
            if (!_down.TryGetValue(e.pointerId, out Vector2 was))
            {
                return;
            }

            Vector2 now = e.localPosition;
            _down[e.pointerId] = now;
            _short &= (now - _from).magnitude < ShortPress;
            if (Other(e.pointerId, out Vector2 other))
            {
                _sheet.Pinch(was.ToRule(), now.ToRule(), other.ToRule());
            }
            else
            {
                _sheet.Slide((now - was).ToRule());
            }

            _moved();
        }

        void Up(PointerUpEvent e)
        {
            if (!_down.Remove(e.pointerId))
            {
                return;
            }

            _window.ReleasePointer(e.pointerId);
            if (_short)
            {
                _pressed(e.localPosition);
            }

            _short = false;
        }

        bool Other(int pointer, out Vector2 at)
        {
            foreach (KeyValuePair<int, Vector2> one in _down)
            {
                at = one.Value;
                if (one.Key != pointer)
                {
                    return true;
                }
            }

            at = default;
            return false;
        }
    }
}
