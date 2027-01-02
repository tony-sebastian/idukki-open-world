using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace OpenWorld.Rules.Touch
{
    /// <summary>
    /// Where a control lies: from the nearest side edge and from the bottom, and how large, all as shares of the screen's height,
    /// so that it lies under the thumb on a long phone as on a tablet.
    /// </summary>
    public readonly struct TouchPlace
    {
        /// <summary>From the left edge when it is more than nothing, from the right edge when it is less.</summary>
        public readonly float Side;
        public readonly float Up;
        public readonly float Size;

        public TouchPlace(float side, float up, float size)
        {
            Side = side;
            Up = up;
            Size = size;
        }
    }

    /// <summary>
    /// The player's own arrangement of the controls: every one can be moved, made larger or smaller, and all of them more or less see-through.
    /// Nothing can be put where a thumb does not reach it or where it is off the screen.
    /// </summary>
    public sealed class TouchLayout
    {
        public const float Smallest = 0.08f;
        public const float Largest = 0.42f;
        public const float Faintest = 0.15f;

        const float Usual = 0.85f;
        const string Version = "2"; // 1: the first arrangement, up to 2026-12-31; what was moved in it does not fit this one
        const string Between = "\u003b"; // a semicolon

        static readonly Dictionary<TouchControl, TouchPlace> First = new Dictionary<TouchControl, TouchPlace>
        {
            // The left thumb.
            { TouchControl.Stick, new TouchPlace(0.30f, 0.29f, 0.34f) },
            // Above the stick: tapped, or the thumb on the stick is slid up to it.
            { TouchControl.Sprint, new TouchPlace(0.30f, 0.60f, 0.12f) },
            { TouchControl.SteerLeft, new TouchPlace(0.16f, 0.24f, 0.21f) },
            { TouchControl.SteerRight, new TouchPlace(0.42f, 0.24f, 0.21f) },
            { TouchControl.Wheel, new TouchPlace(0.31f, 0.28f, 0.42f) },
            { TouchControl.Horn, new TouchPlace(0.12f, 0.60f, 0.12f) },
            { TouchControl.Lamps, new TouchPlace(0.28f, 0.60f, 0.12f) },
            // The right thumb: what is used most is largest and lies where the thumb rests, the others in a bow round it.
            { TouchControl.Strike, new TouchPlace(-0.29f, 0.25f, 0.21f) },
            { TouchControl.Jump, new TouchPlace(-0.12f, 0.42f, 0.15f) },
            { TouchControl.Dive, new TouchPlace(-0.12f, 0.14f, 0.13f) },
            { TouchControl.Weapon, new TouchPlace(-0.47f, 0.15f, 0.12f) },
            { TouchControl.Mundu, new TouchPlace(-0.30f, 0.47f, 0.12f) },
            { TouchControl.Gas, new TouchPlace(-0.14f, 0.28f, 0.36f) },
            { TouchControl.Brake, new TouchPlace(-0.37f, 0.21f, 0.23f) },
            { TouchControl.Handbrake, new TouchPlace(-0.37f, 0.43f, 0.12f) },
            // What is offered here and now, in words, one over the other between the thumb and the middle.
            { TouchControl.Enter, new TouchPlace(-0.74f, 0.37f, 0.115f) },
            { TouchControl.Talk, new TouchPlace(-0.74f, 0.235f, 0.115f) },
            { TouchControl.Work, new TouchPlace(-0.74f, 0.235f, 0.115f) },
            { TouchControl.Recover, new TouchPlace(-0.74f, 0.505f, 0.115f) },
            // Seldom used: along the top. The large map lies behind the small one, which is tapped.
            { TouchControl.Menu, new TouchPlace(-0.09f, 0.92f, 0.10f) },
            { TouchControl.View, new TouchPlace(-0.21f, 0.92f, 0.10f) },
            { TouchControl.Map, new TouchPlace(0.131f, 0.883f, 0.19f) },
        };

        readonly Dictionary<TouchControl, TouchPlace> _own = new Dictionary<TouchControl, TouchPlace>();

        /// <summary>How solid the controls are drawn, from hardly there to 1.</summary>
        public float Solid { get; private set; } = Usual;

        public static IEnumerable<TouchControl> All => First.Keys;

        /// <summary>How many times as wide as high a control is: an offer has room for its words, a pedal is upright.</summary>
        public static float Broad(TouchControl control)
        {
            switch (control)
            {
                case TouchControl.Enter:
                case TouchControl.Talk:
                case TouchControl.Work:
                case TouchControl.Recover:
                    return 3f;
                case TouchControl.Gas:
                    return 0.56f;
                case TouchControl.Brake:
                    return 0.8f;
                default:
                    return 1f;
            }
        }

        /// <summary>The small map stays where it is drawn; everything else can be moved.</summary>
        public static bool CanMove(TouchControl control) => control != TouchControl.Map;

        /// <summary>How far a point lies from a control: 0 at its heart, 1 on its rim. In screen heights from the left and the bottom.</summary>
        public float Off(TouchControl control, float x, float y, float wide)
        {
            TouchPlace place = Of(control);
            float up = place.Size * 0.5f;
            float across = up * Broad(control);
            float round = Math.Min(up, across);
            float dx = Math.Max(Math.Abs(x - FromLeft(place, wide)) - (across - round), 0f);
            float dy = Math.Max(Math.Abs(y - place.Up) - (up - round), 0f);
            return (float)Math.Sqrt(dx * dx + dy * dy) / round;
        }

        public TouchPlace Of(TouchControl control)
        {
            return _own.TryGetValue(control, out TouchPlace place) ? place : First[control];
        }

        /// <summary>Puts a control's middle at a place, given in screen heights from the left and from the bottom.</summary>
        /// <param name="wide">The screen's width in screen heights.</param>
        public void Move(TouchControl control, float fromLeft, float up, float wide)
        {
            float size = Of(control).Size;
            _own[control] = Within(fromLeft, up, size, Broad(control), wide);
        }

        public void Resize(TouchControl control, float size, float wide)
        {
            TouchPlace place = Of(control);
            _own[control] = Within(FromLeft(place, wide), place.Up, Maths.Clamp(size, Smallest, Largest), Broad(control), wide);
        }

        public void SeeThrough(float solid)
        {
            Solid = Maths.Clamp(solid, Faintest, 1f);
        }

        public void PutBack()
        {
            _own.Clear();
            Solid = Usual;
        }

        /// <summary>The middle of a control from the left edge, in screen heights.</summary>
        public static float FromLeft(TouchPlace place, float wide)
        {
            return place.Side >= 0f ? place.Side : wide + place.Side;
        }

        static TouchPlace Within(float fromLeft, float up, float size, float broad, float wide)
        {
            float half = size * 0.5f;
            float x = Maths.Clamp(fromLeft, half * broad, wide - half * broad);
            float y = Maths.Clamp(up, half, 1f - half);
            // It keeps to the side it lies on: on a longer screen the right thumb's buttons go with the right edge.
            return new TouchPlace(x <= wide * 0.5f ? x : x - wide, y, size);
        }

        /// <summary>The layout as a line of text to keep.</summary>
        public string Write()
        {
            var text = new StringBuilder(Version + Between + Number(Solid));
            foreach (KeyValuePair<TouchControl, TouchPlace> own in _own)
            {
                TouchPlace place = own.Value;
                text.Append(Between + (int)own.Key + ":" + Number(place.Side) + "," + Number(place.Up) + "," + Number(place.Size));
            }

            return text.ToString();
        }

        /// <summary>Reads a kept line. Whatever in it cannot be read is left as it was at first.</summary>
        public static TouchLayout Read(string text)
        {
            var layout = new TouchLayout();
            if (string.IsNullOrEmpty(text))
            {
                return layout;
            }

            string[] parts = text.Split(Between);
            if (parts.Length < 2 || parts[0] != Version)
            {
                return layout;
            }

            if (Try(parts[1], out float solid))
            {
                layout.SeeThrough(solid);
            }

            for (int i = 2; i < parts.Length; i++)
            {
                string[] pair = parts[i].Split(':');
                if (pair.Length != 2 || !int.TryParse(pair[0], out int number))
                {
                    continue;
                }

                var control = (TouchControl)number;
                string[] at = pair[1].Split(',');
                if (!First.ContainsKey(control) || at.Length != 3)
                {
                    continue;
                }

                if (!Try(at[0], out float side) || !Try(at[1], out float up) || !Try(at[2], out float size))
                {
                    continue;
                }

                if (Math.Abs(side) > 4f || up < 0f || up > 1f || size < Smallest || size > Largest)
                {
                    continue;
                }

                layout._own[control] = new TouchPlace(side, up, size);
            }

            return layout;
        }

        static string Number(float value)
        {
            return value.ToString("0.####", CultureInfo.InvariantCulture);
        }

        static bool Try(string text, out float value)
        {
            return float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
                && !float.IsNaN(value)
                && !float.IsInfinity(value);
        }
    }
}
