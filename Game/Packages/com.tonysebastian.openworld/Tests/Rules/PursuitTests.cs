using NUnit.Framework;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests
{
    /// <summary>How the police look for him (Rules/People/Pursuit).</summary>
    public sealed class PursuitTests
    {
        [Test]
        public void TheyKnowAWhileAfterItWasTold()
        {
            var law = new Pursuit();
            law.Report(1, true);
            Assert.IsFalse(law.Hear(5f));
            Assert.IsTrue(law.Hear(2f));
            Assert.AreEqual(1, law.Level);
        }

        [Test]
        public void WhatNobodySawIsNotTold()
        {
            Assert.IsFalse(Pursuit.GetsAbout(true, false, false));
            Assert.IsTrue(Pursuit.GetsAbout(false, false, false), "the victim lives to tell");
            Assert.IsTrue(Pursuit.GetsAbout(true, true, false), "an officer is missed");
            var law = new Pursuit();
            law.Report(3, false);
            Assert.IsFalse(law.Hear(100f));
        }

        [Test]
        public void SomethingWorseIsToldWithTheFirstAndCountsAsTheWorse()
        {
            var law = new Pursuit();
            law.Report(1, true);
            law.Hear(3f);
            law.Report(3, true);
            Assert.IsTrue(law.Hear(3.1f));
            Assert.AreEqual(3, law.Level);
            law.Want(2);
            Assert.AreEqual(3, law.Level, "it never becomes less by a lesser thing");
        }

        [Test]
        public void OutOfTheirSightLongEnoughTheyGiveUp()
        {
            var law = new Pursuit();
            law.Want(1);
            Assert.IsFalse(law.GivesUp(true, 1f));
            Assert.IsFalse(law.GivesUp(false, 39f));
            Assert.Greater(law.Forgotten, 0.9f);
            Assert.IsTrue(law.GivesUp(false, 2f));
            law.CallOff();
            Assert.AreEqual(0, law.Level);
            Assert.AreEqual(0f, law.Forgotten);
        }

        [Test]
        public void OnTheirWayTheyDoNotGiveUpSoSoon()
        {
            var law = new Pursuit();
            law.Want(1);
            Assert.IsFalse(law.GivesUp(false, 100f), "they have not even come yet");
        }

        [Test]
        public void OnePatrolForAFightTwoForWorse()
        {
            var law = new Pursuit();
            law.Want(1);
            Assert.IsFalse(law.SendsAnother(0, 0, 10f), "they need time to set out");
            Assert.IsTrue(law.SendsAnother(0, 0, 5f));
            Assert.IsFalse(law.SendsAnother(1, 0, 8f), "one is out");
            Assert.IsFalse(law.SendsAnother(0, 1, 8f), "one of them is on foot already");
            law.Want(2);
            Assert.IsTrue(law.SendsAnother(1, 0, 8f));
            Assert.IsFalse(law.SendsAnother(1, 2, 8f));
        }

        [Test]
        public void TheyLeaveTheJeepWhenTheyHaveCaughtUpOrCannotGetOn()
        {
            Assert.IsTrue(Pursuit.GetDown(20f, false, 0f, 5f, 0f), "he is on foot");
            Assert.IsFalse(Pursuit.GetDown(20f, true, 40f, 5f, 0f), "he drives on");
            Assert.IsFalse(Pursuit.GetDown(20f, false, 0f, 40f, 0f), "nobody gets down from a moving jeep");
            Assert.IsTrue(Pursuit.GetDown(60f, true, 40f, 0f, 7f), "the road is blocked");
            Assert.IsTrue(Pursuit.PatrolLost(500f, 0f));
            Assert.IsTrue(Pursuit.PatrolLost(100f, 13f));
            Assert.IsFalse(Pursuit.PatrolLost(100f, 3f));
        }

        [Test]
        public void HeIsTakenWhenHeStandsStillInTheirHandsOrLiesThere()
        {
            var law = new Pursuit();
            Assert.IsFalse(law.IsTaken(true, true, false, 2f));
            Assert.IsFalse(law.IsTaken(true, false, false, 2f), "he tears himself away");
            Assert.IsFalse(law.IsTaken(true, true, false, 2f), "it begins again");
            Assert.IsTrue(law.IsTaken(true, true, false, 1f));
            Assert.IsTrue(law.IsTaken(false, false, true, 0.01f), "knocked out");
        }

        [Test]
        public void TheFineIsNeverMoreThanHeHas()
        {
            var law = new Pursuit();
            law.Want(3);
            Assert.AreEqual(40000, law.Fine(100000));
            Assert.AreEqual(120, law.Fine(120));
        }
    }
}
