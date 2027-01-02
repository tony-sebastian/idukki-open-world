using System.Numerics;
using Idukki.Rules.Combat;
using NUnit.Framework;
using OpenWorld.Rules;
using OpenWorld.Rules.Combat;

namespace Idukki.Tests
{
    /// <summary>The urumi's blade and how it is swung (Rules/Combat: SteelRibbon, UrumiForm).</summary>
    public sealed class SteelRibbonTests
    {
        const float Dt = 1f / 60f;

        static BladeGrip Hand(float turns)
        {
            UrumiPose pose = UrumiForm.Whirl(turns);
            Vector3 edge = (Vector3.UnitY + 0.3f * Vector3.UnitX).Across(pose.Way).Unit();
            return new BladeGrip
            {
                At = new Vector3(0f, 1.4f, 0f) + pose.Hand,
                Way = pose.Way,
                Edge = edge,
            };
        }

        static SteelRibbon Whirled(float seconds, BladePost? post = null)
        {
            var blade = new SteelRibbon();
            blade.Begin(Hand(0f));
            for (float t = 0f; t < seconds; t += Dt)
            {
                blade.Posts.Clear();
                if (post is { } one)
                {
                    blade.Posts.Add(one);
                }

                blade.Move(Hand(t * UrumiForm.Best.Rate), Dt);
                if (blade.Hits.Count > 0)
                {
                    return blade;
                }
            }

            return blade;
        }

        static float Length(SteelRibbon blade)
        {
            float length = 0f;
            for (int i = 1; i < SteelRibbon.Nodes; i++)
            {
                length += Vector3.Distance(blade.At[i], blade.At[i - 1]);
            }

            return length;
        }

        [Test]
        public void Let_go_it_hangs_and_does_not_stretch()
        {
            var blade = new SteelRibbon();
            blade.Begin(
                new BladeGrip
                {
                    At = new Vector3(0f, 3f, 0f),
                    Way = -Vector3.UnitY,
                    Edge = Vector3.UnitX,
                }
            );
            Assert.AreEqual(SteelRibbon.Length, Length(blade), 0.002f);
            Assert.AreEqual(3f - SteelRibbon.Length, blade.At[SteelRibbon.Nodes - 1].Y, 0.02f);
        }

        [Test]
        public void Whirled_it_is_fast_open_and_as_long_as_before()
        {
            SteelRibbon blade = Whirled(2f);
            Assert.AreEqual(SteelRibbon.Length, Length(blade), 0.01f);
            Assert.Greater(blade.TipSpeed, 6f);
            Assert.Greater(Vector3.Distance(blade.At[0], blade.At[SteelRibbon.Nodes - 1]), 0.6f);
        }

        [Test]
        public void It_cuts_only_who_can_be_cut([Values(0, -1)] int man)
        {
            var low = new Vector3(0.9f, 0f, 0.3f);
            var post = new BladePost
            {
                A = low,
                B = low + Vector3.UnitY * 1.6f,
                A0 = low,
                B0 = low + Vector3.UnitY * 1.6f,
                Radius = 0.2f,
                Man = man,
            };
            Assert.AreEqual(man >= 0, Whirled(3f, post).Hits.Count > 0);
        }

        [Test]
        public void It_does_not_go_through_the_ground()
        {
            var blade = new SteelRibbon();
            blade.Begin(
                new BladeGrip
                {
                    At = new Vector3(0f, 0.8f, 0f),
                    Way = Vector3.UnitZ,
                    Edge = Vector3.UnitX,
                }
            );
            for (int i = 0; i < SteelRibbon.Nodes; i++)
            {
                Assert.GreaterOrEqual(blade.At[i].Y, -0.002f);
            }
        }

        [Test]
        public void Each_stroke_begins_where_the_one_before_it_ended()
        {
            Assert.Less(Vector3.Distance(UrumiForm.Stroke(0, UrumiForm.Lasts[0]).Hand, UrumiForm.Stroke(1, 0f).Hand), 0.001f);
            Assert.Less(Vector3.Distance(UrumiForm.Stroke(1, UrumiForm.Lasts[1]).Hand, UrumiForm.Stroke(2, 0f).Hand), 0.001f);
        }

        [Test]
        public void In_the_leap_he_goes_once_round_and_comes_down()
        {
            UrumiPose end = UrumiForm.Stroke(2, UrumiForm.Lasts[2]);
            Assert.AreEqual(360f, end.Turn, 0.01f);
            Assert.AreEqual(0f, end.Lift, 0.001f);
            Assert.Greater(UrumiForm.Stroke(2, 0.57f).Lift, 0.15f);
        }

        [Test]
        public void Directions_turn_evenly_and_also_straight_back()
        {
            Assert.AreEqual(
                0f,
                (Directions.Turning(Vector3.UnitX, Vector3.UnitZ, 0.5f) - (Vector3.UnitX + Vector3.UnitZ).Unit()).Length(),
                1e-5f
            );
            Assert.AreEqual(1f, Directions.Turning(Vector3.UnitX, -Vector3.UnitX, 0.5f).Length(), 1e-4f);
            Assert.AreEqual(0f, Vector3.Dot(Directions.Turning(Vector3.UnitX, -Vector3.UnitX, 0.5f), Vector3.UnitX), 1e-3f);
        }
    }
}
