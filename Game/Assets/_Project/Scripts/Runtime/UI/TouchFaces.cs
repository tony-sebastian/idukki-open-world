using System;
using System.Collections.Generic;
using Idukki.Rules.Touch;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>All controls under the thumbs, drawn: which are there, what stands on them, which are pressed.</summary>
    sealed class TouchFaces
    {
        readonly Dictionary<TouchControl, TouchFace> _faces = new Dictionary<TouchControl, TouchFace>();
        readonly VisualElement _root;
        readonly Label _hint = new Label("Slide here to look around") { pickingMode = PickingMode.Ignore, name = "thumb-hint" };
        Vector2 _laidFor;

        public TouchFaces(VisualElement root)
        {
            _root = root;
            root.pickingMode = PickingMode.Ignore;
            root.style.flexGrow = 1f;
            foreach (TouchControl control in TouchLayout.All)
            {
                var face = new TouchFace(control);
                _faces[control] = face;
                root.Add(face);
            }

            _hint.AddToClassList("thumb-hint");
            root.Add(_hint);
        }

        /// <summary>They are laid out anew the next time.</summary>
        public void LayAgain() => _laidFor = Vector2.zero;

        /// <summary>Shows those that <paramref name="there"/> says, each where it belongs.</summary>
        public void Arrange(TouchLayout layout, Predicate<TouchControl> there)
        {
            Rect panel = _root.contentRect;
            bool moved = panel.size != _laidFor;
            _laidFor = panel.size;
            foreach (TouchFace face in _faces.Values)
            {
                if (moved)
                {
                    face.Lie(layout.Of(face.Control), layout.Solid, panel.height, panel.width);
                }

                face.style.display = there(face.Control) ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        /// <summary>While he arranges them: all with their words, the chosen one marked.</summary>
        public void ShowToArrange(TouchSight sight, TouchControl chosen)
        {
            var offers = new TouchOffers(false, false, "", "Take passengers");
            foreach (TouchFace face in _faces.Values)
            {
                face.Say(TouchWords.On(face.Control, sight, offers), true);
                face.Show(false, false);
                face.EnableInClassList("thumb--chosen", face.Control == chosen);
            }

            _hint.style.display = DisplayStyle.None;
        }

        public void Draw(TouchHands hands, TouchLayout layout, TouchSight sight, TouchOffers offers, TouchLearned learned)
        {
            Arrange(layout, sight.Shows);
            foreach (TouchFace face in _faces.Values)
            {
                face.Say(TouchWords.On(face.Control, sight, offers), !learned.Knows(face.Control));
                face.Show(hands.IsDown(face.Control), false);
                face.RemoveFromClassList("thumb--chosen");
            }

            _faces[TouchControl.Sprint].Show(hands.IsDown(TouchControl.Sprint), hands.Stick.Sprints);
            _faces[TouchControl.Weapon].Show(hands.IsDown(TouchControl.Weapon), sight.Armed);
            _faces[TouchControl.Wheel].Show(hands.WheelTurn != 0f, false);
            _faces[TouchControl.Wheel].Turn(hands.WheelTurn);
            _hint.style.display =
                sight.Shows(TouchControl.Stick) && learned.KnowsTheStick && !learned.KnowsLooking ? DisplayStyle.Flex : DisplayStyle.None;
            DrawStick(hands.Stick, layout, learned);
        }

        void DrawStick(TouchStick held, TouchLayout layout, TouchLearned learned)
        {
            TouchFace stick = _faces[TouchControl.Stick];
            stick.Say(TouchWords.On(TouchControl.Stick, default, default), !learned.KnowsTheStick);
            stick.Show(false, held.Running);
            float high = _root.contentRect.height;
            TouchPlace home = layout.Of(TouchControl.Stick);
            float x = held.Held ? held.MiddleX : TouchLayout.FromLeft(home, _root.contentRect.width / Mathf.Max(1f, high));
            float y = held.Held ? held.MiddleY : home.Up;
            stick.LieAt(new Vector2(x * high, high - y * high), new Vector2(held.X, held.Y));
        }
    }
}
