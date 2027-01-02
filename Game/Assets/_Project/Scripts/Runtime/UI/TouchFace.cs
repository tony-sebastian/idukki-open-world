using OpenWorld.Rules.Touch;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>
    /// One control under a thumb as it is seen: a plate, a sign, and its word while that is still needed. The look is UI/Touch/Touch.uss; where it
    /// lies and when it is there is <see cref="TouchLayout"/> and <see cref="TouchSight"/>.
    /// </summary>
    public sealed class TouchFace : VisualElement
    {
        readonly VisualElement _sign = new VisualElement { pickingMode = PickingMode.Ignore };
        readonly Label _word = new Label { pickingMode = PickingMode.Ignore };
        readonly bool _offer;
        readonly bool _pedal;
        readonly float _letters; // their height, as a share of the control's
        string _signNow = "";

        public TouchFace(TouchControl control)
        {
            Control = control;
            name = "thumb-" + control;
            pickingMode = PickingMode.Ignore;
            AddToClassList("thumb");
            string kind = Kind(control);
            _offer = kind == "thumb--offer";
            _pedal = kind == "thumb--pedal";
            _letters =
                _offer ? 0.27f
                : control == TouchControl.Stick ? 0.085f
                : control == TouchControl.Map ? 0.13f
                : 0.17f;
            if (kind.Length > 0)
            {
                AddToClassList(kind);
            }

            _word.AddToClassList("thumb__word");
            _sign.AddToClassList(control == TouchControl.Stick ? "thumb__knob" : "thumb__sign");
            Add(_sign);
            (control == TouchControl.Stick ? _sign : this).Add(_word);
        }

        public TouchControl Control { get; }

        static string Kind(TouchControl control)
        {
            switch (control)
            {
                case TouchControl.Stick:
                    return "thumb--stick";
                case TouchControl.Wheel:
                    return "thumb--wheel";
                case TouchControl.Map:
                    return "thumb--map";
                case TouchControl.Strike:
                    return "thumb--main";
                case TouchControl.Gas:
                case TouchControl.Brake:
                    return "thumb--pedal";
                default:
                    return TouchLayout.Broad(control) > 1f ? "thumb--offer" : "";
            }
        }

        /// <summary>What it does now.</summary>
        /// <param name="named">Its word is written as well.</param>
        public void Say(TouchWord what, bool named)
        {
            named = (named || _offer) && what.Word.Length > 0;
            if (_word.text != what.Word)
            {
                _word.text = what.Word;
            }

            _word.style.display = named ? DisplayStyle.Flex : DisplayStyle.None;
            EnableInClassList("thumb--named", named && !_offer);
            if (_signNow == what.Sign)
            {
                return;
            }

            _sign.RemoveFromClassList("sign--" + _signNow);
            _sign.AddToClassList("sign--" + what.Sign);
            _signNow = what.Sign;
        }

        /// <param name="high">The height of the panel in its own points.</param>
        public void Lie(TouchPlace place, float solid, float high, float wide)
        {
            float size = place.Size * high;
            float across = size * TouchLayout.Broad(Control);
            style.height = size;
            style.width = across;
            style.left = TouchLayout.FromLeft(place, wide / high) * high - across * 0.5f;
            style.top = high - place.Up * high - size * 0.5f;
            style.opacity = solid;
            _word.style.fontSize = size * _letters;
            if (_pedal)
            {
                return;
            }

            float round = Mathf.Min(size, across) * 0.5f;
            style.borderTopLeftRadius = style.borderTopRightRadius = style.borderBottomLeftRadius = style.borderBottomRightRadius = round;
        }

        /// <summary>The ring of the stick at its place, in panel points from the top left, and its knob where the thumb is now.</summary>
        public void LieAt(Vector2 middle, Vector2 knob)
        {
            float size = resolvedStyle.width;
            style.left = middle.x - size * 0.5f;
            style.top = middle.y - size * 0.5f;
            _sign.style.translate = new Translate(knob.x * size * 0.34f, -knob.y * size * 0.34f);
        }

        public void Turn(float degrees) => _sign.style.rotate = new Rotate(degrees);

        public void Show(bool down, bool on)
        {
            EnableInClassList("thumb--down", down);
            EnableInClassList("thumb--on", on);
        }
    }
}
