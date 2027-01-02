using NUnit.Framework;
using OpenWorld.Rules.People;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    /// <summary>A living face (Rules/People/LivingFace), and a vehicle set on its wheels again (Rules/Vehicles/SettingUpright).</summary>
    public sealed class FaceAndRightingTests
    {
        const float Dt = 1f / 60f;

        [Test]
        public void He_blinks_ten_to_thirty_times_a_minute_and_opens_his_eyes_again([Values(1, 7, 12345)] int who)
        {
            var face = new LivingFace(who);
            int blinks = 0;
            int shut = 0;
            float before = 0f;
            for (float t = 0f; t < 120f; t += Dt)
            {
                face.Step(0f, 0f, Dt);
                if (face.Lids >= 1f && before < 1f)
                {
                    blinks++;
                }

                if (face.Lids > 0f)
                {
                    shut++;
                }

                before = face.Lids;
            }

            Assert.That(blinks, Is.InRange(20, 60), "in two minutes");
            Assert.Less(shut * Dt, 18f, "mostly open");
        }

        [Test]
        public void His_mood_comes_into_his_face_and_goes()
        {
            var face = new LivingFace(3);
            for (int i = 0; i < 60; i++)
            {
                face.Step(0f, 1f, Dt);
            }

            Assert.AreEqual(1f, face.Glad);
            Assert.AreEqual(0f, face.Afraid);
            for (int i = 0; i < 60; i++)
            {
                face.Step(0f, -1f, Dt);
            }

            Assert.AreEqual(0f, face.Glad);
            Assert.AreEqual(1f, face.Afraid);
        }

        [Test]
        public void His_mouth_stops_between_words()
        {
            Assert.AreEqual(0f, LivingFace.Syllables(1f, 0.5f, 0.1f));
            float widest = 0f;
            for (float t = 0f; t < 1f; t += Dt)
            {
                widest = System.Math.Max(widest, LivingFace.Syllables(t, 0.5f, 0.9f));
            }

            Assert.Greater(widest, 0.9f);
        }

        [Test]
        public void Only_what_lies_still_and_far_over_is_pushed()
        {
            Assert.IsTrue(SettingUpright.Overturned(0f, 0f));
            Assert.IsFalse(SettingUpright.Overturned(0.9f, 0f), "it stands");
            Assert.IsFalse(SettingUpright.Overturned(0f, 20f), "it still slides");
        }

        [Test]
        public void Hard_to_get_moving_and_over_at_the_end()
        {
            Assert.AreEqual(0f, SettingUpright.Done(0f));
            Assert.AreEqual(1f, SettingUpright.Done(1f), 1e-5f);
            Assert.Less(SettingUpright.Done(0.25f), 0.1f);
        }

        [Test]
        public void From_its_roof_it_goes_away_from_him_and_from_its_side_the_shorter_way()
        {
            Assert.AreEqual(-90f, SettingUpright.Turn(-90f, true));
            Assert.AreEqual(180f, SettingUpright.Turn(-178f, true));
            Assert.AreEqual(-180f, SettingUpright.Turn(178f, false));
        }
    }
}
