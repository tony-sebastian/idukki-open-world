using NUnit.Framework;
using OpenWorld.Rules.Combat;

namespace OpenWorld.Tests
{
    /// <summary>Striking with bare hands (Rules/Combat/Blows).</summary>
    public sealed class BlowsTests
    {
        const float Picture = 0.02f;

        [Test]
        public void AJabAJabAStraightWhileHeKeepsStriking()
        {
            var hands = new Blows();
            string chain = "";
            Blow before = Blow.None;
            int landed = 0;
            for (int i = 0; i < 90; i++)
            {
                hands.Step(true, i % 10 == 0, Picture);
                if (hands.Lands)
                {
                    landed++;
                }

                if (hands.Now != before && hands.Now != Blow.None)
                {
                    chain += hands.Now + " ";
                }

                if (hands.Now == before && hands.Lands)
                {
                    chain += ". ";
                }

                before = hands.Now;
            }

            StringAssert.StartsWith("Jab . . Punch .", chain, "two jabs run on into each other, then the straight");
            Assert.AreEqual(3, landed, "each blow lands once");
        }

        [Test]
        public void AfterAPauseTheChainBeginsAnew()
        {
            var hands = new Blows();
            hands.Step(true, true, Picture);
            for (int i = 0; i < 100; i++)
            {
                hands.Step(true, false, Picture);
            }

            Assert.AreEqual(Blow.None, hands.Now);
            hands.Step(true, true, Picture);
            Assert.AreEqual(Blow.Jab, hands.Now);
        }

        [Test]
        public void ItIsBrokenOffWhenHisHandsAreNotFree()
        {
            var hands = new Blows();
            hands.Step(true, true, Picture);
            hands.Step(false, true, Picture);
            Assert.AreEqual(Blow.None, hands.Now, "into the water, into a menu, or the urumi drawn");
            Assert.IsFalse(hands.Lands);
        }

        [Test]
        public void TheStraightIsHarder()
        {
            Assert.Greater(Blows.Force(Blow.Punch), Blows.Force(Blow.Jab));
        }
    }
}
