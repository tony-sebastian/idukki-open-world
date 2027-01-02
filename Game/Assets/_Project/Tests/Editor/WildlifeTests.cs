using System.Collections.Generic;
using System.Linq;
using Idukki.Audio;
using NUnit.Framework;
using OpenWorld.Audio;

namespace Idukki.Tests
{
    /// <summary>
    /// The owner's rule: nature must never get on your nerves. Each test runs many hours of the schedule and checks that it stays sparse,
    /// unpredictable and free of repetition.
    /// </summary>
    public sealed class WildlifeTests
    {
        WildlifeBank _bank;

        [OneTimeSetUp]
        public void Load() => _bank = Idukki.Editor.Audio.NatureAssets.Bank();

        List<(float at, WildlifeSchedule.Call call)> Hours(float hours, uint seed)
        {
            var schedule = new WildlifeSchedule(WildlifeSpecies.All, _bank.Counts(), seed);
            var heard = new List<(float, WildlifeSchedule.Call)>();
            for (float t = 0f; t < hours * 3600f; t += 0.1f)
            {
                if (schedule.Tick(0.1f, out var call))
                {
                    heard.Add((t, call));
                }
            }

            return heard;
        }

        [Test]
        public void EverySpeciesHasARecording()
        {
            Assert.AreEqual(WildlifeSpecies.All.Length, _bank.Birds.Length);
            for (int i = 0; i < _bank.Birds.Length; i++)
            {
                Assert.AreEqual(WildlifeSpecies.All[i].Key, _bank.Birds[i].Key);
                Assert.IsNotEmpty(_bank.Birds[i].Clips, _bank.Birds[i].Key);
            }
        }

        [Test]
        public void ARecordingIsNotHeardAgainForEightMinutes()
        {
            for (uint seed = 1; seed <= 5; seed++)
            {
                foreach (var same in Hours(3f, seed).GroupBy(h => (h.call.Species, h.call.Clip)))
                {
                    float[] at = same.Select(h => h.at).ToArray();
                    for (int i = 1; i < at.Length; i++)
                    {
                        Assert.GreaterOrEqual(at[i] - at[i - 1], WildlifeSchedule.ClipRestSeconds - 1f);
                    }
                }
            }
        }

        [Test]
        public void OneBirdDoesNotGoOnAndOn()
        {
            for (uint seed = 1; seed <= 5; seed++)
            {
                var heard = Hours(3f, seed);
                foreach (var bird in heard.GroupBy(h => h.call.Species))
                {
                    foreach (var h in bird)
                    {
                        Assert.LessOrEqual(
                            bird.Count(o => o.at >= h.at && o.at < h.at + 200f),
                            3,
                            WildlifeSpecies.All[bird.Key].Name + " in 200 seconds"
                        );
                    }
                }
            }
        }

        [Test]
        public void ItIsMostlyQuietButNeverEmpty()
        {
            for (uint seed = 1; seed <= 5; seed++)
            {
                float[] at = Hours(3f, seed).Select(h => h.at).ToArray();
                float perMinute = at.Length / 180f;
                Assert.That(perMinute, Is.InRange(1f, 3.5f), "calls a minute");
                float[] gaps = at.Zip(at.Skip(1), (a, b) => b - a).ToArray();
                Assert.GreaterOrEqual(gaps.Min(), 5.9f, "one call at a time");
                Assert.LessOrEqual(gaps.Max(), 180f, "the hills are not dead");
                Assert.Greater(gaps.Count(g => g > 30f), 30, "real hushes");
                float mean = gaps.Average();
                float spread = (float)System.Math.Sqrt(gaps.Average(g => (g - mean) * (g - mean)));
                Assert.Greater(spread / mean, 0.6f, "no rhythm to learn");
            }
        }

        [Test]
        public void EveryGameStartsDifferently()
        {
            string First(uint seed) => string.Join(",", Hours(0.2f, seed).Select(h => h.call.Species));
            Assert.AreNotEqual(First(1), First(2));
            Assert.AreEqual(First(7), First(7));
        }

        [Test]
        public void CricketsComeAndGo()
        {
            var crickets = NatureSound.Crickets(new WildlifeSchedule(WildlifeSpecies.All, _bank.Counts(), 5u));
            float audible = 0f;
            float step = 0f;
            float before = 0f;
            float longest = 0f;
            float run = 0f;
            for (float t = 0f; t < 3 * 3600f; t += 0.1f)
            {
                float x = crickets.Tick(0.1f);
                if (x > 0.02f)
                {
                    audible += 0.1f;
                    run += 0.1f;
                    longest = System.Math.Max(longest, run);
                }
                else
                {
                    run = 0f;
                }

                step = System.Math.Max(step, System.Math.Abs(x - before));
                before = x;
            }
            Assert.That(audible / 10800f, Is.InRange(0.08f, 0.35f), "share of the time crickets are heard");
            Assert.Less(longest, 70f);
            Assert.Less(step, 0.02f, "they never start or stop suddenly");
        }
    }
}
