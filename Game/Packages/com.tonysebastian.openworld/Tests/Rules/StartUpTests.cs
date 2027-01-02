using NUnit.Framework;
using OpenWorld.Rules.Display;
using OpenWorld.Rules.Picture;

namespace OpenWorld.Tests
{
    /// <summary>The name first, without a sound; the picture when everything is ready (the owner, 2027-01-02, 13:27).</summary>
    public sealed class StartUpTests
    {
        static float Until(StartUp start, StartUp.Stage stage, bool world, bool level, float dt)
        {
            float took = 0f;
            while (start.Now != stage && took < 300f)
            {
                start.Step(world, level, dt);
                took += dt;
            }

            return took;
        }

        [Test]
        public void NothingIsSeenOrHeardBeforeTheWorldIsThereAndTheLevelIsFound()
        {
            var start = new StartUp();
            for (int i = 0; i < 600; i++)
            {
                start.Step(false, false, 0.05f);
            }

            Assert.AreEqual(StartUp.Stage.World, start.Now, "it waits for the world as long as that takes");
            Assert.AreEqual(1f, start.Covers);
            Until(start, StartUp.Stage.Level, true, false, 0.03f);
            Assert.IsTrue(start.Measures);
            Assert.AreEqual(1f, start.Covers);
            start.Step(true, true, 0.03f);
            Assert.AreEqual(StartUp.Stage.Opens, start.Now);
            Until(start, StartUp.Stage.Done, true, true, 0.03f);
            Assert.AreEqual(0f, start.Covers);
        }

        [Test]
        public void TheEyeLooksEveryWayEvenWhenTheFirstPicturesTakeASecondEach()
        {
            var start = new StartUp();
            start.Step(true, false, 1f);
            var seen = new bool[8];
            while (start.Now == StartUp.Stage.Round)
            {
                seen[(int)(start.Heading / 45f)] = true;
                start.Step(true, false, start.Heading < 90f ? 1.4f : 0.03f);
            }

            CollectionAssert.DoesNotContain(seen, false);
        }

        [Test]
        public void ItNeverWaitsForEver()
        {
            var start = new StartUp();
            Assert.Less(Until(start, StartUp.Stage.Done, true, false, 0.03f), 22f, "no level is found");
            var slow = new StartUp();
            Assert.Less(Until(slow, StartUp.Stage.Done, true, false, 1.5f), StartUp.AtMost + 20f, "a picture takes longer than a second");
        }

        [Test]
        public void TheLineUnderTheNameNeverGoesBack()
        {
            var start = new StartUp();
            float was = 0f;
            for (int i = 0; i < 1500; i++)
            {
                start.Step(i > 300, i > 900, 0.02f);
                Assert.GreaterOrEqual(start.Progress, was);
                was = start.Progress;
            }

            Assert.AreEqual(1f, was);
        }

        [Test]
        public void BehindTheNameTheLevelIsFoundQuickly()
        {
            var auto = new AutomaticLevel(3, 60) { Hurries = true };
            float took = 0f;
            while (!auto.Content && took < 60f)
            {
                float pace = auto.Level == 3 ? 20f : 36f; // High is too much for it, Medium is well
                auto.Drawn(1f / pace, true);
                took += 1f / pace;
            }

            Assert.AreEqual(2, auto.Level);
            Assert.Less(took, 6f);
            auto.Hurries = false;
            Assert.IsFalse(auto.Drawn(1f, true), "and afterwards it judges as calmly as before");
        }
    }
}
