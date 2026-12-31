using System;

namespace Idukki.Rules.Touch
{
    /// <summary>
    /// The stick under the left thumb. It has no place of its own: it lies where the thumb comes down, and when the thumb goes further than
    /// the stick reaches, the stick comes along, so that turning round never needs a long way back. Pushed to its rim, he runs. Pushed far
    /// ahead and then let go, he runs on by himself until the stick is touched again, and the thumb is free.
    /// </summary>
    public sealed class TouchStick
    {
        /// <summary>The share of the reach within which a resting thumb moves nothing.</summary>
        public const float Rest = 0.12f;

        /// <summary>The share of the reach from which on he runs, and the one below which he walks again. Apart: he must not falter at the rim.</summary>
        public const float RunsFrom = 0.94f;
        public const float WalksFrom = 0.80f;

        /// <summary>How far beyond the rim, in reaches, the thumb goes ahead for him to run on by himself, and how straight ahead it must be.</summary>
        public const float RunsOnFrom = 1.4f;
        public const float StraightAhead = 0.85f;

        readonly float _reach;
        float _cameDownY;
        float _middleX;
        float _middleY;

        /// <param name="reach">How far the thumb pushes from the middle to the rim, in the same measure as the positions given.</param>
        public TouchStick(float reach)
        {
            if (reach <= 0f) throw new ArgumentOutOfRangeException(nameof(reach));
            _reach = reach;
        }

        public bool Held { get; private set; }
        public bool Running { get; private set; }

        /// <summary>He runs on by himself, with no thumb on the stick.</summary>
        public bool RunsOn { get; private set; }

        /// <summary>Right and forward, each from -1 to 1, together no longer than 1.</summary>
        public float X { get; private set; }
        public float Y { get; private set; }

        public float MiddleX => _middleX;
        public float MiddleY => _middleY;

        public void Press(float x, float y)
        {
            Held = true;
            RunsOn = false;
            _cameDownY = y;
            _middleX = x;
            _middleY = y;
            Set(0f, 0f);
        }

        /// <summary>The thumb has gone to this place; up is more.</summary>
        public void Move(float x, float y)
        {
            if (!Held) return;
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
        }

        public void Release()
        {
            bool farAhead = _middleY - _cameDownY >= _reach * RunsOnFrom;
            RunsOn = Held && farAhead && Y >= StraightAhead;
            Held = false;
            Running = false;
            Set(0f, RunsOn ? 1f : 0f);
        }

        /// <summary>He stands, whatever the thumb had asked for.</summary>
        public void Stop()
        {
            Held = false;
            RunsOn = false;
            Running = false;
            Set(0f, 0f);
        }

        void Set(float x, float y)
        {
            float push = Length(x, y);
            if (push > RunsFrom) Running = true;
            else if (push < WalksFrom) Running = false;
            if (push <= Rest)
            {
                X = Y = 0f;
                return;
            }

            float share = Maths.Clamp((push - Rest) / (1f - Rest), 0f, 1f) / push;          // from nothing at the edge of the resting place, without a jump
            X = x * share;
            Y = y * share;
        }

        static float Length(float x, float y)
        {
            return (float)Math.Sqrt(x * x + y * y);
        }
    }
}
