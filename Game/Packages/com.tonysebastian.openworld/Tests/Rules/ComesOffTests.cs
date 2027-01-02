using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    public sealed class ComesOffTests
    {
        [Test]
        public void HeComesOffWhatLiesOnItsSideAndNotForAWobbleOrABend()
        {
            var his = new ComesOff();
            Assert.IsFalse(his.Step(true, 0.74f, 1f), "42 degrees is the deepest bend");
            Assert.IsFalse(his.Step(true, 0.2f, 0.1f));
            Assert.IsFalse(his.Step(true, 0.8f, 0.1f), "it came up again");
            Assert.IsFalse(his.Step(true, 0.2f, 0.1f));
            Assert.IsTrue(his.Step(true, 0.2f, 0.1f));
            Assert.IsFalse(his.Step(false, 0.2f, 1f), "out of a jeep on its side he climbs himself");
        }
    }
}
