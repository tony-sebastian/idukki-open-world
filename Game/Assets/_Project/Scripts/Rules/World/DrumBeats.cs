using System;
using OpenWorld.Rules.World;

namespace Idukki.Rules.World
{
    /// <summary>
    /// The beats of a recording that plays round and round, found beforehand: every stroke of a drummer lands on one. A hand takes
    /// every so-many-th beat, and only those struck hard enough.
    /// </summary>
    public static class DrumBeats
    {
        /// <summary>Fewer beats than this is no music to drum to.</summary>
        public const int Fewest = 8;

        const int LooksNoFurtherThan = 24;

        /// <summary>
        /// For a hand that takes every n-th beat, counted from the given one: how long since its last stroke, how long to its next,
        /// and how hard that one is. The recording is so many seconds long and is at the given second now.
        /// </summary>
        public static Stroke Around(float[] beats, float[] strength, float length, float now, int every, int from, float least)
        {
            int at = Array.BinarySearch(beats, now);
            if (at < 0)
            {
                at = ~at;
            }

            int next = at;
            int last = at - 1;
            for (int looked = 0; looked < LooksNoFurtherThan && !IsHis(next, beats.Length, strength, every, from, least); looked++)
            {
                next++;
            }

            for (int looked = 0; looked < LooksNoFurtherThan && !IsHis(last, beats.Length, strength, every, from, least); looked++)
            {
                last--;
            }

            float since = now - When(last, beats, length);
            float until = When(next, beats, length) - now;
            return new Stroke(since, until, strength[Wrapped(next, beats.Length)]);
        }

        static bool IsHis(int beat, int count, float[] strength, int every, int from, float least)
        {
            int which = Wrapped(beat, count);
            return which % every == from && strength[which] >= least;
        }

        // A beat before the first or after the last is one of the round before or the round after.
        static float When(int beat, float[] beats, float length)
        {
            int count = beats.Length;
            float rounds = MathF.Floor(beat / (float)count);
            return beats[Wrapped(beat, count)] + length * rounds;
        }

        static int Wrapped(int beat, int count)
        {
            return (beat % count + count) % count;
        }
    }
}
