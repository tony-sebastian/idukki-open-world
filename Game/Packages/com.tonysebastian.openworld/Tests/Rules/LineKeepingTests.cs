using System.Linq;
using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    /// <summary>How far a driver is off his line (Rules/Vehicles/LineKeeping).</summary>
    public sealed class LineKeepingTests
    {
        static readonly (float X, float Z)[] Corner = { (0f, 0f), (0f, 10f), (10f, 10f) };

        [Test]
        public void InTheMiddleOfATurningHeIsNotOffHisLine()
        {
            var line = new LineKeeping();
            line.Pass(Corner.Take(1));
            Assert.AreEqual(0f, line.Off(Corner.Skip(1), 0f, 6f), 1e-4f, "still on the piece he came by");
            Assert.AreEqual(0f, line.Off(Corner.Skip(1), 6f, 10f), 1e-4f, "and on the new road");
        }

        [Test]
        public void BesideItCountsTheNearestPiece()
        {
            var line = new LineKeeping();
            Assert.AreEqual(1.5f, line.Off(Corner, -1.5f, 5f), 1e-4f);
            Assert.AreEqual(2f, line.Off(Corner, 2f, 5f), 1e-4f, "inside the corner");
            Assert.AreEqual(5f, line.Off(Corner, 13f, 14f), 1e-4f, "past its end");
        }

        [Test]
        public void SomewhereElseTheOldLineIsForgotten()
        {
            var line = new LineKeeping();
            line.Pass(Corner);
            line.Forget();
            Assert.AreEqual(90f, line.Off(new[] { (100f, 0f), (100f, 5f) }, 10f, 0f), 1e-3f);
        }
    }
}
