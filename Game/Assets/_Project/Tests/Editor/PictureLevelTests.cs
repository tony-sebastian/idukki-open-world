using Idukki.Rules.Diagnostics;
using Idukki.Rules.Picture;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>What a graphics level draws, on a computer and on a phone, and which one Auto picks (Rules/Picture).</summary>
    public sealed class PictureLevelTests
    {
        const float Frame = 1f / 60f;
        private static readonly float[] all = new[] { 8f, 9f, 250f };

        [TestCase(false)]
        [TestCase(true)]
        public void AHigherLevelNeverDrawsLess(bool phone)
        {
            for (int i = 1; i < 5; i++)
            {
                PictureLevel low = PictureLevel.Of(i - 1, phone);
                PictureLevel high = PictureLevel.Of(i, phone);
                Assert.Greater(high.Shadows, low.Shadows);
                Assert.Greater(high.Trees, low.Trees);
                Assert.Greater(high.Detail, low.Detail);
                Assert.GreaterOrEqual(high.Grass, low.Grass);
                Assert.GreaterOrEqual(high.Mirror, low.Mirror);
                Assert.GreaterOrEqual(high.ScaleOn(1440), low.ScaleOn(1440));
                Assert.Less(high.GroundError, low.GroundError);
            }
        }

        [Test]
        public void APhoneIsAskedForLessAndNeverSmoothsOverTime()
        {
            for (int i = 0; i < 5; i++)
            {
                PictureLevel phone = PictureLevel.Of(i, true);
                PictureLevel computer = PictureLevel.Of(i, false);
                Assert.Less(phone.Shadows, computer.Shadows);
                Assert.Less(phone.Trees, computer.Trees);
                Assert.AreNotEqual(Smoothing.OverTime, phone.Edges);
                Assert.AreEqual(Smoothing.OverTime, computer.Edges);
            }
        }

        [Test]
        public void OnlyTreesCloseByAreDrawnOneByOneButAllThatThrowAShadow()
        {
            foreach (bool phone in new[] { false, true })
            {
                for (int i = 0; i < 5; i++)
                {
                    PictureLevel level = PictureLevel.Of(i, phone);
                    Assert.GreaterOrEqual(level.TreesOneByOne, level.Shadows, $"level {i}, phone {phone}: a card throws no shadow");
                    Assert.Less(
                        level.TreesOneByOne,
                        level.Trees * 0.12f,
                        $"level {i}, phone {phone}: this is what a phone cannot do for all of them"
                    );
                }
            }
        }

        [Test]
        public void TheWorldIsDrawnWithAsManyLinesAsTheLevelSaysWhateverTheScreenHas()
        {
            PictureLevel high = PictureLevel.Of(3, true);
            Assert.AreEqual(810f, high.ScaleOn(1080) * 1080f, 1f);
            Assert.AreEqual(810f, high.ScaleOn(1440) * 1440f, 1f);
            Assert.AreEqual(1f, high.ScaleOn(720), "a small screen is not drawn larger than it is");
        }

        [Test]
        public void ADeviceBeginsWhereItsChipCanKeepUp()
        {
            Assert.AreEqual(3, AutomaticLevel.BeginsAt("Adreno (TM) 730", 3000, true), "the owner's phone");
            Assert.AreEqual(2, AutomaticLevel.BeginsAt("Adreno (TM) 660", 3000, true));
            Assert.AreEqual(1, AutomaticLevel.BeginsAt("Adreno (TM) 610", 2000, true));
            Assert.AreEqual(2, AutomaticLevel.BeginsAt("Mali-G710", 3000, true));
            Assert.AreEqual(1, AutomaticLevel.BeginsAt("Mali-G52 MC2", 2000, true));
            Assert.AreEqual(1, AutomaticLevel.BeginsAt("Intel(R) UHD Graphics 620", 4000, false));
            Assert.AreEqual(2, AutomaticLevel.BeginsAt("NVIDIA GeForce RTX 3060", 12000, false));
            Assert.AreEqual(1, AutomaticLevel.BeginsAt(null, 0, true));
        }

        [Test]
        public void WhileTheWorldLoadsNothingIsJudged()
        {
            var auto = new AutomaticLevel(3, 60);
            for (int i = 0; i < 400; i++)
            {
                Assert.IsFalse(auto.Drawn(0.2f, false));
            }

            Assert.AreEqual(3, auto.Level);
        }

        [Test]
        public void OneBadMomentIsForgivenTwoAreNot()
        {
            var auto = new AutomaticLevel(3, 60);
            Run(auto, 3.2f, 0.1f);
            Run(auto, 3.2f, Frame);
            Run(auto, 3.2f, 0.1f);
            Assert.AreEqual(3, auto.Level);
            Run(auto, 3.2f, 0.1f);
            Assert.AreEqual(3, auto.Level, "first the same with fewer points");
            Assert.Less(auto.Sharpness, 1f);
            Run(auto, 14f, 0.1f);
            Assert.AreEqual(2, auto.Level, "and only then less");
            Assert.AreEqual(1f, auto.Sharpness);
        }

        [Test]
        public void ItGoesUpWhenItRunsWellButNotAgainToWhatWasTooMuch()
        {
            var auto = new AutomaticLevel(1, 60);
            Run(auto, 90f, Frame);
            Assert.AreEqual(AutomaticLevel.Highest, auto.Level);
            Assert.AreEqual(1f, auto.Sharpness);
            Run(auto, 7f, 0.1f);
            float eased = auto.Sharpness;
            Assert.Less(eased, 1f);
            Run(auto, 120f, Frame);
            Assert.AreEqual(eased, auto.Sharpness);
        }

        [Test]
        public void WhatAPartCostsIsWhatIsSavedWithoutItAndOneHitchDoesNotCount()
        {
            PictureCost part = new PictureCost(900000, 700, 20f, 14f).Less(new PictureCost(300000, 400, 12f, 9f));
            Assert.AreEqual(600000, part.Triangles);
            Assert.AreEqual(8f, part.Frame, 1e-4f);
            Assert.AreEqual(3f, new PictureCost(1, 1, 20f, 9f, 8f, 5f).Less(new PictureCost(1, 1, 20f, 9f, 5f, 4f)).Game, 1e-4f);
            StringAssert.Contains("chip is the limit", new PictureCost(1, 1, 20f, 19f).Limit);
            StringAssert.Contains("processor", new PictureCost(1, 1, 20f, 9f).Limit);
            Assert.AreEqual(9f, PictureCost.Middle(all));
            Assert.AreEqual(0f, PictureCost.Middle(System.Array.Empty<float>()));
        }

        static void Run(AutomaticLevel auto, float seconds, float frame)
        {
            for (float t = 0f; t < seconds; t += frame)
            {
                auto.Drawn(frame, true);
            }
        }
    }
}
