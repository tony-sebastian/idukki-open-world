using Idukki.Rules.Vehicles;
using NUnit.Framework;

namespace Idukki.Tests.Editor
{
    /// <summary>A vehicle's lamps: code tests, no engine.</summary>
    public sealed class LampsRulesTests
    {
        [Test]
        public void TheyComeOnAtDuskWithSomebodyInItAndGoOffInTheMorningWithoutFlickering()
        {
            var lamps = new Lamps();
            Assert.IsFalse(lamps.Step(0.1f, false, false, true), "day");
            Assert.IsFalse(lamps.Step(0.30f, false, false, true), "not yet");
            Assert.IsTrue(lamps.Step(0.36f, false, false, true), "dusk");
            Assert.IsTrue(lamps.Step(0.30f, false, false, true), "a shade lighter does not put them out again");
            Assert.IsFalse(lamps.Step(0.24f, false, false, true), "morning");
            Assert.IsFalse(new Lamps().Step(1f, false, false, false), "nobody in it: dark");
        }

        [Test]
        public void TheDriversSwitchHoldsUntilDuskOrDawnComesRound()
        {
            var lamps = new Lamps();
            Assert.IsTrue(lamps.Step(0.1f, true, false, true), "switched on by day");
            Assert.IsTrue(lamps.Step(0.1f, false, false, true), "they stay on");
            Assert.IsFalse(lamps.Step(0.1f, true, false, true), "switched off again");
            Assert.IsTrue(lamps.Step(0.1f, true, false, true));
            Assert.IsTrue(lamps.Step(0.5f, false, false, true), "dusk: on anyway, and his switch is forgotten");
            Assert.IsFalse(lamps.Step(0.5f, true, false, true), "switched off at night");
            Assert.IsFalse(lamps.Step(0.9f, false, false, true), "they stay off all night");
            Assert.IsFalse(lamps.Step(0.1f, false, false, true), "morning");
            Assert.IsTrue(lamps.Step(0.5f, false, false, true), "and the next dusk they come on by themselves again");
        }

        [Test]
        public void AWreckOrADrownedVehicleHasNoLamps()
        {
            var lamps = new Lamps();
            Assert.IsFalse(lamps.Step(1f, false, true, true));
            Assert.IsFalse(lamps.Step(1f, true, true, true), "the switch does nothing");
            Assert.AreEqual(0f, Lamps.Tail(false, true, true, true), "no brake light either");
        }

        [Test]
        public void TheTailLampsAreDimWithTheLampsOnAndBrightUnderTheBrake()
        {
            Assert.AreEqual(0.35f, Lamps.Tail(true, false, true, false));
            Assert.AreEqual(1f, Lamps.Tail(true, true, true, false));
            Assert.AreEqual(0.8f, Lamps.Tail(false, true, true, false), "the brake shows by day");
            Assert.AreEqual(0f, Lamps.Tail(false, false, true, false));
            Assert.AreEqual(0f, Lamps.Tail(false, true, false, false), "nobody's foot is on it");
        }

        [Test]
        public void OnlyTheNearestFewBeamsAreLitAndFewerOnAWeakMachine()
        {
            Assert.AreEqual(0.25f, Lamps.Beam(0f));
            Assert.AreEqual(1f, Lamps.Beam(1f));
            Assert.Less(Lamps.MostBeams(0), Lamps.MostBeams(4));
            Assert.AreEqual(Lamps.MostBeams(4), Lamps.MostBeams(9), "a level it does not know is the highest");
            Assert.AreEqual(Lamps.MostBeams(0), Lamps.MostBeams(-1));
            int most = Lamps.MostBeams(2);
            Assert.IsTrue(Lamps.BeamLit(40f, most - 1, most));
            Assert.IsFalse(Lamps.BeamLit(40f, most, most), "enough nearer ones are lit already");
            Assert.IsFalse(Lamps.BeamLit(Lamps.BeamSeenWithin + 1f, 0, most), "too far to matter");
        }
    }
}
