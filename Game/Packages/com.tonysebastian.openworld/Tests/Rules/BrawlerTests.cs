using NUnit.Framework;
using OpenWorld.Rules.Combat;

namespace OpenWorld.Tests
{
    /// <summary>Somebody who hits back (Rules/Combat/Brawler).</summary>
    public sealed class BrawlerTests
    {
        const float Picture = 0.02f;

        static FightSight Him(float far = 1f, bool down = false, bool riding = false, int others = 0, float aside = 0f) =>
            new FightSight(far, 0f, aside, down, riding, others);

        static Brawler Ready(bool police = false, bool stick = false) => new Brawler(police, stick, 0f);

        [Test]
        public void HeRunsUpWalksTheLastStepAndStrikes()
        {
            Brawler man = Ready();
            Assert.AreEqual(FightMove.Goes, man.Step(Him(8f), Picture, 0f));
            float runs = man.Speed;
            Assert.AreEqual(FightMove.Goes, man.Step(Him(2f), Picture, 0f));
            Assert.Less(man.Speed, runs);
            Assert.AreEqual(FightMove.Strikes, man.Step(Him(), Picture, 0f));
            Assert.AreEqual("Jab", man.Clip);
        }

        [Test]
        public void ABlowArrivesOnceAndMeetsOnlyWhoIsStillThere()
        {
            foreach (float far in new[] { 1f, 3f })
            {
                Brawler man = Ready();
                man.Step(Him(), Picture, 0f);
                int arrived = 0;
                int met = 0;
                FightMove now = FightMove.Striking;
                for (int i = 0; i < 100 && now == FightMove.Striking; i++)
                {
                    now = man.Step(Him(far), Picture, 0f);
                    if (man.Arrives)
                    {
                        arrived++;
                    }

                    if (man.Meets)
                    {
                        met++;
                    }
                }

                Assert.AreEqual(FightMove.Recovers, now);
                Assert.AreEqual(1, arrived);
                Assert.AreEqual(far < 2f ? 1 : 0, met, "he stepped back in time");
            }
        }

        [Test]
        public void TwoAtATimeTheOthersWaitRoundThem()
        {
            Brawler third = Ready();
            Assert.AreEqual(FightMove.Faces, third.Step(Him(2.2f, others: 2), 1f, 0f));
            Assert.AreEqual(FightMove.Goes, third.Step(Him(2.2f, others: 1), Picture, 0f), "now it is his turn");
        }

        [Test]
        public void HeGivesUpAndAConstableDoesNot()
        {
            Assert.AreEqual(FightMove.GivesUp, Ready().Step(Him(30f), Picture, 0f), "far away");
            Assert.AreEqual(FightMove.GivesUp, Ready().Step(Him(down: true), Picture, 0f), "he lies there");
            Assert.AreEqual(FightMove.GivesUp, Ready().Step(Him(9f, riding: true), Picture, 0f), "he drives off");
            Assert.AreEqual(FightMove.GivesUp, Ready().Step(Him(5f), 40f, 0f), "it has gone on too long");
            Assert.AreEqual(FightMove.Goes, Ready(police: true).Step(Him(30f), 40f, 0f));
        }

        [Test]
        public void NobodyIsStruckWhoLiesOrSitsInAVehicle()
        {
            Assert.AreEqual(FightMove.Faces, Ready(police: true).Step(Him(down: true), Picture, 0f));
            Assert.AreEqual(FightMove.Faces, Ready().Step(Him(riding: true), Picture, 0f));
            Assert.AreEqual(FightMove.Faces, Ready().Step(Him(aside: 40f), Picture, 0f), "he turns to him first");
        }

        [Test]
        public void AStickReachesFurtherAndHurtsMore()
        {
            Assert.Greater(Ready(stick: true).Harm, Ready().Harm);
            Brawler man = Ready(stick: true);
            man.Step(Him(), Picture, 0f);
            Assert.AreEqual("SlashA", man.Clip);
        }
    }
}
