using System;

namespace OpenWorld.Rules.Combat
{
    /// <summary>
    /// The strokes of the urumi. A press of the button is a stroke, and each follows on the last if it comes in time: across, back
    /// across, and a leaping full turn that takes heads. Held down, the blade is kept going in a figure of eight, the whirl.
    /// </summary>
    public sealed class Strokes
    {
        /// <summary><see cref="Now"/> when the blade hangs from his hand.</summary>
        public const int None = -1;

        /// <summary>The leaping turn: it takes heads.</summary>
        public const int Leap = 2;

        /// <summary>The figure of eight, for as long as the button is held.</summary>
        public const int Whirl = 3;

        const float IntoIt = 0.10f;
        const float BackFromIt = 0.45f;
        const int InAChain = 3;
        const float ChainsWithin = 0.45f;
        const float HeldAfter = 0.26f;
        const float KeptFromShare = 0.25f;

        readonly float[] _lasts;
        float _since = 9f;
        float _held;
        int _next;
        bool _again;

        /// <param name="lasts">How many seconds each stroke of the chain takes.</param>
        public Strokes(float[] lasts)
        {
            _lasts = lasts;
        }

        /// <summary>The stroke being made: 0 to 2, <see cref="Whirl"/>, or <see cref="None"/>.</summary>
        public int Now { get; private set; } = None;

        /// <summary>Seconds since it began.</summary>
        public float Time { get; private set; }

        /// <summary>How far the hand has gone from his side into the stroke, 0 to 1: quick into it, slower back.</summary>
        public static float HandGoes(float much, bool strikes, float seconds)
        {
            return strikes ? Maths.Towards(much, 1f, seconds / IntoIt) : Maths.Towards(much, 0f, seconds / BackFromIt);
        }

        /// <summary>He lets the blade hang: it is put away, or his hands are needed.</summary>
        public void Stop()
        {
            Now = None;
            _next = 0;
        }

        /// <summary>A step. True when a stroke begins in it.</summary>
        /// <param name="asked">The button was pressed just now.</param>
        /// <param name="down">The button is held.</param>
        public bool Step(bool asked, bool down, float seconds)
        {
            _held = down ? _held + seconds : 0f;
            _since += seconds;
            if (Now == None)
            {
                return FromRest(asked, seconds);
            }

            Time += seconds;
            if (Now == Whirl)
            {
                if (!down)
                {
                    Stop();
                }

                return false;
            }

            float lasts = _lasts[Now];
            if (asked && Time > lasts * KeptFromShare)
            {
                _again = true;
            }

            if (Time < lasts)
            {
                return false;
            }

            Now = None;
            _since = 0f;
            if (_again)
            {
                return Begin(_next);
            }

            return _held > HeldAfter && Begin(Whirl);
        }

        // Held and nothing begun: the press itself was missed.
        bool FromRest(bool asked, float seconds)
        {
            if (_since > ChainsWithin)
            {
                _next = 0;
            }

            if (!asked && _held <= HeldAfter)
            {
                return false;
            }

            Begin(_next);
            Time = seconds;
            return true;
        }

        bool Begin(int which)
        {
            Now = which;
            _next = which == Whirl ? 0 : (which + 1) % InAChain;
            Time = 0f;
            _again = false;
            return true;
        }
    }

    /// <summary>Whom the blade cuts, and when.</summary>
    public static class Edge
    {
        const float WhirlsBackAfter = 0.5f;

        /// <summary>
        /// Whether the blade may cut somebody now. Never a child, whatever happens; nobody through a wall; and one stroke cuts a man
        /// once, the whirl again when it comes round (<paramref name="cutBefore"/>: seconds since it cut him, or nothing).
        /// </summary>
        public static bool MayCut(int stroke, bool child, float? cutBefore, bool behindAWall)
        {
            if (child || stroke == Strokes.None || behindAWall)
            {
                return false;
            }

            return cutBefore == null || (stroke == Strokes.Whirl && cutBefore >= WhirlsBackAfter);
        }

        /// <summary>The leaping stroke goes on through an arm or a shoulder and can still take the head; no other does.</summary>
        public static bool GoesOnToTheHead(int stroke, bool child, bool cutBefore, bool headMet)
        {
            return stroke == Strokes.Leap && !child && cutBefore && !headMet;
        }
    }

    /// <summary>
    /// From some starts the whirling blade would wind itself round him and stay there. A trained hand feels it and brings the steel
    /// clear: the closer its end is to him the more he throws it outwards, and his own body lets it by until it is open again.
    /// </summary>
    public sealed class Unwinding
    {
        const float WoundBelow = 1.25f;
        const float ClearFrom = 1.46f;
        const float Ease = 0.45f;
        const float LetsByAfter = 0.10f;
        const float Longest = 0.35f;
        const float FeltAfter = 0.25f;

        float _wound;

        /// <summary>His own body does not stop the blade now.</summary>
        public bool LetsBy => _wound >= LetsByAfter;

        /// <summary>How hard he throws it outwards, 0 to 1.</summary>
        public float Throws { get; private set; }

        /// <param name="tip">How far the end of the blade is from his hand, in metres.</param>
        public void Step(bool whirls, float time, float tip, float seconds)
        {
            bool winds = whirls && tip < WoundBelow;
            _wound = winds ? Math.Min(Longest, _wound + seconds) : Math.Max(0f, _wound - seconds * 0.5f);
            Throws = whirls && time > FeltAfter ? Maths.Clamp((ClearFrom - tip) / Ease, 0f, 1f) : 0f;
        }
    }
}
