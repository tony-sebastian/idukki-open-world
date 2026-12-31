using Idukki.Rules.Water;
using NUnit.Framework;

namespace Idukki.Tests
{
    /// <summary>How a crocodile gets about and which places suit it (Rules/Water: CrocodileGait, CrocodilePlaces).</summary>
    public sealed class CrocodileGaitTests
    {
        const float Dt = 0.02f;

        [Test]
        public void It_turns_the_shorter_way_round_and_bends_into_the_turn()
        {
            var it = new CrocodileGait(350f, 0f);
            for (int i = 0; i < 25; i++)
            {
                it.Turn(20f, 40f, Dt);
            }

            Assert.AreEqual(370f, it.Heading, 0.01f, "over the north, not back round the south");
            Assert.Greater(it.Bend, 3f);
            for (int i = 0; i < 300; i++)
            {
                it.Turn(null, 40f, Dt);
            }

            Assert.AreEqual(370f, it.Heading, 0.01f);
            Assert.AreEqual(0f, it.Bend, 0.1f, "straight again");
        }

        [Test]
        public void It_goes_under_slowly_and_never_through_the_bed()
        {
            var it = new CrocodileGait(0f, CrocodileMind.EyesOut);
            float at = 10f - CrocodileMind.EyesOut;
            at = it.Rise(at, 5f, 10f, 1.5f, 0.45f, Dt);
            Assert.Greater(at, 9.7f, "not at once");
            for (int i = 0; i < 400; i++)
            {
                at = it.Rise(at, 5f, 10f, 1.5f, 0.45f, Dt);
            }

            Assert.AreEqual(8.5f, at, 0.001f);
            Assert.AreEqual(0f, it.Dry);
            for (int i = 0; i < 400; i++)
            {
                at = it.Rise(at, 9f, 10f, 1.5f, 0.45f, Dt);
            }

            Assert.AreEqual(9f, at, 0.001f, "on the bed");
            Assert.AreEqual(1f, it.Dry, "with its weight on it");
        }

        [Test]
        public void On_land_it_lies_on_the_ground_and_comes_back_with_its_eyes_out()
        {
            var it = new CrocodileGait(0f, 1.5f);
            float at = it.Rise(8f, 8f, null, 1.5f, 0.45f, Dt);
            Assert.AreEqual(8f, at);
            Assert.AreEqual(CrocodileMind.EyesOut, it.Depth);
        }

        [Test]
        public void Put_far_off_it_is_there_at_once()
        {
            Assert.AreEqual(20f, new CrocodileGait(0f, 0f).Rise(8f, 20f, null, 0f, 1f, Dt));
        }

        [Test]
        public void A_bank_is_just_above_the_water_and_flat()
        {
            Assert.IsTrue(CrocodilePlaces.IsABank(0.3f, 0.1f));
            Assert.IsFalse(CrocodilePlaces.IsABank(-0.1f, 0.1f), "under water");
            Assert.IsFalse(CrocodilePlaces.IsABank(0.9f, 0.1f), "too high to climb");
            Assert.IsFalse(CrocodilePlaces.IsABank(0.3f, 0.5f), "too steep");
        }

        [Test]
        public void It_runs_aground_only_where_it_means_to_swim()
        {
            Assert.IsTrue(CrocodilePlaces.RunsAground(CrocodileMood.Stalking, false));
            Assert.IsFalse(CrocodilePlaces.RunsAground(CrocodileMood.Stalking, true));
            Assert.IsFalse(CrocodilePlaces.RunsAground(CrocodileMood.Walking, false));
            Assert.IsFalse(CrocodilePlaces.RunsAground(CrocodileMood.Basking, false));
            Assert.Less(CrocodilePlaces.FloatsFrom(CrocodileMood.Walking), CrocodilePlaces.FloatsFrom(CrocodileMood.Drifting));
        }

        [Test]
        public void It_leaves_away_from_him_and_not_past_his_legs()
        {
            Assert.IsNull(CrocodilePlaces.WayOut(0f, 20f, 0f, 5f), "no water that way");
            Assert.Greater(CrocodilePlaces.WayOut(15f, 15f, 0f, 5f), CrocodilePlaces.WayOut(15f, 5f, 0f, 5f));
            Assert.Greater(CrocodilePlaces.WayOut(15f, 15f, 0f, 5f), CrocodilePlaces.WayOut(15f, 15f, 180f, 5f), "with less turning");
            Assert.Greater(CrocodilePlaces.WayOut(15f, 13f, 0f, 5f), CrocodilePlaces.WayOut(15f, 15f, 0f, 0.5f), "not through him");
        }
    }
}
