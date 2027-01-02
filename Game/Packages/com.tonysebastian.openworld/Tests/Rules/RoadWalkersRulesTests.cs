using NUnit.Framework;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests.Editor
{
    /// <summary>People walking the roads: code tests, no engine.</summary>
    public sealed class RoadWalkersRulesTests
    {
        [Test]
        public void MoreWalkInAVillageFewerInTheEveningAndHardlyAnybodyAtNight()
        {
            Assert.AreEqual(9, RoadWalkers.Wanted(9, 3, 0f, 0f), "a village by day");
            Assert.AreEqual(3, RoadWalkers.Wanted(3, 3, 0f, 0f), "the open road");
            Assert.AreEqual(5, RoadWalkers.Wanted(9, 3, 1f, 0f), "after dark, home for supper");
            Assert.AreEqual(1, RoadWalkers.Wanted(9, 3, 1f, 1f), "at night hardly anybody");
            Assert.AreEqual(0, RoadWalkers.Wanted(3, 3, 1f, 1f), "and nobody between villages");
        }

        [Test]
        public void AWeakMachineHasFewerButNeverNobodyByDay()
        {
            Assert.AreEqual(3, RoadWalkers.Wanted(9, 0, 0f, 0f), "lowest level: a third");
            Assert.AreEqual(4, RoadWalkers.Wanted(9, 1, 0f, 0f), "low: half");
            Assert.AreEqual(1, RoadWalkers.Wanted(2, 0, 0f, 0f), "but one at least");
            Assert.AreEqual(2, RoadWalkers.Wanted(3, 1, 0f, 0f), "and two on low");
            Assert.AreEqual(9, RoadWalkers.Wanted(9, 2, 0f, 0f));
        }

        [Test]
        public void OneLeftBehindIsTakenAwayButNotWhileSomebodyLooks()
        {
            Assert.IsFalse(RoadWalkers.TakenAway(80f, 0f, false, false), "walking along, wanted: he stays");
            Assert.IsTrue(RoadWalkers.TakenAway(RoadWalkers.LeftBehind + 1f, 0f, true, false), "far behind: gone, seen or not");
            Assert.IsTrue(RoadWalkers.TakenAway(80f, 0f, false, true), "one too many, unseen");
            Assert.IsFalse(RoadWalkers.TakenAway(80f, 0f, true, true), "one too many, but in view: he stays");
            Assert.IsFalse(RoadWalkers.TakenAway(40f, 0f, false, true), "too near to vanish");
            Assert.IsTrue(RoadWalkers.TakenAway(40f, 15f, false, false), "stuck against something, unseen");
            Assert.IsFalse(RoadWalkers.TakenAway(40f, 15f, true, false));
            Assert.IsFalse(RoadWalkers.TakenAway(20f, 15f, false, false), "stuck right beside the player: left alone");
        }

        [Test]
        public void StandingIsCountedLookByLookAndStartsAgainWhenHeMoves()
        {
            float stood = 0f;
            for (int i = 0; i < 4; i++)
            {
                stood = RoadWalkers.Stood(stood, 0.05f);
            }

            Assert.AreEqual(4f * RoadWalkers.LooksEvery, stood, 0.0001f);
            Assert.AreEqual(0f, RoadWalkers.Stood(stood, 0.6f), "a step, and the count starts again");
        }

        [Test]
        public void WhereTheyAppearAndHowTheyWalk()
        {
            Assert.IsFalse(RoadWalkers.FarEnoughToAppear(RoadWalkers.Nearest - 1f), "nobody appears under his nose");
            Assert.IsTrue(RoadWalkers.FarEnoughToAppear(RoadWalkers.Nearest + 1f));
            Assert.Less(RoadWalkers.Nearest, RoadWalkers.Furthest);
            Assert.Less(RoadWalkers.Furthest, RoadWalkers.LeftBehind, "nobody is set down where he would be taken away at once");
            Assert.IsTrue(RoadWalkers.Arrived(1f));
            Assert.IsFalse(RoadWalkers.Arrived(3f));
            int pairs = 0;
            int left = 0;
            for (int roll = 0; roll < 5; roll++)
            {
                pairs += RoadWalkers.Pair(roll) ? 1 : 0;
            }

            for (int roll = 0; roll < 4; roll++)
            {
                left += RoadWalkers.Side(roll) < 0f ? 1 : 0;
            }

            Assert.AreEqual(2, pairs, "two times in five they walk in twos");
            Assert.AreEqual(1, left, "one in four keeps to the left");
        }
    }
}
