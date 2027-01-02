using System;
using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.Water;

namespace OpenWorld.Tests
{
    /// <summary>What water does to a vehicle (Rules/Water: Hull, DrownedEngine, IntoTheWater).</summary>
    public sealed class HullTests
    {
        const float Dt = 0.02f;
        const float Gravity = 9.81f;

        static readonly Vector3 Size = new Vector3(1.5f, 0.85f, 3.5f);

        static Hull Jeep() => new Hull(Size, new Vector3(0f, -0.05f, 0f), 14f);

        [Test]
        public void Its_eight_parts_lie_evenly_about_its_middle()
        {
            Hull hull = Jeep();
            Vector3 sum = Vector3.Zero;
            var seen = new System.Collections.Generic.HashSet<Vector3>();
            for (int i = 0; i < Hull.Parts; i++)
            {
                sum += hull.Part(i);
                seen.Add(hull.Part(i));
            }

            Assert.AreEqual(Hull.Parts, seen.Count, "no two in one place");
            Assert.AreEqual(0f, (sum / Hull.Parts - new Vector3(0f, -0.05f, 0f)).Length(), 1e-5f);
        }

        [Test]
        public void It_floats_at_first_and_full_it_sinks()
        {
            Hull hull = Jeep();
            float weight = 1385f * Gravity;
            Assert.Greater(hull.Lift(1f, Gravity) * Hull.Parts, weight);
            for (float t = 0f; t < 20f; t += Dt)
            {
                hull.Fill(1f, Dt);
            }

            Assert.AreEqual(1f, hull.Flooded);
            Assert.Less(hull.Lift(1f, Gravity) * Hull.Parts, weight);
        }

        [Test]
        public void In_deep_water_it_goes_down_within_three_seconds_and_in_a_ford_it_stays_dry()
        {
            var open = new Hull(Size, new Vector3(0f, -0.05f, 0f), 2.2f);
            for (float t = 0f; t < 30f; t += Dt)
            {
                open.Fill(0.17f, Dt);
            }

            Assert.AreEqual(0f, open.Flooded, "a ford");
            for (float t = 0f; t < 3f; t += Dt)
            {
                open.Fill(0.45f, Dt);
            }

            Assert.Less(open.Lift(1f, Gravity) * Hull.Parts, 1385f * Gravity, "it sinks");
        }

        [Test]
        public void Out_of_the_water_it_runs_dry()
        {
            Hull hull = Jeep();
            for (float t = 0f; t < 20f; t += Dt)
            {
                hull.Fill(1f, Dt);
            }

            for (float t = 0f; t < 5.1f; t += Dt)
            {
                hull.Fill(0f, Dt);
            }

            Assert.AreEqual(0f, hull.Flooded);
        }

        [Test]
        public void Half_way_down_a_part_is_half_under()
        {
            Hull hull = Jeep();
            Assert.AreEqual(0.5f, hull.Under(0f), 1e-5f);
            Assert.AreEqual(0f, hull.Under(-1f));
            Assert.AreEqual(1f, hull.Under(1f));
        }

        [Test]
        public void The_water_holds_it_back_and_broadside_more()
        {
            Hull hull = Jeep();
            Vector3 ahead = hull.Drag(new Vector3(0f, 0f, 1f), 1f, 1385f, Dt);
            Vector3 aside = hull.Drag(new Vector3(1f, 0f, 0f), 1f, 1385f, Dt);
            Assert.Less(ahead.Z, 0f, "against the way it goes");
            Assert.Greater(MathF.Abs(aside.X), MathF.Abs(ahead.Z));
        }

        [Test]
        public void It_is_never_thrown_back_the_way_it_came([Values(0.5f, 5f, 25f)] float speed)
        {
            float mass = 437f / Hull.Parts;
            float slower = MathF.Abs(Jeep().Drag(new Vector3(speed, 0f, 0f), 1f, 437f, Dt).X) / mass * Dt;
            Assert.LessOrEqual(slower, speed * 0.23f);
        }

        [Test]
        public void The_engine_drowns_after_a_gulp_and_comes_back_when_it_has_stood_dry()
        {
            var engine = new DrownedEngine();
            engine.Step(true, 0.2f);
            Assert.IsFalse(engine.Drowned, "a wave over it");
            engine.Step(true, 0.2f);
            Assert.IsTrue(engine.Drowned);
            engine.Step(false, 3f);
            engine.Step(true, 0.1f);
            engine.Step(false, 3f);
            Assert.IsTrue(engine.Drowned, "wet again in between: from the beginning");
            engine.Step(false, 1.1f);
            Assert.IsFalse(engine.Drowned);
        }

        [Test]
        public void It_splashes_once_when_it_goes_in_and_not_when_it_creeps_in()
        {
            var entry = new IntoTheWater();
            Assert.IsTrue(entry.GoesIn(0.1f, 8f, Dt, out bool splashes));
            Assert.IsTrue(splashes);
            Assert.IsTrue(entry.GoesIn(0.3f, 8f, Dt, out splashes));
            Assert.IsFalse(splashes, "not again at once");
            Assert.IsFalse(entry.GoesIn(0.32f, 8f, 1f, out _));
            Assert.IsTrue(new IntoTheWater().GoesIn(0.1f, 0.5f, Dt, out splashes));
            Assert.IsFalse(splashes, "slowly");
        }

        [Test]
        public void Lifted_out_and_driven_in_again_it_splashes_again()
        {
            var entry = new IntoTheWater();
            entry.GoesIn(0.9f, 8f, Dt, out _);
            entry.IsOut(1f);
            Assert.IsTrue(entry.GoesIn(0.1f, 8f, Dt, out bool splashes));
            Assert.IsTrue(splashes);
        }
    }
}
