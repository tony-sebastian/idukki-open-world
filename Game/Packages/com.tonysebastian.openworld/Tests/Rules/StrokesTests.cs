using System.Collections.Generic;
using NUnit.Framework;
using OpenWorld.Rules.Combat;

namespace OpenWorld.Tests
{
    /// <summary>The strokes of the urumi and whom they cut (Rules/Combat/Strokes).</summary>
    public sealed class StrokesTests
    {
        const float Picture = 0.02f;
        private static readonly float[] lasts = new[] { 0.5f, 0.5f, 0.8f };

        static Strokes Blade() => new Strokes(lasts);

        static List<int> Begun(Strokes blade, int pictures, System.Func<int, bool> asked, System.Func<int, bool> down)
        {
            var begun = new List<int>();
            for (int i = 0; i < pictures; i++)
            {
                if (blade.Step(asked(i), down(i), Picture))
                {
                    begun.Add(blade.Now);
                }
            }

            return begun;
        }

        [Test]
        public void StrokesFollowOnEachOtherWhenHeStrikesInTime()
        {
            List<int> begun = Begun(Blade(), 110, i => i % 18 == 0, i => i % 18 == 0);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 0 }, begun);
        }

        [Test]
        public void AfterAPauseItBeginsWithTheFirst()
        {
            List<int> begun = Begun(Blade(), 200, i => i == 0 || i == 100, i => false);
            CollectionAssert.AreEqual(new[] { 0, 0 }, begun);
        }

        [Test]
        public void HeldDownItWhirlsUntilHeLetsGo()
        {
            Strokes blade = Blade();
            CollectionAssert.AreEqual(new[] { 0, Strokes.Whirl }, Begun(blade, 100, i => i == 0, i => true));
            Assert.AreEqual(Strokes.Whirl, blade.Now);
            blade.Step(false, false, Picture);
            Assert.AreEqual(Strokes.None, blade.Now);
        }

        [Test]
        public void APressThatWasMissedCountsWhenTheButtonIsHeld()
        {
            CollectionAssert.AreEqual(new[] { 0 }, Begun(Blade(), 20, i => false, i => true));
        }

        [Test]
        public void AChildIsNeverCut()
        {
            for (int stroke = 0; stroke <= Strokes.Whirl; stroke++)
            {
                Assert.IsFalse(Edge.MayCut(stroke, true, null, false), "stroke " + stroke);
            }
        }

        [Test]
        public void AStrokeCutsAManOnceTheWhirlAgainWhenItComesRound()
        {
            Assert.IsTrue(Edge.MayCut(0, false, null, false));
            Assert.IsFalse(Edge.MayCut(0, false, 3f, false));
            Assert.IsFalse(Edge.MayCut(Strokes.Whirl, false, 0.2f, false));
            Assert.IsTrue(Edge.MayCut(Strokes.Whirl, false, 0.6f, false));
            Assert.IsFalse(Edge.MayCut(0, false, null, true), "through a wall");
            Assert.IsFalse(Edge.MayCut(Strokes.None, false, null, false), "it hangs from his hand");
        }

        [Test]
        public void ABladeThatWindsRoundHimIsLetByAndThrownOut()
        {
            var hand = new Unwinding();
            hand.Step(true, 1f, 0.5f, 0.05f);
            Assert.IsFalse(hand.LetsBy, "only when it stays so");
            hand.Step(true, 1f, 0.5f, 0.06f);
            Assert.IsTrue(hand.LetsBy);
            Assert.AreEqual(1f, hand.Throws);
            for (int i = 0; i < 40; i++)
            {
                hand.Step(true, 1f, 1.6f, Picture);
            }

            Assert.IsFalse(hand.LetsBy, "open again");
            Assert.AreEqual(0f, hand.Throws);
        }
    }
}
