using System;
using NUnit.Framework;
using OpenWorld.Rules.Picture;
using OpenWorld.Rules.Water;

namespace OpenWorld.Tests
{
    /// <summary>The rings that run over the water (Rules/Water/RingField), worked out here as the graphics card does it.</summary>
    public sealed class RingFieldTests
    {
        const int Half = 40; // a pond of 81 squares a side, stirred in the middle
        const int All = 2 * Half + 1;

        static float[,] After(int steps, bool always = false)
        {
            var now = new float[All, All];
            var before = new float[All, All];
            for (int x = -4; x <= 4; x++)
            {
                for (int y = -4; y <= 4; y++)
                {
                    now[Half + x, Half + y] = before[Half + x, Half + y] = -0.05f * MathF.Exp(-(x * x + y * y) / 3f);
                }
            }

            for (int s = 0; s < steps; s++)
            {
                var next = new float[All, All];
                for (int x = 1; x < All - 1; x++)
                {
                    for (int y = 1; y < All - 1; y++)
                    {
                        float around = now[x - 1, y] + now[x + 1, y] + now[x, y - 1] + now[x, y + 1];
                        next[x, y] = RingField.Next(now[x, y], before[x, y], around);
                    }
                }

                (before, now) = (now, next);
                if (always)
                {
                    Press(now);
                }
            }

            return now;
        }

        static void Press(float[,] water)
        {
            for (int x = -12; x <= 12; x++)
            {
                for (int y = -12; y <= 12; y++)
                {
                    ref float h = ref water[Half + x, Half + y];
                    h = RingField.Pressed(h, MathF.Sqrt(x * x + y * y) * RingField.Square / RingField.Breadth(0.1f), RingField.Depth(0.1f));
                }
            }
        }

        // The square, counted from the middle, where the crest stands.
        static int Crest(float[,] water)
        {
            int best = 0;
            for (int x = 1; x < Half; x++)
            {
                best = MathF.Abs(water[Half + x, Half]) > MathF.Abs(water[Half + best, Half]) ? x : best;
            }

            return best;
        }

        [Test]
        public void ARingRunsOutwardsAsFastAsItShould()
        {
            int early = Crest(After(40));
            int late = Crest(After(80));
            float metres = (late - early) * RingField.Square; // in one second
            Assert.That(metres, Is.InRange(0.9f, 1.6f));
        }

        [Test]
        public void ARingIsTheSameOnEverySide()
        {
            float[,] water = After(60);
            Assert.AreEqual(water[Half + 20, Half], water[Half - 20, Half], 1e-6f);
            Assert.AreEqual(water[Half + 20, Half], water[Half, Half + 20], 1e-6f);
        }

        [Test]
        public void TheWaterComesToRestAndNeverBlowsUp()
        {
            Assert.Less(RingField.Pull, 0.5f);
            float highest = 0f;
            foreach (float h in After(280))
            {
                highest = MathF.Max(highest, MathF.Abs(h));
            }

            Assert.Less(highest, 0.001f, "seven seconds on, when it is put to sleep");
        }

        [Test]
        public void AManTreadingWaterDigsNoPit()
        {
            float deepest = 0f;
            foreach (float h in After(400, true))
            {
                deepest = MathF.Max(deepest, MathF.Abs(h));
            }

            Assert.Less(deepest, 1.5f * RingField.Depth(0.1f), "ten seconds on one spot");
        }

        [Test]
        public void ASlowPictureDoesNotOweStepsForEver()
        {
            float owed = 0f;
            Assert.AreEqual(3, RingField.StepsDue(ref owed, 2f));
            Assert.LessOrEqual(RingField.StepsDue(ref owed, 0f), 1);
            owed = 0f;
            int made = 0;
            for (int i = 0; i < 60; i++)
            {
                made += RingField.StepsDue(ref owed, 1f / 60f);
            }

            Assert.That(made, Is.InRange(39, 41), "sixty pictures a second, forty steps");
        }

        [Test]
        public void TheNetFollowsHimByWholeSquares()
        {
            Assert.AreEqual(0, RingField.MovesBy(1f));
            Assert.AreEqual(50, RingField.MovesBy(50 * RingField.Square));
            Assert.AreEqual(-50, RingField.MovesBy(-50 * RingField.Square));
        }

        [Test]
        public void HeStirsItInTheWaterAndNotBesideOrDeepUnderIt()
        {
            Assert.IsFalse(RingField.IsStirredBy(0f, 2f), "on dry land");
            Assert.IsTrue(RingField.IsStirredBy(0.3f, 1f), "wading");
            Assert.IsTrue(RingField.IsStirredBy(1.5f, 1f), "swimming");
            Assert.IsFalse(RingField.IsStirredBy(4f, 1f), "diving");
            Assert.IsFalse(RingField.IsStirredBy(0.3f, 0f), "he stands still");
        }

        [Test]
        public void TheTwoLowestLevelsGoWithout()
        {
            foreach (bool phone in new[] { false, true })
            {
                for (int level = 0; level < 5; level++)
                {
                    Assert.AreEqual(level >= 2, PictureLevel.Of(level, phone).Rings, $"level {level}, phone {phone}");
                }
            }
        }
    }
}
