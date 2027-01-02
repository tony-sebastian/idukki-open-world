using NUnit.Framework;
using OpenWorld.Rules.Water;

namespace OpenWorld.Tests
{
    /// <summary>Where crocodiles may be (Rules/Water/QuietReach).</summary>
    public sealed class QuietReachTests
    {
        [Test]
        public void ALakeAlwaysIsOneARiverOnlyWhereItIsBroadAndSlow()
        {
            Assert.IsTrue(QuietReach.IsOne(true, 1f, 0f), "a lake");
            Assert.IsTrue(QuietReach.IsOne(false, 12f, 0.6f), "a broad, slow river");
            Assert.IsFalse(QuietReach.IsOne(false, 12f, 2.5f), "rapids");
            Assert.IsFalse(QuietReach.IsOne(false, 3f, 0.2f), "a stream");
        }
    }
}
