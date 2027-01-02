using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace OpenWorld.Rules.Touch
{
    /// <summary>
    /// What he knows by now. A button says its word under its sign until it has been used a few times, and the stick and the looking thumb are
    /// explained until they have been used; after that the signs are enough and the screen is quiet.
    /// </summary>
    public sealed class TouchLearned
    {
        /// <summary>So many times pressed, a button is known.</summary>
        public const int Times = 3;

        /// <summary>So far walked with the stick held, in seconds, and so far looked about, in screen heights.</summary>
        const float Walked = 2.5f;
        const float LookedAbout = 2f;

        readonly Dictionary<TouchControl, int> _pressed = new Dictionary<TouchControl, int>();
        readonly HashSet<TouchControl> _down = new HashSet<TouchControl>();
        float _walked;
        float _looked;

        public bool KnowsTheStick => _walked >= Walked;

        public bool KnowsLooking => _looked >= LookedAbout;

        public bool Knows(TouchControl control) => _pressed.TryGetValue(control, out int times) && times >= Times;

        /// <summary>One picture's worth of using. True when something new is known, so that it can be kept.</summary>
        public bool Use(TouchHands hands, float seconds)
        {
            bool stick = KnowsTheStick;
            bool looking = KnowsLooking;
            _walked += hands.Stick.Held && (hands.Stick.X != 0f || hands.Stick.Y != 0f) ? seconds : 0f;
            _looked += Math.Abs(hands.LookX) + Math.Abs(hands.LookY);
            bool news = stick != KnowsTheStick || looking != KnowsLooking;
            foreach (TouchControl control in TouchLayout.All)
            {
                if (!hands.IsDown(control))
                {
                    _down.Remove(control);
                }
                else if (_down.Add(control) && !Knows(control))
                {
                    _pressed.TryGetValue(control, out int times);
                    _pressed[control] = times + 1;
                    news |= Knows(control);
                }
            }

            return news;
        }

        /// <summary>What is known as a line of text to keep: the numbers of the controls, and -1 and -2 for the stick and for looking about.</summary>
        public string Write()
        {
            IEnumerable<int> known = _pressed.Keys.Where(Knows).Select(c => (int)c);
            known = known
                .Concat(KnowsTheStick ? new[] { -1 } : Array.Empty<int>())
                .Concat(KnowsLooking ? new[] { -2 } : Array.Empty<int>());
            return string.Join(",", known.Select(n => n.ToString(CultureInfo.InvariantCulture)));
        }

        public static TouchLearned Read(string text)
        {
            var learned = new TouchLearned();
            foreach (string part in (text ?? "").Split(','))
            {
                if (!int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                {
                    continue;
                }

                if (number >= 0)
                {
                    learned._pressed[(TouchControl)number] = Times;
                }

                learned._walked = number == -1 ? Walked : learned._walked;
                learned._looked = number == -2 ? LookedAbout : learned._looked;
            }

            return learned;
        }
    }
}
