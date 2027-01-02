using System;
using System.Collections.Generic;

namespace OpenWorld.Rules.Touch
{
    /// <summary>One finger on the glass, in screen heights from the bottom left corner.</summary>
    public readonly struct Finger
    {
        public readonly int Id;
        public readonly float X;
        public readonly float Y;

        public Finger(int id, float x, float y)
        {
            Id = id;
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// What the fingers on the glass mean. Each finger keeps the job it came down with until it is lifted: the thumb that pushes the stick
    /// may wander over a button, and the one that looks about may cross the whole screen.
    /// </summary>
    public sealed class TouchHands
    {
        /// <summary>A button takes a finger this much beyond its rim: thumbs cover what they press.</summary>
        const float Kind = 1.18f;

        /// <summary>How far the wheel is turned for full lock, in degrees.</summary>
        const float FullLock = 110f;

        /// <summary>The phone's tilt, in degrees, for full lock, and what is taken for level.</summary>
        const float FullTilt = 28f;
        const float Level = 2.5f;

        enum Job
        {
            Look,
            Stick,
            Button,
            Wheel,
        }

        sealed class Held
        {
            public Job Job { get; set; }
            public TouchControl Control { get; set; }
            public float X { get; set; }
            public float Y { get; set; }
            public float Angle { get; set; }
            public bool Seen { get; set; }
        }

        readonly Dictionary<int, Held> _held = new Dictionary<int, Held>();
        readonly HashSet<TouchControl> _down = new HashSet<TouchControl>();
        readonly List<int> _gone = new List<int>();
        TouchStick _stick = new TouchStick(0.17f);
        float _wheel;

        public TouchStick Stick => _stick;

        /// <summary>How far the finger that looks about has gone since the last time, in screen heights.</summary>
        public float LookX { get; private set; }
        public float LookY { get; private set; }

        /// <summary>The wheel's turn in degrees, to the right more than nothing.</summary>
        public float WheelTurn => _wheel;

        public bool IsDown(TouchControl control) => _down.Contains(control);

        public void Read(IReadOnlyList<Finger> fingers, TouchLayout layout, TouchSight sight, float wide)
        {
            LookX = LookY = 0f;
            _down.Clear();
            foreach (Held held in _held.Values)
            {
                held.Seen = false;
            }

            foreach (Finger finger in fingers)
            {
                if (!_held.TryGetValue(finger.Id, out Held held))
                {
                    _held[finger.Id] = held = Begin(finger, layout, sight, wide);
                }
                else
                {
                    Go(held, finger, layout, wide);
                }

                held.Seen = true;
                if (held.Job == Job.Button && sight.Shows(held.Control))
                {
                    _down.Add(held.Control);
                }
            }

            LetGo(sight);
        }

        Held Begin(Finger finger, TouchLayout layout, TouchSight sight, float wide)
        {
            var held = new Held
            {
                Job = Job.Look,
                X = finger.X,
                Y = finger.Y,
            };
            float nearest = float.MaxValue;
            foreach (TouchControl control in TouchLayout.All)
            {
                if (control == TouchControl.Stick || !sight.Shows(control))
                {
                    continue;
                }

                float away = layout.Off(control, finger.X, finger.Y, wide);
                if (away > Kind || away >= nearest)
                {
                    continue;
                }

                nearest = away;
                held.Job = control == TouchControl.Wheel ? Job.Wheel : Job.Button;
                held.Control = control;
            }

            if (held.Job == Job.Button && held.Control == TouchControl.Sprint)
            {
                _stick.ToggleSprint();
            }

            if (held.Job == Job.Wheel)
            {
                held.Angle = AngleOf(finger, layout.Of(TouchControl.Wheel), wide);
            }
            // The left part of the screen, but for its buttons, is the stick's, wherever the thumb comes down.
            if (held.Job != Job.Look || !sight.Shows(TouchControl.Stick) || _stick.Held || finger.X > wide * 0.42f)
            {
                return held;
            }

            held.Job = Job.Stick;
            bool sprints = _stick.Sprints && !_stick.RunsOn;
            _stick = new TouchStick(layout.Of(TouchControl.Stick).Size * 0.5f);
            if (sprints)
            {
                _stick.ToggleSprint();
            }

            // On the ring the knob comes under the thumb. Beside it the thumb may come down anywhere, and pushes from there; the ring stays where it is.
            bool onTheRing = layout.Off(TouchControl.Stick, finger.X, finger.Y, wide) <= 1f;
            TouchPlace ring = layout.Of(TouchControl.Stick);
            _stick.Press(onTheRing ? TouchLayout.FromLeft(ring, wide) : finger.X, onTheRing ? ring.Up : finger.Y);
            _stick.Move(finger.X, finger.Y);
            return held;
        }

        void Go(Held held, Finger finger, TouchLayout layout, float wide)
        {
            switch (held.Job)
            {
                case Job.Button when held.Control == TouchControl.Strike: // he strikes and turns to whom he strikes with the one thumb
                case Job.Look:
                    LookX += finger.X - held.X;
                    LookY += finger.Y - held.Y;
                    break;
                case Job.Stick:
                    _stick.Move(finger.X, finger.Y);
                    break;
                case Job.Wheel:
                    float now = AngleOf(finger, layout.Of(TouchControl.Wheel), wide);
                    float turned = now - held.Angle;
                    if (turned > 180f)
                    {
                        turned -= 360f;
                    }

                    if (turned < -180f)
                    {
                        turned += 360f;
                    }

                    _wheel = Maths.Clamp(_wheel + turned, -FullLock, FullLock);
                    held.Angle = now;
                    break;
            }

            held.X = finger.X;
            held.Y = finger.Y;
        }

        void LetGo(TouchSight sight)
        {
            _gone.Clear();
            bool turning = false;
            foreach (KeyValuePair<int, Held> pair in _held)
            {
                if (!pair.Value.Seen)
                {
                    _gone.Add(pair.Key);
                }
                else
                {
                    turning |= pair.Value.Job == Job.Wheel;
                }
            }

            foreach (int id in _gone)
            {
                if (_held[id].Job == Job.Stick)
                {
                    _stick.Release();
                }

                _held.Remove(id);
            }

            if (!sight.Shows(TouchControl.Stick))
            {
                _stick.Stop();
            }

            if (!turning)
            {
                _wheel = 0f; // let go of, it turns back; how fast the front wheels follow is the vehicle's affair
            }
        }

        /// <summary>The steering from -1 to 1, from whichever way of steering he has chosen.</summary>
        /// <param name="tilt">The phone's tilt to the right in degrees.</param>
        public float Steer(Steering steering, float tilt)
        {
            switch (steering)
            {
                case Steering.Wheel:
                    return _wheel / FullLock;
                case Steering.Tilt:
                    float beyond = Math.Abs(tilt) - Level;
                    if (beyond <= 0f)
                    {
                        return 0f;
                    }

                    return Math.Sign(tilt) * Maths.Clamp(beyond / (FullTilt - Level), 0f, 1f);
                default:
                    return (IsDown(TouchControl.SteerRight) ? 1f : 0f) - (IsDown(TouchControl.SteerLeft) ? 1f : 0f);
            }
        }

        // Clockwise from the top.
        static float AngleOf(Finger finger, TouchPlace wheel, float wide)
        {
            return (float)(Math.Atan2(finger.X - TouchLayout.FromLeft(wheel, wide), finger.Y - wheel.Up) * 180.0 / Math.PI);
        }
    }
}
