using System.Collections.Generic;
using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace OpenWorld.Tests
{
    /// <summary>How a driver here changes gear (the owner, 2027-01-02: "like in actual games").</summary>
    public sealed class GearboxTests
    {
        const float Dt = 0.02f;
        static readonly string[] Models = { "MahindraMajor", "BajajRE", "Bullet350", "Bus", "Minnal" };

        // The revs at which he leaves second when the speed rises steadily with the pedal held so.
        static float ChangesUpAt(VehicleSpec spec, float pedal)
        {
            var box = new Gearbox(spec);
            for (float speed = 0f; speed < 40f; speed += 0.9f * Dt)
            {
                int was = box.Gear;
                box.Step(speed, pedal, false, 0f, Dt);
                if (was == 2 && box.Gear == 3)
                {
                    return spec.RpmAt(speed, 1);
                }
            }

            return float.MaxValue;
        }

        [Test]
        public void A_wheel_that_was_locked_rolls_again_when_the_brake_is_let_go()
        {
            Assert.That(LockedWheel.Brake(60f, false, 0f, 10f), Is.Zero);
            Assert.That(LockedWheel.Brake(60f, false, 200f, 10f), Is.EqualTo(60f), "it turns: the engine holds it back");
            Assert.That(LockedWheel.Brake(900f, true, 0f, 10f), Is.EqualTo(900f), "the brake may lock it");
            Assert.That(LockedWheel.Brake(60f, false, 0f, 0f), Is.EqualTo(60f), "standing it stands");
        }

        [Test]
        public void GentlyHeChangesUpEarlyAndWithHisFootDownLate([ValueSource(nameof(Models))] string model)
        {
            VehicleSpec spec = VehicleSpec.ByModel(model);
            Assert.Less(ChangesUpAt(spec, 0.25f), ChangesUpAt(spec, 1f) * 0.92f);
            Assert.Less(ChangesUpAt(spec, 1f), spec.GovernedRpm);
        }

        [Test]
        public void HisFootDownTakesALowerGear([ValueSource(nameof(Models))] string model)
        {
            VehicleSpec spec = VehicleSpec.ByModel(model);
            var box = new Gearbox(spec);
            float speed = 0f;
            for (; box.Gear < 4 && speed < 40f; speed += 0.9f * Dt)
            {
                box.Step(speed, 0.2f, false, 0f, Dt);
            }

            int cruising = box.Gear;
            for (float t = 0f; t < 2f; t += Dt)
            {
                box.Step(speed, 0.2f, false, 0f, Dt);
            }

            Assert.AreEqual(cruising, box.Gear, "gently he stays in it");
            for (float t = 0f; t < 1.5f; t += Dt)
            {
                box.Step(speed, 1f, false, 0f, Dt);
            }

            Assert.Less(box.Gear, cruising);
        }

        [Test]
        public void DownhillWithThePedalUpHeKeepsTheGearThatHoldsHimBack([ValueSource(nameof(Models))] string model)
        {
            VehicleSpec spec = VehicleSpec.ByModel(model);
            var box = new Gearbox(spec);
            for (float speed = 0f; spec.RpmAt(speed, 1) < spec.GovernedRpm * 0.95f; speed += 0.5f * Dt)
            {
                box.Step(speed, box.Gear < 2 ? 1f : 0f, false, 0f, Dt);
            }

            Assert.AreEqual(2, box.Gear);
        }

        [Test]
        public void BrakingHardHeGoesStraightToTheGearHeNeeds()
        {
            VehicleSpec spec = VehicleSpec.MahindraMajor();
            var box = new Gearbox(spec);
            for (float speed = 0f; box.Gear < 4 && speed < 40f; speed += 0.9f * Dt)
            {
                box.Step(speed, 1f, false, 0f, Dt);
            }

            var gears = new List<int> { box.Gear };
            for (float t = 0f; t < 3f; t += Dt)
            {
                box.Step(3.5f, 0f, true, 0f, Dt);
                if (box.Gear != gears[gears.Count - 1])
                {
                    gears.Add(box.Gear);
                }
            }

            Assert.AreEqual(2, gears.Count, "one change: " + string.Join(" ", gears));
            Assert.AreEqual(1, box.Gear);
        }

        [Test]
        public void HeNeverGoesToAndFroBetweenTwoGears([ValueSource(nameof(Models))] string model, [Values(0f, 0.05f, 0.12f)] float slope)
        {
            VehicleSpec spec = VehicleSpec.ByModel(model);
            var drive = new Drivetrain(spec, 2, 4000f);
            float speed = 0f;
            int changes = 0;
            int was = 1;
            for (float t = 0f; t < 90f; t += Dt)
            {
                AtTheWheels now = drive.Step(
                    new OnTheRoad
                    {
                        Throttle = 1f,
                        Forward = speed,
                        Uphill = slope,
                        EngineRuns = true,
                        PowerLeft = 1f,
                        Grounded = true,
                    },
                    Dt
                );
                float force = now.Drive * 2f / spec.TyreRadius - spec.Resistance(speed) - slope * spec.MassKg * 9.81f;
                speed = System.MathF.Max(0f, speed + force / spec.MassKg * Dt);
                changes += drive.Gear != was ? 1 : 0;
                was = drive.Gear;
            }

            Assert.LessOrEqual(changes, spec.GearRatios.Length + 1, $"{speed * 3.6f:0} km/h in gear {drive.Gear}");
            Assert.Greater(speed * 3.6f, slope > 0.1f ? 12f : 35f, "and it gets on");
        }

        [Test]
        public void ThePullGoesAndComesBackSoftly()
        {
            var box = new Gearbox(VehicleSpec.MahindraMajor());
            float held = box.Holds;
            float least = 1f;
            for (float speed = 0f; speed < 20f; speed += 2f * Dt)
            {
                box.Step(speed, 1f, false, 0f, Dt);
                Assert.Less(System.MathF.Abs(box.Holds - held), 0.3f, "no blow in the back");
                held = box.Holds;
                least = System.MathF.Min(least, held);
            }

            Assert.AreEqual(0f, least, 0.01f, "between the two nothing pulls");
        }
    }
}
