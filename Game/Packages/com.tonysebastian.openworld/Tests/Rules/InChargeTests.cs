using NUnit.Framework;
using OpenWorld.Rules.OnFoot;

namespace OpenWorld.Tests
{
    /// <summary>Who is switched on, at the wheel and on foot (Rules/OnFoot/InCharge).</summary>
    public sealed class InChargeTests
    {
        [Test]
        public void At_the_wheel_the_vehicle_answers_and_his_legs_do_not()
        {
            var now = new InCharge(true, false, false);
            Assert.IsTrue(now.Wheel);
            Assert.IsTrue(now.RoadCamera);
            Assert.IsFalse(now.Legs);
            Assert.IsFalse(now.FootCamera);
            Assert.IsFalse(now.Body, "the vehicle takes up the space");
        }

        [Test]
        public void On_foot_his_legs_answer_and_the_vehicle_does_not()
        {
            var now = new InCharge(false, false, false);
            Assert.IsTrue(now.Legs);
            Assert.IsTrue(now.FootCamera);
            Assert.IsTrue(now.Body);
            Assert.IsFalse(now.Wheel);
            Assert.IsFalse(now.RoadCamera);
        }

        [Test]
        public void Knocked_out_he_is_seen_and_does_nothing([Values] bool driving)
        {
            var now = new InCharge(driving, false, true);
            Assert.IsFalse(now.Wheel);
            Assert.IsFalse(now.Legs);
            Assert.IsTrue(now.RoadCamera || now.FootCamera, "somebody still looks at him");
        }

        [Test]
        public void In_god_mode_neither_camera_nor_controls_are_his([Values] bool driving, [Values] bool down)
        {
            var now = new InCharge(driving, true, down);
            Assert.IsFalse(now.Wheel || now.Legs || now.RoadCamera || now.FootCamera);
            Assert.AreEqual(!driving, now.Body, "he stays where he is, and solid");
        }

        [Test]
        public void Never_both_at_once([Values] bool driving, [Values] bool suspended, [Values] bool down)
        {
            var now = new InCharge(driving, suspended, down);
            Assert.IsFalse(now.Wheel && now.Legs);
            Assert.IsFalse(now.RoadCamera && now.FootCamera);
        }

        [Test]
        public void TheKeyToGetInOrOutIsHeardOnlyByAManWhoIsFreeForIt()
        {
            Assert.IsTrue(InCharge.MayGetInOrOut(false, false, false, false));
            Assert.IsFalse(InCharge.MayGetInOrOut(true, false, false, false), "the player is suspended");
            Assert.IsFalse(InCharge.MayGetInOrOut(false, true, false, false), "a menu is open");
            Assert.IsFalse(InCharge.MayGetInOrOut(false, false, true, false), "he is down");
            Assert.IsFalse(InCharge.MayGetInOrOut(false, false, false, true), "he pushes a vehicle upright");
        }
    }
}
