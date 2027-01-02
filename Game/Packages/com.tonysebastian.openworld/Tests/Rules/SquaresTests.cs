using NUnit.Framework;
using OpenWorld.Rules.World;

namespace OpenWorld.Tests
{
    /// <summary>Which squares of the world are to be there (Rules/World/Squares).</summary>
    public sealed class SquaresTests
    {
        private static readonly bool[] exists = new[] { true, true, true, true, true, false };

        // Three across, two along, 100 m each; the last one was never built.
        static Squares World() => new Squares(-100f, 0f, 100f, 3, 2, exists);

        [Test]
        public void EveryPlaceLiesInItsSquare()
        {
            Squares world = World();
            Assert.AreEqual(0, world.At(-50f, 50f));
            Assert.AreEqual(4, world.At(50f, 150f));
            Assert.AreEqual(-1, world.At(-150f, 50f), "outside the world");
            Assert.AreEqual((1, 1), world.PlaceOf(4));
            Assert.IsFalse(world.Exists(150f, 150f), "never built");
        }

        [Test]
        public void TheGroundIsThereOnceItsSquareHasComeAndNoneIsWaitedForWhereThereIsNone()
        {
            Squares world = World();
            Assert.IsFalse(world.IsHere(-50f, 50f));
            world.Came(0);
            Assert.IsTrue(world.IsHere(-50f, 50f));
            Assert.IsTrue(world.IsHere(150f, 150f));
            Assert.IsTrue(world.IsHere(5000f, 0f));
        }

        [Test]
        public void TheOneUnderHimComesFirstThenTheNearest()
        {
            Squares world = World();
            Assert.AreEqual(0, world.NextToCome(-20f, 50f, 60f));
            world.Came(0);
            Assert.AreEqual(1, world.NextToCome(-20f, 50f, 60f), "twenty metres off");
            world.Came(1);
            Assert.AreEqual(3, world.NextToCome(-20f, 50f, 60f), "fifty metres off");
            world.Came(3);
            Assert.AreEqual(4, world.NextToCome(-20f, 50f, 60f), "round the corner");
            world.Came(4);
            Assert.AreEqual(-1, world.NextToCome(-20f, 50f, 60f), "the rest is too far");
        }

        [Test]
        public void ASquareGoesOnlyMuchFurtherOffThanItCame()
        {
            Squares world = World();
            world.Came(0);
            Assert.AreEqual(-1, world.NextToGo(200f, 50f, 100f), "200 m off: it would have come at 100");
            Assert.AreEqual(0, world.NextToGo(400f, 50f, 100f));
            world.Went(0);
            Assert.AreEqual(-1, world.NextToGo(400f, 50f, 100f));
        }

        [Test]
        public void AMissingSquareIsNotAskedForAgain()
        {
            Squares world = World();
            world.IsMissing(0);
            Assert.AreNotEqual(0, world.NextToCome(-50f, 50f, 40f));
        }

        [Test]
        public void MoreIsSeenOnAHigherLevel()
        {
            Assert.Less(Squares.ReachOf(0), Squares.ReachOf(4));
            Assert.AreEqual(Squares.ReachOf(4), Squares.ReachOf(9), "there is no higher one");
        }
    }
}
