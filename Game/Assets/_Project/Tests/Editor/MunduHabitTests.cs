using Idukki.Rules.Dress;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>When the men of the village fold their kailis (Idukki.Rules.Dress.MunduHabit), tried without the engine.</summary>
    public sealed class MunduHabitTests
    {
        const float FarAway = 200f;

        static MunduHabit ManWho(bool respects, bool folded)
        {
            for (int man = 0; man < 100; man++)
            {
                var habit = new MunduHabit(man, folded);
                if (habit.Respectful == respects)
                {
                    return habit;
                }
            }

            Assert.Fail("in a hundred men there are both kinds");
            return null;
        }

        [Test]
        public void EveryManLetDownFoldsItOnceAndGoesOn()
        {
            for (int man = 0; man < 40; man++)
            {
                var habit = new MunduHabit(man, false);
                int wishes = 0;
                for (int second = 0; second < 3600; second++)
                {
                    MunduWish wish = habit.Step(1f, true, FarAway, false);
                    if (wish == MunduWish.Nothing)
                    {
                        continue;
                    }

                    wishes++;
                    Assert.AreEqual(MunduWish.FoldUp, wish);
                    Assert.GreaterOrEqual(second + 1, MunduHabit.SoonestSeconds - 1f);
                    Assert.LessOrEqual(second, MunduHabit.LatestSeconds + 1f);
                }

                Assert.AreEqual(1, wishes, "once in an hour, not again and again");
            }
        }

        [Test]
        public void TheyDoNotAllDoItAtTheSameTime()
        {
            var seconds = new System.Collections.Generic.HashSet<int>();
            for (int man = 0; man < 20; man++)
            {
                var habit = new MunduHabit(man, false);
                int second = 0;
                while (habit.Step(1f, true, FarAway, false) == MunduWish.Nothing)
                {
                    second++;
                }

                seconds.Add(second);
            }

            Assert.Greater(seconds.Count, 15);
        }

        [Test]
        public void SomeLetItDownForThePlayerAndSomeDoNot()
        {
            int respectful = 0;
            for (int man = 0; man < 300; man++)
            {
                if (new MunduHabit(man, true).Respectful)
                {
                    respectful++;
                }
            }

            Assert.That(respectful, Is.InRange(60, 140), "about one in three");
            Assert.AreEqual(MunduWish.LetDown, ManWho(true, true).Step(0.1f, true, 5f, true));
            Assert.AreEqual(MunduWish.Nothing, ManWho(false, true).Step(0.1f, true, 5f, true));
        }

        [Test]
        public void RespectNeedsHimNearAndSeenAndFreeHands()
        {
            Assert.AreEqual(MunduWish.Nothing, ManWho(true, true).Step(0.1f, true, MunduHabit.RespectMetres + 1f, true), "too far");
            Assert.AreEqual(MunduWish.Nothing, ManWho(true, true).Step(0.1f, true, 5f, false), "behind his back");
            Assert.AreEqual(MunduWish.Nothing, ManWho(true, true).Step(0.1f, false, 5f, true), "his hands are full");
        }

        [Test]
        public void HeDoesNotDoItAgainEachTimeThePlayerPasses()
        {
            MunduHabit habit = ManWho(true, true);
            int letDown = 0;
            for (int second = 0; second < 600; second++)
            {
                if (habit.Step(1f, true, 5f, true) == MunduWish.LetDown)
                {
                    letDown++;
                }
            }

            Assert.AreEqual(1, letDown);
        }
    }
}
