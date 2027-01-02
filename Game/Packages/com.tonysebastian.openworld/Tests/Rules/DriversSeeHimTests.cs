using System.Linq;
using System.Numerics;
using NUnit.Framework;
using OpenWorld.Rules.OnFoot;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    /// <summary>What drivers do when he is in their way (N56).</summary>
    public sealed class DriversSeeHimTests
    {
        const float Dt = 0.05f;

        static void Stands(Patience he, float seconds, float clear)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                he.Step(Dt, clear, false, 0f, 0f, 9f);
            }
        }

        static int Impatient() => Enumerable.Range(1, 99).First(n => Temper.Of(n).ShovesAfter != null);

        [Test]
        public void One_driver_in_six_is_impatient_and_each_waits_twenty_to_forty_seconds()
        {
            float[] those = Enumerable
                .Range(0, 6000)
                .Select(n => Temper.Of(n).ShovesAfter)
                .Where(a => a != null)
                .Select(a => a.Value)
                .ToArray();
            Assert.That(those.Length, Is.EqualTo(1000));
            Assert.That(those.Min(), Is.GreaterThanOrEqualTo(20f));
            Assert.That(those.Max(), Is.LessThanOrEqualTo(40f));
            Assert.That(Temper.Of(Impatient(), true).ShovesAfter, Is.Null, "a bus driver never");
            Assert.That(Temper.Of(-12345).ShovesAfter ?? 20f, Is.InRange(20f, 40f));
        }

        [Test]
        public void For_somebody_on_foot_he_waits_longer_than_for_a_vehicle_and_never_shoves()
        {
            var he = new Patience(Temper.Of(Impatient())) { Somebody = true, Shovable = true };
            Stands(he, 6f, 2f);
            Assert.That(he.Passes, Is.False);
            for (int i = 0; i < 2000; i++)
            {
                he.Step(Dt, 2f, false, 0f, 0f, 9f);
                Assert.That(he.Shoves, Is.False);
            }
        }

        [Test]
        public void Nose_to_tail_he_backs_off_before_he_turns_out_but_not_onto_whoever_is_behind()
        {
            var he = new Patience();
            Stands(he, 3.3f, 2f);
            Assert.That(he.Passes && he.Backs, Is.True);
            var hemmedIn = new Patience { RoomBehind = false };
            bool backed = false;
            for (int i = 0; i < 600; i++)
            {
                hemmedIn.Step(Dt, 2f, false, 0f, 0f, 9f);
                backed |= hemmedIn.Backs;
            }

            Assert.That(backed, Is.False);
        }

        [Test]
        public void He_backs_off_at_a_walk_and_goes_past_slowly()
        {
            Assert.That(AtTheWheel.BackingOff(0f), Is.LessThan(0f));
            Assert.That(AtTheWheel.BackingOff(-1.8f), Is.Zero);
            Assert.That(AtTheWheel.BackingOff(-4f), Is.GreaterThan(0f), "too fast: he brakes");
            var he = new Patience();
            Assert.That(he.AtMost, Is.EqualTo(float.MaxValue));
            Stands(he, 6f, 3f);
            Assert.That(he.AtMost, Is.LessThan(8f));
        }

        [Test]
        public void He_does_not_turn_out_into_who_comes_the_other_way()
        {
            var he = new Patience { OtherSideFree = false };
            Stands(he, 20f, 3f);
            Assert.That(he.Passes, Is.False);
            he.OtherSideFree = true;
            Stands(he, 5f, 3f);
            Assert.That(he.Over, Is.GreaterThan(0.5f));
        }

        [Test]
        public void The_impatient_shoves_in_turns_and_the_patient_never()
        {
            Assert.That(ShovesIn(new Patience(Temper.Of(Impatient()))), Is.GreaterThan(3f).And.LessThan(30f));
            Assert.That(ShovesIn(new Patience()), Is.Zero);
        }

        [Test]
        public void Shoving_he_presses_hard_until_it_gives_way_and_never_faster_than_a_walk()
        {
            Assert.That(Temper.Pedal(0f), Is.EqualTo(1f));
            Assert.That(Temper.Pedal(Temper.ShovesAt), Is.Zero);
            var he = new Patience(Temper.Of(Impatient())) { Shovable = true, OtherSideFree = false };
            for (int i = 0; i < 2000 && !he.Shoves; i++)
            {
                he.Step(Dt, 2f, false, 0f, 0f, 9f);
            }

            Assert.That(he.Shoves, Is.True);
            for (int i = 0; i < 60; i++)
            {
                he.Step(Dt, 1f, false, 1.3f, 0f, 9f); // creeping up
            }

            Assert.That(he.Shoves, Is.True, "he does not stop where he touches it");
        }

        static float ShovesIn(Patience he)
        {
            he.Shovable = true;
            he.OtherSideFree = false; // nor can he get round it
            float shoved = 0f;
            for (float t = 0f; t < 60f; t += Dt)
            {
                he.Step(Dt, 2f, false, 0f, 0f, 9f);
                shoved += he.Shoves ? Dt : 0f;
            }

            return shoved;
        }

        [Test]
        public void He_waits_while_somebody_comes_to_his_door_but_not_for_ever()
        {
            var he = new LetsHimCome();
            Assert.That(he.Step(5f, 0f, Dt), Is.False, "far off");
            Assert.That(he.Step(1f, 6f, Dt), Is.False, "he drives");
            float waited = 0f;
            for (; waited < 60f && he.Step(1f, 0f, Dt); waited += Dt) { }
            Assert.That(waited, Is.EqualTo(LetsHimCome.WaitsFor).Within(0.2f));
            Assert.That(he.Step(1f, 0f, Dt), Is.False, "he has waited enough");
        }

        [Test]
        public void At_a_walk_a_vehicle_only_pushes_him_and_faster_it_hurts_by_its_speed()
        {
            Assert.That(Knocked.IsThrown(1.4f), Is.False);
            Assert.That(Knocked.Hurt(1.4f), Is.Zero);
            Assert.That(Knocked.Hurt(30f / 3.6f), Is.InRange(20f, 40f));
            Assert.That(Knocked.Hurt(50f / 3.6f), Is.InRange(45f, 70f));
            Assert.That(Knocked.Hurt(90f / 3.6f), Is.GreaterThan(100f));
        }

        [Test]
        public void He_flies_the_way_it_went_never_faster_than_it_and_never_high()
        {
            Vector3 flies = Knocked.Flies(new Vector3(0f, 0f, 12f));
            Assert.That(flies.Z, Is.InRange(5f, 12f));
            Assert.That(flies.Y, Is.InRange(1f, 3.5f));
            Assert.That(Knocked.Flies(Vector3.Zero), Is.EqualTo(Vector3.Zero));
        }
    }
}
