using NUnit.Framework;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests
{
    /// <summary>Small rules that the parts of the walking man and of the villagers ask.</summary>
    public sealed class OnFootPartsRulesTests
    {
        [Test]
        public void HeRunsOnlyAlongAFixedUprightWallAndNotStraightIntoIt()
        {
            Assert.IsTrue(Acrobatics.CanRunAlong(0f, false, 0f));
            Assert.IsTrue(Acrobatics.CanRunAlong(-0.1f, false, -0.5f), "a little towards it");
            Assert.IsFalse(Acrobatics.CanRunAlong(0.5f, false, 0f), "a slope");
            Assert.IsFalse(Acrobatics.CanRunAlong(0f, true, 0f), "a vehicle would be pushed away");
            Assert.IsFalse(Acrobatics.CanRunAlong(0f, false, -0.9f), "head on");
        }

        [Test]
        public void OnTheGroundHeIsPressedToItAndOffItHeFalls()
        {
            Assert.AreEqual(-2f, Stride.Falls(true, -7f, 9.81f, 0.02f));
            Assert.AreEqual(3f - 0.981f, Stride.Falls(false, 3f, 9.81f, 0.1f), 1e-4f);
        }

        [Test]
        public void AnUmbrellaNeedsAFreeHand()
        {
            Assert.IsTrue(new PersonNow().HandsAreFree);
            Assert.IsFalse(new PersonNow { Busy = true }.HandsAreFree, "he drums");
            Assert.IsFalse(new PersonNow { OnABench = true }.HandsAreFree);
            Assert.IsFalse(new PersonNow { Afraid = true }.HandsAreFree);
            Assert.IsFalse(new PersonNow { Fights = true }.HandsAreFree);
            Assert.IsFalse(new PersonNow { Reels = true }.HandsAreFree);
        }

        [Test]
        public void AConstableAlwaysHasHisStickAndEverySecondVillagerFindsOne()
        {
            Assert.IsTrue(PersonHealth.TakesAStick(true, 1));
            Assert.IsTrue(PersonHealth.TakesAStick(false, 2));
            Assert.IsFalse(PersonHealth.TakesAStick(false, 1));
        }
    }
}
