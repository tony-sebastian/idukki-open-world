using Idukki.Rules.Nature;
using Idukki.Rules.World;
using NUnit.Framework;
using OpenWorld.Rules.Water;
using OpenWorld.Rules.World;

namespace Idukki.Tests
{
    /// <summary>Who is heard in the hills, how a drummer's hand goes, and when fish flee.</summary>
    public sealed class HillsAndDrumsTests
    {
        [Test]
        public void By_night_insects_never_stop_and_by_day_they_only_visit()
        {
            float night = HillsChorus.Night(-20f);
            float day = HillsChorus.Night(30f);
            Assert.AreEqual(1f, night);
            Assert.AreEqual(0f, day);
            Assert.IsTrue(HillsChorus.InsectsAreOut(0f, night));
            Assert.Greater(HillsChorus.Insects(0f, night, 0f), 0f);
            Assert.IsFalse(HillsChorus.InsectsAreOut(0f, day));
            Assert.IsTrue(HillsChorus.InsectsAreOut(0.5f, day));
        }

        [Test]
        public void Birds_are_silent_in_the_rain_and_asleep_at_night_but_for_the_owlet()
        {
            Assert.IsTrue(HillsChorus.Calls("barbet", 0f, 0f, 0.9f));
            Assert.IsFalse(HillsChorus.Calls("barbet", 0.6f, 0f, 0.9f));
            Assert.IsFalse(HillsChorus.Calls("barbet", 0f, 1f, 0f));
            Assert.IsTrue(HillsChorus.Calls("owlet", 0f, 1f, 0.9f));
            Assert.IsFalse(HillsChorus.Calls("owlet", 0.6f, 1f, 0.9f), "nor does the owlet in the rain");
            Assert.IsTrue(HillsChorus.Calls("koel", 0f, 1f, 0.1f));
            Assert.IsFalse(HillsChorus.Calls("koel", 0f, 1f, 0.9f));
        }

        [Test]
        public void The_hand_is_down_on_the_beat_and_up_between()
        {
            Assert.AreEqual(0f, DrummersHand.Height(new Stroke(0f, 0.4f, 1f)), 1e-3f);
            Assert.AreEqual(0f, DrummersHand.Height(new Stroke(0.4f, 0f, 1f)), 1e-3f);
            Assert.Greater(DrummersHand.Height(new Stroke(0.2f, 0.2f, 1f)), 0.1f);
        }

        [Test]
        public void With_less_time_it_goes_less_high_and_never_by_no_number([Values(0f, 0.01f, 0.05f, 0.3f, 2f)] float gap)
        {
            float quick = DrummersHand.Height(new Stroke(gap * 0.5f, gap * 0.5f, 1f));
            Assert.IsFalse(float.IsNaN(quick));
            Assert.LessOrEqual(quick, 0.17f + 1e-5f);
            Assert.LessOrEqual(quick, System.Math.Max(0.05f, gap) * 0.55f + 1e-5f);
        }

        [Test]
        public void A_hard_stroke_rings_for_a_moment()
        {
            Assert.AreEqual(1f, DrummersHand.Rings(new Stroke(0f, 1f, 1f)));
            Assert.AreEqual(0f, DrummersHand.Rings(new Stroke(0.3f, 1f, 1f)));
        }

        [Test]
        public void Fish_flee_the_harder_the_nearer_and_faster_than_they_swim()
        {
            Assert.IsFalse(FishFright.Flees(4f));
            Assert.IsTrue(FishFright.Flees(3f));
            Assert.Greater(FishFright.Away(1f), FishFright.Away(3f));
            Assert.Greater(FishFright.Fastest(true), FishFright.Fastest(false));
            Assert.Greater(FishFright.Tail(3f, 0.5f), FishFright.Tail(0.2f, 0.5f));
        }
    }
}
