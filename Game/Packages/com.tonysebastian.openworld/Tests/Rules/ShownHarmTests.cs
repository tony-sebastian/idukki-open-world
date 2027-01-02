using System;
using NUnit.Framework;
using OpenWorld.Rules.People;

namespace OpenWorld.Tests
{
    /// <summary>What it looks like when somebody is struck follows from where and from which side.</summary>
    public sealed class ShownHarmTests
    {
        [Test]
        public void TheSideIsTakenFromTheWayHeFaces()
        {
            Assert.AreEqual(CameFrom.Front, ShownHarm.Side(20f));
            Assert.AreEqual(CameFrom.Right, ShownHarm.Side(90f));
            Assert.AreEqual(CameFrom.Left, ShownHarm.Side(-90f));
            Assert.AreEqual(CameFrom.Back, ShownHarm.Side(180f));
            Assert.AreEqual(CameFrom.Back, ShownHarm.Side(-140f));
        }

        [Test]
        public void EveryPartIsTakenInItsOwnWay()
        {
            Assert.AreEqual(Taken.HitHead, ShownHarm.Staggers(BodyPart.Head, CameFrom.Front, false));
            Assert.AreEqual(Taken.HitHeadLeft, ShownHarm.Staggers(BodyPart.Head, CameFrom.Left, false));
            Assert.AreEqual(Taken.HitBelly, ShownHarm.Staggers(BodyPart.Belly, CameFrom.Front, false));
            Assert.AreEqual(
                Taken.HitBellyHard,
                ShownHarm.Staggers(BodyPart.Belly, CameFrom.Front, true),
                "cut there he goes down on his knees"
            );
            Assert.AreEqual(Taken.HitChest, ShownHarm.Staggers(BodyPart.Chest, CameFrom.Front, true));
            Assert.AreEqual(Taken.HitRight, ShownHarm.Staggers(BodyPart.Arm, CameFrom.Right, true));
            Assert.AreEqual(Taken.HitBack, ShownHarm.Staggers(BodyPart.Head, CameFrom.Back, false));
            Assert.AreEqual(Taken.FallLeg, ShownHarm.Falls(BodyPart.Leg, CameFrom.Front));
            Assert.AreEqual(Taken.DieBelly, ShownHarm.Dies(BodyPart.Belly, CameFrom.Left));
        }

        [Test]
        public void StruckFromBehindHeFallsOnHisFaceAndGetsUpFromIt()
        {
            foreach (BodyPart part in Enum.GetValues(typeof(BodyPart)))
            {
                Assert.AreEqual(Taken.RiseFront, ShownHarm.Rises(ShownHarm.Falls(part, CameFrom.Back)));
                Assert.AreEqual(Taken.RiseBack, ShownHarm.Rises(ShownHarm.Falls(part, CameFrom.Front)));
                Assert.AreEqual(Taken.DieForward, ShownHarm.Dies(part, CameFrom.Back));
            }

            Assert.AreEqual(Taken.RiseBack, ShownHarm.Rises(ShownHarm.ByAVehicle(CameFrom.Left, 8f, false)));
            Assert.AreEqual(Taken.DieThrown, ShownHarm.ByAVehicle(CameFrom.Front, 15f, true));
            Assert.AreEqual(Taken.ThrownForward, ShownHarm.ByAVehicle(CameFrom.Back, 8f, false));
            Assert.AreEqual(Taken.FallLeg, ShownHarm.ByAVehicle(CameFrom.Front, 3f, false), "slowly it only takes his legs away");
        }

        [Test]
        public void AWoundedLegLimpsAndAWoundedArmIsHeld()
        {
            var man = new PersonHealth(false, false, 0);
            Assert.AreEqual(Goes.Well, man.Goes);
            man.Cut(BodyPart.Arm, 12f, false, true);
            Assert.AreEqual(Goes.HoldsHisArm, man.Goes);
            man.Cut(BodyPart.Leg, 9f, false, true);
            Assert.AreEqual(Goes.Limps, man.Goes, "the leg counts first");
            Assert.Less(ShownHarm.FastestWhen(Goes.Limps), ShownHarm.FastestWhen(Goes.HoldsHisArm));

            var struck = new PersonHealth(false, false, 0);
            struck.Beat(BodyPart.Leg, 20f, true);
            Assert.AreEqual(Goes.Well, struck.Goes, "a fist breaks nothing");
            struck.RunInto(6f, BodyPart.Leg);
            Assert.AreEqual(Goes.Limps, struck.Goes);

            var child = new PersonHealth(true, false, 0);
            child.Cut(BodyPart.Leg, 20f, false, false);
            child.RunInto(20f, BodyPart.Leg);
            Assert.AreEqual(Goes.Well, child.Goes, "a child is never hurt");
        }
    }
}
