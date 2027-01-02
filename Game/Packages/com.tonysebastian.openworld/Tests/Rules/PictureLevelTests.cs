using NUnit.Framework;
using OpenWorld.Rules.Diagnostics;
using OpenWorld.Rules.Picture;

namespace OpenWorld.Tests
{
    /// <summary>What a graphics level draws, on a computer and on a phone, and which one Auto picks (Rules/Picture).</summary>
    public sealed class PictureLevelTests
    {
        const float Frame = 1f / 60f;
        const float Slow = 1f / 31f; // close to thirty, but not below
        private static readonly float[] all = new[] { 8f, 9f, 250f };

        [TestCase(false)]
        [TestCase(true)]
        public void AHigherLevelNeverDrawsLess(bool phone)
        {
            for (int i = 1; i < PictureLevel.Count(phone); i++)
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

        // P-0112: the owner's laptop, Intel UHD, took twice the time it had for a picture.
        [Test]
        public void TheLowestLevelIsForAChipInsideTheProcessor()
        {
            PictureLevel least = PictureLevel.Of(0, false);
            Assert.LessOrEqual(least.ScaleOn(1080), 0.5f);
            Assert.LessOrEqual(least.Shadows, 20f);
            Assert.LessOrEqual(least.ShadowPoints, 1024);
            Assert.LessOrEqual(least.TreesOneByOne, 60f);
            Assert.AreEqual(0, least.Glow);
            Assert.Zero(least.Grass);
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

        // The owner, 2027-01-01: a 5090 showed the same picture as a 3070, only faster.
        [Test]
        public void AStrongCardGetsMoreThanUltraAndAutoFindsItThere()
        {
            Assert.AreEqual(6, PictureLevel.Count(false));
            Assert.AreEqual(5, PictureLevel.Count(true));
            PictureLevel most = PictureLevel.Of(5, false);
            Assert.Greater(most.ScaleOn(1080), 1.3f, "finer than the screen");
            Assert.AreEqual(1f, most.ScaleOn(2160), "a 4K screen is fine enough");
            Assert.AreEqual(5, AutomaticLevel.GoesTo("NVIDIA GeForce RTX 5090", 32000, false));
            Assert.AreEqual(4, AutomaticLevel.GoesTo("NVIDIA GeForce RTX 3070", 8000, false));
            Assert.AreEqual(3, AutomaticLevel.GoesTo("NVIDIA GeForce GTX 1050 Ti", 4000, false));
            Assert.AreEqual(3, AutomaticLevel.GoesTo("Adreno (TM) 730", 11578, true));
            var auto = new AutomaticLevel(2, 120, 5);
            Run(auto, 90f, 1f / 118f);
            Assert.AreEqual(5, auto.Level);
        }

        [Test]
        public void TheWorldIsDrawnWithAsManyLinesAsTheLevelSaysWhateverTheScreenHas()
        {
            PictureLevel high = PictureLevel.Of(3, true);
            Assert.AreEqual(810f, high.ScaleOn(1080) * 1080f, 1f);
            Assert.AreEqual(810f, high.ScaleOn(1440) * 1440f, 1f);
            Assert.AreEqual(1f, high.ScaleOn(720), "a small screen is not drawn larger than it is");
        }

        // P-0113: a MacBook Air of 2880 x 1800 points drew every one of them from Medium up.
        [Test]
        public void AVeryFineScreenIsNotPaidForInFull()
        {
            Assert.AreEqual(1080f, PictureLevel.Of(2, false).ScaleOn(1800) * 1800f, 1f);
            Assert.AreEqual(1260f, PictureLevel.Of(3, false).ScaleOn(1800) * 1800f, 1f);
            for (int level = 2; level < 5; level++)
            {
                Assert.AreEqual(1f, PictureLevel.Of(level, false).ScaleOn(1080), "on a full HD screen nothing is taken away");
            }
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
            Run(auto, 3.01f, Slow);
            Run(auto, 3.01f, Frame);
            Run(auto, 3.01f, Slow);
            Assert.AreEqual(3, auto.Level);
            Run(auto, 3.01f, Slow);
            Assert.AreEqual(3, auto.Level, "first the same with fewer points");
            Assert.Less(auto.Sharpness, 1f);
            Run(auto, 14f, Slow);
            Assert.AreEqual(
                3,
                auto.Level,
                "thirty are held: there is no less to see (on the owner's phone Auto had gone to the lowest level for nothing)"
            );
            Assert.AreEqual(0.72f, auto.Sharpness);
        }

        /// <summary>P-0149: on his Mac, at 36 pictures a second, one picture that hung for 0.67 s sent Auto from Medium to Low.</summary>
        [Test]
        public void OnePictureThatHungSaysNothingAboutTheDevice()
        {
            var auto = new AutomaticLevel(2, 120);
            for (int i = 0; i < 6; i++)
            {
                Run(auto, 1.4f, 1f / 36f);
                auto.Drawn(0.7f, true);
            }

            Assert.AreEqual(2, auto.Level);
            Assert.AreEqual(1f, auto.Sharpness);
            Run(auto, 12f, 0.25f);
            Assert.Less(auto.Level, 2, "but where they all take so long it goes down");
        }

        [Test]
        public void AutoGoesOverToAnotherLevelLittleByLittle()
        {
            PictureLevel medium = PictureLevel.Of(2, false);
            PictureLevel low = PictureLevel.Of(1, false);
            var ease = new LevelEase();
            ease.Set(medium, 1f);
            Assert.IsFalse(ease.Goes);
            ease.GoTo(low, 0.85f);
            float shadows = medium.Shadows;
            float sharp = 1f;
            float took = 0f;
            while (ease.Goes)
            {
                took += 0.02f;
                ease.Step(0.02f);
                Assert.LessOrEqual(ease.Now.Shadows, shadows);
                Assert.Less(shadows - ease.Now.Shadows, 4f, "no jump of the shadows");
                Assert.Less(sharp - ease.Sharpness, 0.051f);
                shadows = ease.Now.Shadows;
                sharp = ease.Sharpness;
                Assert.Less(took, 10f);
            }

            Assert.AreSame(low, ease.Now);
            Assert.AreEqual(0.85f, ease.Sharpness, 1e-4f);
            Assert.AreEqual(LevelEase.Takes, took, 0.5f);

            ease.GoTo(medium, 1f);
            for (int i = 0; i < 20; i++)
            {
                ease.Step(0.1f);
            }

            ease.GoTo(low, 1f);
            float turned = ease.Now.Shadows;
            ease.Step(0.3f);
            Assert.AreEqual(turned, ease.Now.Shadows, 4f, "turned round half way it goes on from where it is");
        }

        /// <summary>The owner, 2027-01-01: "at least 30". A step at a time took a minute from High to what a slow phone can do.</summary>
        [Test]
        public void BelowThirtyItGoesDownAWholeLevelAtATime()
        {
            var auto = new AutomaticLevel(3, 60);
            Run(auto, 6.5f, 0.05f);
            Assert.AreEqual(2, auto.Level);
            Assert.AreEqual(1f, auto.Sharpness);
            Run(auto, 13f, 0.05f);
            Assert.AreEqual(0, auto.Level);
            Run(auto, 30f, 0.05f);
            Assert.Less(auto.Sharpness, 0.8f, "at the bottom only fewer points are left");
        }

        [Test]
        public void WhatHoldsThirtyPicturesASecond()
        {
            Assert.IsTrue(new PictureCost(1, 1, 33.4f, 9f).Holds(AutomaticLevel.AtLeast));
            Assert.IsFalse(new PictureCost(1, 1, 49.7f, 9f).Holds(AutomaticLevel.AtLeast));
            Assert.IsFalse(new PictureCost(1, 1, 0f, 0f).Holds(AutomaticLevel.AtLeast), "nothing was measured");
            (string, PictureCost)[] levels =
            {
                ("Low", new PictureCost(1, 1, 25f, 9f)),
                ("High", new PictureCost(1, 1, 33.1f, 9f)),
                ("Ultra", new PictureCost(1, 1, 50f, 9f)),
            };
            Assert.AreEqual("High", PictureCost.Best(levels, AutomaticLevel.AtLeast));
            Assert.AreEqual("none", PictureCost.Best(levels, 60f));
            StringAssert.Contains("does NOT hold 30", levels[2].Item2.Against(30f));
        }

        [Test]
        public void ItGoesUpWhenItRunsWellButNotAgainToWhatWasTooMuch()
        {
            var auto = new AutomaticLevel(1, 60);
            Run(auto, 90f, Frame);
            Assert.AreEqual(AutomaticLevel.Highest, auto.Level);
            Assert.AreEqual(1f, auto.Sharpness);
            Run(auto, 7f, Slow);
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

        /// <summary>From one step of shadows to more, every surface needs another program: the owner's phone stood still for two seconds (P-0132).</summary>
        [Test]
        public void NoChangeOfLevelHasAllSurfacesBuiltAnew()
        {
            foreach (bool phone in new[] { true, false })
            {
                for (int level = 0; PictureLevel.Exists(level, phone); level++)
                {
                    Assert.Greater(PictureLevel.Of(level, phone).Cascades, 1, $"level {level}, phone {phone}");
                }
            }
        }
    }
}
