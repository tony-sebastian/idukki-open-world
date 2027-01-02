using System;

namespace OpenWorld.Rules.Diagnostics
{
    /// <summary>What the frames of a stretch of time came to.</summary>
    public readonly struct FrameSummary
    {
        public FrameSummary(int frames, float seconds, float worst, int slow)
        {
            Frames = frames;
            Seconds = seconds;
            WorstMilliseconds = worst * 1000f;
            Slow = slow;
        }

        /// <summary>How many frames were drawn.</summary>
        public int Frames { get; }

        /// <summary>How long the stretch was, in seconds.</summary>
        public float Seconds { get; }

        /// <summary>The longest single frame, in milliseconds: a hitch shows here and not in the average.</summary>
        public float WorstMilliseconds { get; }

        /// <summary>How many frames took longer than <see cref="FrameTally.SlowFrame"/>.</summary>
        public int Slow { get; }

        /// <summary>Frames a second over the stretch.</summary>
        public float PerSecond => Seconds > 0f ? Frames / Seconds : 0f;

        /// <summary>The average frame, in milliseconds.</summary>
        public float AverageMilliseconds => Frames > 0 ? Seconds * 1000f / Frames : 0f;
    }

    /// <summary>
    /// Counts frames between two lines of the log's pulse: how many, how long the worst one took and how many were slow.
    /// It is given each frame's length and reads no clock of its own.
    /// </summary>
    public sealed class FrameTally
    {
        /// <summary>A frame longer than this, in seconds, is felt as a hitch (under 20 frames a second).</summary>
        public const float SlowFrame = 0.05f;

        float _seconds;
        float _worst;
        int _frames;
        int _slow;

        /// <summary>One frame that took this long, in seconds.</summary>
        public void Add(float seconds)
        {
            float took = MathF.Max(0f, seconds);
            _seconds += took;
            _frames++;
            _worst = MathF.Max(_worst, took);
            if (took > SlowFrame)
            {
                _slow++;
            }
        }

        /// <summary>True once the frames counted cover this many seconds.</summary>
        public bool Covers(float seconds)
        {
            return _seconds >= seconds;
        }

        /// <summary>What the frames since the last call came to; the count starts again.</summary>
        public FrameSummary Take()
        {
            var summary = new FrameSummary(_frames, _seconds, _worst, _slow);
            _seconds = 0f;
            _worst = 0f;
            _frames = 0;
            _slow = 0;
            return summary;
        }
    }
}
