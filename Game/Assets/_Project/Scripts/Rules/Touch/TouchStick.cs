using System;

namespace Idukki.Rules.Touch
{
    /// <summary>
    /// The stick under the left thumb. It has no place of its own: it lies where the thumb comes down, and when the thumb goes further than
    /// the stick reaches, the stick comes along, so that turning round never needs a long way back. It only walks him: to run
    /// there is a button of its own, or the thumb is slid on up to that button. Let go up there, he runs on by himself until the stick is touched again.
    /// </summary>
    public sealed class TouchStick
    {
        /// <summary>The share of the reach within which a resting thumb moves nothing.</summary>
        public const float Rest = 0.12f;

        /// <summary>How far beyond the rim, in reaches, the thumb goes ahead for him to run, and how straight ahead it must be.</summary>
        public const float RunsFrom = 1.0f;
        public const float StraightAhead = 0.85f;

        readonly float _reach;
        float _cameDownY;
        float _middleX;
        float _middleY;
        bool _wasFarAhead;

        /// <param name="reach">How far the thumb pushes from the middle to the rim, in the same measure as the positions given.</param>
        public TouchStick(float reach)
        {
            if (reach <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(reach));
            }

            _reach = reach;
        }

        public bool Held { get; private set; }

        /// <summary>The player wants him to run: by the button, or by the thumb slid far ahead.</summary>
        public bool Sprints { get; private set; }

        /// <summary>He is to run now: that is wanted and he is to go somewhere.</summary>
        public bool Running => Sprints && (X != 0f || Y != 0f);

        /// <summary>He runs on by himself, with no thumb on the stick.</summary>
        public bool RunsOn { get; private set; }

        /// <summary>Right and forward, each from -1 to 1, together no longer than 1.</summary>
        public float X { get; private set; }
        public float Y { get; private set; }

        public float MiddleX => _middleX;
        public float MiddleY => _middleY;

        /// <summary>The button for running: once to run, once more to walk. It may be pressed before he goes.</summary>
        public void ToggleSprint()
        {
            Sprints = !Sprints;
        }

        public void Press(float x, float y)
        {
            if (RunsOn)
            {
                Sprints = false;
            }

            Held = true;
            RunsOn = false;
            _wasFarAhead = false;
            _cameDownY = y;
            _middleX = x;
            _middleY = y;
            Set(0f, 0f);
        }

        /// <summary>The thumb has gone to this place; up is more.</summary>
        public void Move(float x, float y)
        {
            if (!Held)
            {
                return;
            }

            float dx = x - _middleX;
            float dy = y - _middleY;
            float far = Length(dx, dy);
            if (far > _reach)
            {
                float over = (far - _reach) / far;
                _middleX += dx * over;
                _middleY += dy * over;
                dx -= dx * over;
                dy -= dy * over;
            }

            Set(dx / _reach, dy / _reach);
            bool farAhead = FarAhead;
            if (farAhead && !_wasFarAhead)
            {
                Sprints = true; // once: the button can still take it back
            }

            _wasFarAhead = farAhead;
        }

        bool FarAhead => _middleY - _cameDownY >= _reach * RunsFrom && Y >= StraightAhead;

        public void Release()
        {
            RunsOn = Held && Sprints && FarAhead;
            Held = false;
            Sprints = RunsOn;
            Set(0f, RunsOn ? 1f : 0f);
        }

        /// <summary>He stands, whatever the thumb had asked for.</summary>
        public void Stop()
        {
            Held = false;
            RunsOn = false;
            Sprints = false;
            Set(0f, 0f);
        }

        void Set(float x, float y)
        {
            float push = Length(x, y);
            if (push <= Rest)
            {
                X = Y = 0f;
                return;
            }

            float share = Maths.Clamp((push - Rest) / (1f - Rest), 0f, 1f) / push; // from nothing at the edge of the resting place, without a jump
            X = x * share;
            Y = y * share;
        }

        static float Length(float x, float y)
        {
            return (float)Math.Sqrt(x * x + y * y);
        }
    }
}
