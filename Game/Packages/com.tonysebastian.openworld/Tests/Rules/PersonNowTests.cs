using NUnit.Framework;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests
{
    /// <summary>What somebody of the village turns to when several things call for him (Rules/People/PersonNow).</summary>
    public sealed class PersonNowTests
    {
        [Test]
        public void TheMostPressingComesFirst()
        {
            var now = new PersonNow
            {
                Jumping = true,
                Fights = true,
                Afraid = true,
                HasAnErrand = true,
                Attending = true,
                WalksABeat = true,
            };
            Assert.AreEqual(Turn.JumpAside, now.Which());
            now.Jumping = false;
            Assert.AreEqual(Turn.Fight, now.Which());
            now.Fights = false;
            Assert.AreEqual(Turn.RunAway, now.Which());
            now.Afraid = false;
            Assert.AreEqual(Turn.Errand, now.Which());
            now.HasAnErrand = false;
            Assert.AreEqual(Turn.Attend, now.Which());
            now.Attending = false;
            Assert.AreEqual(Turn.WalkBeat, now.Which());
            now.WalksABeat = false;
            Assert.AreEqual(Turn.Nothing, now.Which());
        }

        [Test]
        public void OnABenchHeStaysSeatedWhenThePlayerComesButNotForAVehicle()
        {
            Assert.IsTrue(new PersonNow { Sits = true, Attending = true }.HasTime);
            Assert.IsFalse(new PersonNow { Attending = true }.HasTime, "standing, he leaves his phone and turns to him");
            Assert.IsFalse(new PersonNow { Sits = true, Jumping = true }.HasTime);
        }

        [Test]
        public void HisFaceSaysHowItIs()
        {
            Assert.AreEqual(-1f, new PersonNow { Afraid = true, Speaks = true }.Mood());
            Assert.Greater(new PersonNow { Speaks = true }.Mood(), new PersonNow { Attending = true }.Mood());
            Assert.AreEqual(0f, new PersonNow().Mood());
        }
    }
}
