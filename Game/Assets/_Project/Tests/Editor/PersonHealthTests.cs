using Idukki.Rules.People;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>How somebody takes a cut, a blow or a vehicle (Rules/People/PersonHealth). The children's part of it may never be loosened.</summary>
    public sealed class PersonHealthTests
    {
        static PersonHealth Man(int voice = 0) => new PersonHealth(false, false, voice);

        static PersonHealth Constable() => new PersonHealth(false, true, 0);

        [Test]
        public void NothingInTheGameEverHarmsAChild()
        {
            for (int voice = 0; voice < 10; voice++)
            {
                var child = new PersonHealth(true, false, voice);
                for (int i = 0; i < 50; i++)
                {
                    Assert.AreEqual(Harm.None, child.Cut(i % 2 == 0, false), "a blade");
                    Assert.AreEqual(Harm.None, child.Beat(1000f, false), "a blow");
                    Assert.AreEqual(Harm.StepsAside, child.RunInto(i * 2f), "a vehicle");
                }

                Assert.IsFalse(child.Dead);
                Assert.IsFalse(child.Down);
                Assert.IsFalse(PersonHealth.IsBrave(true, false, false, false, voice), "it never fights");
            }
        }

        [Test]
        public void TheSecondCutKillsAConstablesThirdAndOneThatBeheads()
        {
            PersonHealth man = Man();
            Assert.AreEqual(Harm.Reels, man.Cut(false, false));
            Assert.Greater(man.Fear, 0f, "he runs");
            Assert.AreEqual(Harm.Dies, man.Cut(false, false));
            Assert.AreEqual(Harm.None, man.Cut(false, false), "he is dead already");
            Assert.AreEqual(Harm.Dies, Man().Cut(true, false));
            PersonHealth constable = Constable();
            constable.Cut(false, true);
            Assert.AreEqual(Harm.Reels, constable.Cut(false, true));
            Assert.AreEqual(0f, constable.Fear);
            Assert.AreEqual(Harm.Dies, constable.Cut(false, true));
        }

        [Test]
        public void EnoughBlowsKnockHimDownAndHeGetsUpAgainAndRuns()
        {
            PersonHealth man = Man(3);
            Assert.AreEqual(Harm.Reels, man.Beat(60f, true));
            Assert.AreEqual(Harm.Falls, man.Beat(60f, true));
            Assert.IsTrue(man.Down);
            Assert.AreEqual(Harm.None, man.Beat(60f, true), "nobody is beaten who lies there");
            float lay = 0f;
            Rising now = Rising.Lies;
            bool gotUp = false;
            for (; now != Rising.Stands && lay < 60f; lay += 0.05f)
            {
                now = man.Lie(0.05f);
                gotUp |= now == Rising.GetsUp;
            }

            Assert.IsTrue(gotUp);
            Assert.That(lay, Is.InRange(14f, 17f));
            Assert.IsFalse(man.Down);
            Assert.Greater(man.Fear, 0f);
        }

        [Test]
        public void AVehiclePushesHimAsideKnocksHimDownOrKillsHimByItsSpeed()
        {
            Assert.AreEqual(Harm.StepsAside, Man().RunInto(1f));
            Assert.AreEqual(Harm.Falls, Man().RunInto(8f));
            Assert.AreEqual(Harm.Dies, Man().RunInto(14f), "at 50 km/h");
        }

        [Test]
        public void AFrightIsRunFromUntilItIsOverAndAConstableDoesNotRun()
        {
            PersonHealth man = Man();
            Assert.IsTrue(man.Frighten(false));
            Assert.IsFalse(man.CalmsDown(5f));
            Assert.IsTrue(man.CalmsDown(6f));
            Assert.IsFalse(Man().Frighten(true), "he is in a fight");
            Assert.IsFalse(Constable().Frighten(false));
        }

        [Test]
        public void AboutTwoInFiveOfTheYoungerMenHitBack()
        {
            int brave = 0;
            for (int voice = 0; voice < 100; voice++)
            {
                if (PersonHealth.IsBrave(false, false, false, false, voice)) brave++;
                Assert.IsFalse(PersonHealth.IsBrave(false, false, true, false, voice), "a woman");
                Assert.IsFalse(PersonHealth.IsBrave(false, false, false, true, voice), "an old man");
                Assert.IsTrue(PersonHealth.IsBrave(false, true, false, false, voice), "a constable");
            }

            Assert.AreEqual(40, brave);
        }
    }
}
