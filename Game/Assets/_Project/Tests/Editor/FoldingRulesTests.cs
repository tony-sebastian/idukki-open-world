using Idukki.Rules.Dress;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>The rules of the folding movement (Idukki.Rules.Dress.Folding), tried without the engine.</summary>
    public sealed class FoldingRulesTests
    {
        const float Picture = 1f / 60f;

        static float SecondsUntilDone(Folding folding)
        {
            float seconds = 0f;
            while (folding.Going && seconds < 20f)
            {
                folding.Step(Picture, true);
                seconds += Picture;
            }

            return seconds;
        }

        [Test]
        public void NothingGoesOnUntilHeBegins()
        {
            var folding = new Folding();
            folding.Step(Picture, true);
            Assert.IsFalse(folding.Going);
            Assert.AreEqual(1f, folding.Part, "what is not going on is over");
        }

        [Test]
        public void EachMovementTakesItsTimeAndEnds()
        {
            var folding = new Folding();
            folding.Begin(true);
            Assert.IsTrue(folding.Up);
            Assert.AreEqual(0f, folding.Part);
            Assert.AreEqual(Folding.UpSeconds, SecondsUntilDone(folding), 0.05f);
            folding.Begin(false);
            Assert.IsFalse(folding.Up);
            Assert.AreEqual(Folding.DownSeconds, SecondsUntilDone(folding), 0.05f);
        }

        [Test]
        public void HavingToRunEndsItAtOnce()
        {
            var folding = new Folding();
            folding.Begin(true);
            folding.Step(0.5f, true);
            Assert.IsTrue(folding.Going);
            folding.Step(Picture, false);
            Assert.IsFalse(folding.Going, "his hands are wanted elsewhere");
        }

        [Test]
        public void BeginningAgainStartsFromTheBeginning()
        {
            var folding = new Folding();
            folding.Begin(true);
            folding.Step(1f, true);
            folding.Begin(false);
            Assert.AreEqual(0f, folding.Part);
            Assert.IsFalse(folding.Up);
        }
    }
}
