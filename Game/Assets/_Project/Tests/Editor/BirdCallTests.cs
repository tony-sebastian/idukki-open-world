using System.Collections.Generic;
using System.Linq;
using Idukki.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>
    /// The bird calls are arithmetic, so what can be measured is measured: each one is sound of a sensible length and level, its pitch
    /// is where the recipe says, and no two performances are alike. Whether a koel sounds like a koel needs ears, not a test.
    /// </summary>
    public sealed class BirdCallTests
    {
        const int Rate = 32000;

        // Pitch by counting zero crossings over the loud parts: good enough to tell 800 Hz from 3 kHz.
        static float MeasuredHz(float[] samples)
        {
            float peak = samples.Max(s => Mathf.Abs(s)), loudness = 0f; int crossings = 0, counted = 0;
            for (int i = 1; i < samples.Length; i++)
            {
                loudness = Mathf.Max(Mathf.Abs(samples[i]), loudness * 0.995f);          // how loud it is hereabouts, not at this instant: a wave is small every time it crosses zero
                if (loudness < peak * 0.12f) continue;
                counted++; if ((samples[i - 1] < 0f) != (samples[i] < 0f)) crossings++;
            }
            return counted == 0 ? 0f : crossings * 0.5f * Rate / counted;
        }

        [Test] public void ThereAreManyKindsOfBirdAndEachIsDescribed()
        {
            Assert.GreaterOrEqual(BirdCalls.All.Length, 20, "many kinds of bird"); Assert.LessOrEqual(BirdCalls.All.Length, 50);
            Assert.AreEqual(BirdCalls.All.Length, BirdCalls.All.Select(b => b.Bird).Distinct().Count(), "every bird once");
            foreach (BirdCall call in BirdCalls.All)
            {
                Assert.IsNotEmpty(call.Sounds, call.Bird + ": the call in words"); Assert.IsNotEmpty(call.Phrase, call.Bird); Assert.Greater(call.Commonness, 0f, call.Bird);
                Assert.That(call.ReachMetres, Is.InRange(40f, 500f), call.Bird + ": how far it carries"); Assert.GreaterOrEqual(call.RepeatsMax, call.RepeatsMin, call.Bird);
            }
        }

        [Test] public void EveryCallIsSoundOfASensibleLengthAndLevel()
        {
            foreach (BirdCall call in BirdCalls.All)
            {
                float[] samples = BirdCalls.Render(call, Rate, 3u); float seconds = samples.Length / (float)Rate, peak = samples.Max(s => Mathf.Abs(s)); double mean = samples.Average(s => (double)s);
                Assert.IsTrue(samples.All(s => !float.IsNaN(s) && !float.IsInfinity(s)), call.Bird + ": every sample is a number");
                Assert.That(seconds, Is.InRange(0.3f, 14f), call.Bird + ": length in seconds"); Assert.That(peak, Is.InRange(0.15f, 0.82f), call.Bird + ": never clipped, never silent");
                Assert.AreEqual(0.8f * call.Loudness, peak, 0.01f, call.Bird + ": as loud as the recipe says"); Assert.Less(System.Math.Abs(mean), 0.01, call.Bird + ": no constant offset");
                Assert.Less(Mathf.Abs(samples[0]) + Mathf.Abs(samples[^1]), 0.02f, call.Bird + ": starts and ends in silence, so it does not click");
            }
        }

        [Test] public void EachCallIsPitchedWhereItsRecipeSays()
        {
            foreach (BirdCall call in BirdCalls.All)
            {
                if (call.Phrase.Any(n => n.Harsh > 0.3f || n.Overtones > 0.6f)) continue;        // a rasp or a reedy note has no single pitch to count
                (float low, float high) = call.PitchRange(); float hz = MeasuredHz(BirdCalls.Render(call, Rate, 3u));
                float climb = Mathf.Pow(1f + Mathf.Abs(call.Climb), call.RepeatsMax);
                Assert.That(hz, Is.InRange(low * 0.8f / climb, high * 1.25f * climb), $"{call.Bird}: measured {hz:0} Hz, recipe {low:0} to {high:0} Hz");
            }
        }

        [Test] public void NoTwoPerformancesAreTheSameAndTheSameSeedRepeatsExactly()
        {
            BirdCall koel = BirdCalls.All.First(b => b.Bird == "Asian koel");
            float[] a = BirdCalls.Render(koel, Rate, 1u), again = BirdCalls.Render(koel, Rate, 1u), b = BirdCalls.Render(koel, Rate, 2u);
            CollectionAssert.AreEqual(a, again, "the same seed gives the same performance"); CollectionAssert.AreNotEqual(a, b, "another seed gives another");
        }

        [Test] public void TheKoelClimbsAndTheCoucalSinks()
        {
            float FirstAndLast(string bird, out float last)
            {
                BirdCall call = BirdCalls.All.First(b => b.Bird == bird); float[] s = BirdCalls.Render(call, Rate, 9u); int third = s.Length / 3;
                last = MeasuredHz(s.Skip(2 * third).ToArray()); return MeasuredHz(s.Take(third).ToArray());
            }
            float koelStart = FirstAndLast("Asian koel", out float koelEnd); Assert.Greater(koelEnd, koelStart * 1.05f, "the koel's call rises");
            float coucalStart = FirstAndLast("Greater coucal", out float coucalEnd); Assert.Less(coucalEnd, coucalStart * 0.97f, "the coucal's call falls");
        }
    }
}
