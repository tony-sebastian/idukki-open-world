using System.Collections.Generic;
using Idukki.Rules.Touch;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace Idukki.UI
{
    /// <summary>How the touch controls look: round, see-through, with a drawn sign on each. Only drawing; where they lie and when they are there is <see
    /// cref="TouchLayout"/> and <see cref="TouchSight"/>.</summary>
    public sealed class TouchFace : VisualElement
    {
        static readonly Color Ink = new Color(1f, 0.98f, 0.92f);
        static readonly Color Glass = new Color(0.05f, 0.08f, 0.06f);
        static readonly Color Lit = new Color(1f, 0.77f, 0.18f);

        [NoAutoStaticsCleanup]
        static readonly Dictionary<TouchControl, string> Words = new Dictionary<TouchControl, string>
        {
            { TouchControl.Jump, "Jump" },
            { TouchControl.Sprint, "Sprint" },
            { TouchControl.Dive, "Dive" },
            { TouchControl.Strike, "Hit" },
            { TouchControl.Weapon, "Urumi" },
            { TouchControl.Talk, "Talk" },
            { TouchControl.Enter, "Get in" },
            { TouchControl.Mundu, "Mundu" },
            { TouchControl.Gas, "Go" },
            { TouchControl.Brake, "Stop" },
            { TouchControl.Handbrake, "Hold" },
            { TouchControl.Horn, "Horn" },
            { TouchControl.Lamps, "Lamps" },
            { TouchControl.Work, "Fare" },
            { TouchControl.Recover, "Upright" },
            { TouchControl.View, "View" },
            { TouchControl.Map, "Map" },
            { TouchControl.Menu, "Menu" },
        };

        readonly TouchControl _control;
        readonly Label _word;
        bool _down;
        Vector2 _knob;
        float _turn;
        float _solid = 0.55f;
        public TouchControl Control => _control;

        public TouchFace(TouchControl control)
        {
            _control = control;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            generateVisualContent += Draw;
            if (!Words.TryGetValue(control, out string word))
            {
                return;
            }

            _word = new Label(word) { pickingMode = PickingMode.Ignore };
            _word.style.color = Ink;
            _word.style.unityFontStyleAndWeight = FontStyle.Bold;
            Add(_word);
        }

        /// <summary>Another word for what the button does now, such as "Get out".</summary>
        public void Say(string word)
        {
            if (_word != null && _word.text != word)
            {
                _word.text = word;
            }
        }

        /// <param name="high">The height of the panel in its own points.</param>
        public void Lie(TouchPlace place, float solid, float high, float wide)
        {
            float size = place.Size * high;
            style.width = size;
            style.height = size;
            style.left = TouchLayout.FromLeft(place, wide / high) * high - size * 0.5f;
            style.top = high - place.Up * high - size * 0.5f;
            _solid = solid;
            Shade();
            if (_word != null)
            {
                _word.style.fontSize = Mathf.Max(10f, size * 0.19f);
            }

            MarkDirtyRepaint();
        }

        /// <summary>The stick where the thumb came down, in panel points from the top left.</summary>
        public void LieAt(Vector2 middle)
        {
            style.left = middle.x - resolvedStyle.width * 0.5f;
            style.top = middle.y - resolvedStyle.height * 0.5f;
        }

        public void Show(bool down, Vector2 knob, float turn)
        {
            if (_down == down && _knob == knob && Mathf.Approximately(_turn, turn))
            {
                return;
            }

            _down = down;
            _knob = knob;
            _turn = turn;
            Shade();
            MarkDirtyRepaint();
        }

        // Never from Draw: while a panel is drawn nothing on it may be changed, or it throws an exception every picture.
        void Shade()
        {
            if (_word != null)
            {
                _word.style.opacity = Mathf.Min(1f, (_down ? Mathf.Min(1f, _solid + 0.35f) : _solid) + 0.25f);
            }
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            Vector2 m = contentRect.center;
            float r = Mathf.Min(contentRect.width, contentRect.height) * 0.5f - 2f;
            if (r <= 4f)
            {
                return;
            }

            float strong = _down ? Mathf.Min(1f, _solid + 0.35f) : _solid;
            p.fillColor = new Color(Glass.r, Glass.g, Glass.b, strong * 0.55f);
            p.BeginPath();
            p.Arc(m, r, 0f, 360f);
            p.Fill();
            p.lineWidth = Mathf.Max(2f, r * 0.05f);
            Color rim = _down ? Lit : Ink;
            p.strokeColor = new Color(rim.r, rim.g, rim.b, strong);
            p.BeginPath();
            p.Arc(m, r, 0f, 360f);
            p.Stroke();
            if (_word != null)
            {
                return;
            }

            p.fillColor = p.strokeColor;
            if (_control == TouchControl.Stick)
            {
                p.fillColor = new Color(Ink.r, Ink.g, Ink.b, strong * 0.8f);
                p.BeginPath();
                p.Arc(m + new Vector2(_knob.x, -_knob.y) * r * 0.72f, r * 0.36f, 0f, 360f);
                p.Fill();
            }
            else if (_control == TouchControl.Wheel)
            {
                p.lineWidth = r * 0.13f;
                for (int i = 0; i < 3; i++)
                {
                    float a = (_turn - 90f + i * 120f + 180f) * Mathf.Deg2Rad;
                    p.BeginPath();
                    p.MoveTo(m);
                    p.LineTo(m + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * 0.94f);
                    p.Stroke();
                }
                p.BeginPath();
                p.Arc(m, r * 0.24f, 0f, 360f);
                p.Fill();
            }
            else
            {
                float s = _control == TouchControl.SteerLeft ? -1f : 1f;
                p.BeginPath();
                p.MoveTo(m + new Vector2(0.45f * s, 0f) * r);
                p.LineTo(m + new Vector2(-0.30f * s, -0.45f) * r);
                p.LineTo(m + new Vector2(-0.30f * s, 0.45f) * r);
                p.ClosePath();
                p.Fill();
            }
        }
    }
}
