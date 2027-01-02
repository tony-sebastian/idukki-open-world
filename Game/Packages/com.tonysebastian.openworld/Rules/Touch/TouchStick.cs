using System;

namespace OpenWorld.Rules.Touch
{
    /// <summary>
    /// The stick under the left thumb. Its ring never moves: only the knob does, as far as the rim, however far the thumb goes (the owner, 2027-01-01; before,
    /// the ring came along with the thumb). It only walks him: to run there is a button of its own, or the thumb is slid on up to that button. Let go up there,
    /// he runs on by himself until the stick is touched again.
    /// </summary>
    public sealed class TouchStick
    {
        /// <summary>The share of the reach within which a resting thumb moves nothing.</summary>
        public const float Rest = 0.12f;

        /// <summary>How far beyond the rim, in reaches, the thumb goes ahead for him to run, and how straight ahead it must be.</summary>
        public const float RunsFrom = 0.75f;
        public const float StraightAhead = 0.85f;

        readonly float _reach;
        float _middleX;
        float _middleY;
        bool _farAhead;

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

        /// <summary>The button for running: once to run, once more to walk. It may be pressed before he goes.</summary>
        public void ToggleSprint()
        {
            Sprints = !Sprints;
        }

        /// <summary>The thumb has come down. What it does from here on is measured from this middle.</summary>
        public void Press(float middleX, float middleY)
        {
            if (RunsOn)
            {
                Sprints = false;
            }

            Held = true;
            RunsOn = false;
            _farAhead = false;
            _middleX = middleX;
            _middleY = middleY;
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
            float kept = far > _reach ? 1f / far : 1f / _reach;
            Set(dx * kept, dy * kept);
            bool farAhead = dy >= _reach * (1f + RunsFrom) && dy >= far * StraightAhead;
            if (farAhead && !_farAhead)
            {
                Sprints = true; // once: the button can still take it back
            }

            _farAhead = farAhead;
        }

        public void Release()
        {
            RunsOn = Held && Sprints && _farAhead;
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
