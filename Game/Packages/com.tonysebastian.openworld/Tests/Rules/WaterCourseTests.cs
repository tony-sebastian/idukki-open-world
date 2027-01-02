using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.Water;

namespace OpenWorld.Tests
{
    /// <summary>Where water is, how high it lies and how it runs (Rules/Water/WaterCourse).</summary>
    public sealed class WaterCourseTests
    {
        // A straight river along z, four metres to either side, falling by so much a metre.
        static WaterCourse River(float fall)
        {
            var points = new Vector4[60];
            for (int i = 0; i < points.Length; i++)
            {
                points[i] = new Vector4(0f, 100f - fall * i * 2f, i * 2f, 4f);
            }

            return new WaterCourse(points);
        }

        [Test]
        public void It_is_wet_as_far_as_it_is_wide()
        {
            Assert.IsNotNull(River(0.01f).At(3.9f, 60f));
            Assert.IsNull(River(0.01f).At(4.1f, 60f));
            Assert.IsNull(River(0.01f).At(0f, 500f));
        }

        [Test]
        public void Between_two_points_the_surface_lies_between_them()
        {
            Assert.AreEqual(100f - 0.05f * 61f, River(0.05f).At(0f, 61f).Value.Surface, 1e-3f);
        }

        [Test]
        public void It_runs_downhill_faster_in_the_middle_than_at_the_bank_and_a_lake_stands()
        {
            WaterHere middle = River(0.02f).At(0f, 60f).Value;
            WaterHere bank = River(0.02f).At(3.8f, 60f).Value;
            Assert.Greater(middle.Flow.Y, 0.5f);
            Assert.AreEqual(0f, middle.Flow.X, 1e-4f);
            Assert.Greater(middle.Flow.Length(), bank.Flow.Length() * 2f);
            Assert.AreEqual(0f, River(0f).At(0f, 60f).Value.Flow.Length());
        }

        [Test]
        public void A_wide_river_and_a_brook_run_as_they_are_known_to()
        {
            Assert.AreEqual(1.2f, WaterCourse.Speed(1f / 500f, 12f), 0.15f);
            Assert.AreEqual(3f, WaterCourse.Speed(0.1f, 1f), 0.25f);
        }

        [Test]
        public void Its_points_round_a_place_are_found_with_their_slope()
        {
            int found = 0;
            WaterCourse river = River(0.03f);
            river.Around(0f, 60f, 20f, i =>
            {
                found++;
                if (i > 2 && i < 57)
                {
                    Assert.AreEqual(0.03f, river.Slope(i), 1e-4f);
                }
            });
            Assert.Greater(found, 15);
        }
    }
}
