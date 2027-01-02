using NUnit.Framework;
using OpenWorld.Rules.Combat;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests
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
                    Assert.AreEqual(Harm.None, child.Cut((BodyPart)(i % 6), 30f, i % 2 == 0, false), "a blade");
                    Assert.AreEqual(Harm.None, child.Beat((BodyPart)(i % 6), 1000f, false), "a blow");
                    Assert.AreEqual(Harm.StepsAside, child.RunInto(i * 2f, (BodyPart)(i % 6)), "a vehicle");
                }

                Assert.IsFalse(child.Dead);
                Assert.IsFalse(child.Down);
                Assert.IsFalse(PersonHealth.IsBrave(true, false, false, false, voice), "it never fights");
            }
        }

        [Test]
        public void WhereTheBladeMeetsHimDecidesWhatItDoes()
        {
            Assert.AreEqual(Harm.Dies, Man().Cut(BodyPart.Neck, 10f, false, false));
            Assert.AreEqual(Harm.Dies, Man().Cut(BodyPart.Head, 10f, false, false));
            Assert.AreEqual(Harm.Reels, Man().Cut(BodyPart.Chest, 30f, false, false), "one in the chest he survives");
            Assert.AreEqual(Harm.Reels, Man().Cut(BodyPart.Arm, 30f, false, false));
            PersonHealth lame = Man();
            Assert.AreEqual(Harm.Falls, lame.Cut(BodyPart.Leg, 20f, false, false), "a cut leg does not carry him");
            Assert.IsTrue(lame.Down);
        }

        [Test]
        public void WoundsAddUp()
        {
            PersonHealth man = Man();
            Assert.AreEqual(Harm.Reels, man.Cut(BodyPart.Chest, 15f, false, false));
            Assert.Greater(man.Fear, 0f, "he runs");
            Assert.AreEqual(Harm.Dies, man.Cut(BodyPart.Belly, 15f, false, false));
            Assert.AreEqual(Harm.None, man.Cut(BodyPart.Chest, 15f, false, false), "he is dead already");
            PersonHealth constable = Constable();
            constable.Cut(BodyPart.Chest, 15f, false, true);
            Assert.AreEqual(Harm.Reels, constable.Cut(BodyPart.Chest, 15f, false, true), "his vest helps him");
            Assert.AreEqual(0f, constable.Fear);
            Assert.AreEqual(Harm.Dies, constable.Cut(BodyPart.Chest, 15f, false, true));
        }

        [Test]
        public void OnlyAtTheNeckOrInTheLeapIsAHeadTaken()
        {
            Assert.IsTrue(Strike.Beheads(BodyPart.Neck, 20f, false));
            Assert.IsFalse(Strike.Beheads(BodyPart.Neck, 8f, false), "too slow");
            Assert.IsTrue(Strike.Beheads(BodyPart.Head, 20f, true));
            Assert.IsFalse(Strike.Beheads(BodyPart.Chest, 30f, true));
            Assert.IsTrue(Edge.GoesOnToTheHead(Strokes.Leap, false, true, false), "through the shoulder on to the neck");
            Assert.IsFalse(Edge.GoesOnToTheHead(Strokes.Leap, true, true, false), "never a child");
            Assert.IsFalse(Edge.GoesOnToTheHead(0, false, true, false));
        }

        [Test]
        public void EnoughBlowsKnockHimDownAndHeGetsUpAgainAndRuns()
        {
            PersonHealth man = Man(3);
            Assert.AreEqual(Harm.Reels, man.Beat(BodyPart.Chest, 60f, true));
            Assert.AreEqual(Harm.Falls, man.Beat(BodyPart.Chest, 60f, true));
            Assert.IsTrue(man.Down);
            Assert.AreEqual(Harm.None, man.Beat(BodyPart.Chest, 60f, true), "nobody is beaten who lies there");
            float lay = 0f;
            Rising now = Rising.Lies;
            bool gotUp = false;
            for (; now != Rising.Stands && lay < 60f; lay += 0.05f)
            {
                now = man.Lie(0.05f, 1.5f);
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
            Assert.AreEqual(Harm.StepsAside, Man().RunInto(1f, BodyPart.Head), "it grazes him");
            Assert.AreEqual(Harm.Falls, Man().RunInto(8f, BodyPart.Chest));
            Assert.AreEqual(Harm.Falls, Man().RunInto(12f, BodyPart.Leg), "43 km/h at his legs");
            Assert.AreEqual(Harm.Dies, Man().RunInto(12f, BodyPart.Chest), "the same with the bonnet at his chest");
            Assert.AreEqual(Harm.Dies, Man().RunInto(9f, BodyPart.Head), "and the front of a bus takes less");
            Assert.AreEqual(BodyPart.Leg, Strike.AtHeight(0.3f));
            Assert.AreEqual(BodyPart.Chest, Strike.AtHeight(0.7f));
            Assert.AreEqual(BodyPart.Head, Strike.AtHeight(0.95f));
        }

        [Test]
        public void ABlowToTheHeadCountsMoreThanOneToTheArm()
        {
            PersonHealth head = Man();
            head.Beat(BodyPart.Head, 42f, true);
            Assert.AreEqual(Harm.Falls, head.Beat(BodyPart.Head, 24f, true));
            PersonHealth arm = Man();
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(Harm.Reels, arm.Beat(BodyPart.Arm, 42f, true));
            }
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
                if (PersonHealth.IsBrave(false, false, false, false, voice))
                {
                    brave++;
                }

                Assert.IsFalse(PersonHealth.IsBrave(false, false, true, false, voice), "a woman");
                Assert.IsFalse(PersonHealth.IsBrave(false, false, false, true, voice), "an old man");
                Assert.IsTrue(PersonHealth.IsBrave(false, true, false, false, voice), "a constable");
            }

            Assert.AreEqual(40, brave);
        }
    }
}
