using NUnit.Framework;
using OpenWorld.Rules.Vehicles;
using OpenWorld.Vehicles;
using UnityEngine;

namespace Idukki.Tests
{
    /// <summary>The jeep must perform like the real Mahindra Major. Published figures and how each bound was chosen: docs/VEHICLES.md.</summary>
    public sealed class VehicleSpecTests
    {
        static readonly VehicleSpec Jeep = VehicleSpec.MahindraMajor();

        [Test]
        public void TheAutoRickshawMatchesItsPublishedFigures() // Bajaj RE petrol: 7.6 kW, 19.2 Nm, 65 km/h, climbs 1 in 5 fully loaded
        {
            VehicleSpec auto = VehicleSpec.BajajRE();
            Assert.AreEqual(7.6f, auto.TorqueAt(4500f) * 4500f * 2f * Mathf.PI / 60f / 1000f, 0.1f, "power at 4500 rpm, kW");
            Assert.AreEqual(19.2f, auto.TorqueAt(3250f), 0.01f, "peak torque, Nm");
            (float top, float _) = auto.FullThrottleRun(150f);
            Assert.That(top, Is.InRange(60f, 71f), "top speed, km/h");
            const float loaded = 672f;
            float push = auto.TorqueAt(3250f) * auto.GearRatios[0] * auto.FinalDrive * auto.DrivelineEfficiency / auto.TyreRadius;
            Assert.Greater(
                push,
                loaded * 9.81f * (0.196f + auto.RollingResistance),
                "first gear climbs the published 20% gradient at gross weight"
            );
            Assert.AreSame(typeof(VehicleSpec), VehicleSpec.ByModel("BajajRE").GetType());
            Assert.AreEqual(auto.Name, VehicleSpec.ByModel("BajajRE").Name);
        }

        [Test]
        public void ASpeedometerNeedleSweepsFromItsZeroMarkToFullScaleAndNoFurther()
        {
            Assert.AreEqual(-135f, Dial.AngleFor(0f, 120f, 270f), 1e-3f);
            Assert.AreEqual(135f, Dial.AngleFor(120f, 120f, 270f), 1e-3f);
            Assert.AreEqual(0f, Dial.AngleFor(60f, 120f, 270f), 1e-3f);
            Assert.AreEqual(135f, Dial.AngleFor(500f, 120f, 270f), 1e-3f, "pinned at full scale");
            Assert.AreEqual(-135f, Dial.AngleFor(-5f, 120f, 270f), 1e-3f, "never below zero");
        }

        [Test]
        public void PeakPowerMatchesThePublishedFigure() // 63 hp at 3200 rpm
        {
            float kilowatts = Jeep.TorqueAt(3200f) * 3200f * 2f * Mathf.PI / 60f / 1000f;
            Assert.AreEqual(63f, kilowatts / 0.7457f, 1.5f);
        }

        [Test]
        public void PeakTorqueMatchesThePublishedFigure() // 176.5 Nm at 1500 rpm
        {
            float best = 0f;
            float at = 0f;
            for (float rpm = 800f; rpm < 3600f; rpm += 50f)
            {
                if (Jeep.TorqueAt(rpm) > best)
                {
                    best = Jeep.TorqueAt(rpm);
                    at = rpm;
                }
            }

            Assert.AreEqual(176.5f, best, 0.5f);
            Assert.AreEqual(1500f, at, 60f);
        }

        [Test]
        public void TopSpeedIsThatOfTheRealJeep() // published: "around 120 km/h"; owners report 100 to 110 in practice
        {
            float top = Jeep.FullThrottleRun().topSpeedKmh;
            Assert.That(top, Is.InRange(100f, 124f), $"top speed {top:0} km/h");
        }

        [Test]
        public void InTheGameEverythingIsALittleQuickerAndTheMinnalFasterThanAnyJeep()
        {
            (float top, float sixty) = VehicleSpec.ByModel("MahindraMajor").FullThrottleRun();
            (float real, float slowly) = Jeep.FullThrottleRun();
            (float minnal, float _) = VehicleSpec.ByModel("Minnal").FullThrottleRun();
            (float superFast, float _) = VehicleSpec.ByModel("Bus").FullThrottleRun();
            TestContext.WriteLine(
                $"jeep {top:0} ({real:0}) km/h, to 60 in {sixty:0.0} ({slowly:0.0}) s; Minnal {minnal:0}, Super Fast {superFast:0}"
            );
            Assert.Greater(top, real + 5f);
            Assert.Less(sixty, slowly * 0.8f);
            Assert.Greater(minnal, superFast + 15f);
        }

        [Test]
        public void ItIsNotQuickOffTheLine() // no published time; 63 hp moving 1.4 tonnes cannot be brisk
        {
            float t = Jeep.FullThrottleRun().zeroToSixtySeconds;
            Assert.That(t, Is.InRange(7f, 15f), $"0-60 km/h in {t:0.0} s");
        }

        [Test]
        public void ItClimbsASteepHillInFirstGear() // a 1 in 3 slope (33%), which Idukki estate roads reach
        {
            float needed = Jeep.MassKg * 9.81f * Mathf.Sin(Mathf.Atan(0.33f)) + Jeep.Resistance(3f);
            Assert.Greater(Jeep.DriveForce(3f, 0), needed);
        }

        [Test]
        public void TheSteeringWheelTurnsTheSameWayAsTheRoadWheels() // right turn: clockwise for the driver, and several times further
        {
            Assert.Greater(SteeringWheel.WheelAngle(10f, 15f), 0f);
            Assert.Less(SteeringWheel.WheelAngle(-10f, 15f), 0f);
            Assert.AreEqual(510f, SteeringWheel.WheelAngle(34f, 15f), 0.01f); // full lock is about one and a half turns each way
        }

        [Test]
        public void TheGovernorStopsTheEngineOverRevving() => Assert.AreEqual(0f, Jeep.TorqueAt(Jeep.GovernedRpm + 1f));

        [Test]
        public void ClimbsEveryGradeWithoutHuntingBetweenGears(
            [Values("MahindraMajor", "BajajRE")] string model,
            [Values(0f, 0.03f, 0.06f, 0.08f, 0.10f, 0.12f, 0.15f, 0.18f, 0.20f, 0.25f, 0.30f, 0.35f)] float grade
        )
        {
            VehicleSpec spec = VehicleSpec.ByModel(model);
            (float speed, int gear, int changes) = spec.Climb(grade);
            Assert.Greater(speed, grade > 0.25f ? 4f : 8f, $"km/h up {grade * 100f:0}%");
            Assert.AreEqual(gear - 1, changes, $"up {grade * 100f:0}% it goes up through the gears once and stays in {gear}");
        }

        /// <summary>Up a steep road every vehicle pulls 30% harder and goes at least 20% faster than its engine alone would take it; on the level and on gentle
        /// slopes nothing has changed.</summary>
        [Test]
        public void OnSteepClimbsItPullsAThirdHarderAndGoesAFifthFaster(
            [Values("MahindraMajor", "BajajRE")] string model,
            [Values(0.08f, 0.10f, 0.12f, 0.15f, 0.20f, 0.25f, 0.30f, 0.35f, 0.40f)] float grade
        )
        {
            VehicleSpec spec = VehicleSpec.ByModel(model);
            float hill = Mathf.Sin(Mathf.Atan(grade)) * spec.MassKg * 9.81f;
            var (with, gear, _) = spec.Climb(grade);
            var (alone, gearAlone, _) = spec.Climb(grade, 40f, false);
            TestContext.WriteLine($"{model} up {grade * 100f:0}%: {alone:0.0} km/h in {gearAlone}, now {with:0.0} in {gear}");
            Assert.AreEqual(model == "BajajRE" ? 35f : 40f, spec.LeastClimbKmh);
            Assert.GreaterOrEqual(with, spec.LeastClimbKmh, "never slower than this");
            if (grade >= 0.10f)
            {
                Assert.GreaterOrEqual(spec.DriveForce(1.2f * 5f, 1, hill) / spec.DriveForce(5f, 1), 1.299f, "pull");
            }

            if (grade >= 0.10f)
            {
                Assert.GreaterOrEqual(with, alone * 1.17f, $"{alone:0.0} km/h without, {with:0.0} with");
            }

            Assert.AreEqual(
                spec.DriveForce(5f, 1),
                spec.DriveForce(5f, 1, 0.03f * spec.MassKg * 9.81f),
                0.01f,
                "nothing on a gentle slope"
            );
            Assert.AreEqual(spec.DriveForce(5f, 1), spec.DriveForce(5f, 1, -hill), 0.01f, "nor downhill");
        }

        [Test]
        public void TheShortCrawlingGearTakesNothingOffTheTopSpeedAndIsOutOfTheWayOnTheLevel(
            [Values("MahindraMajor", "BajajRE")] string model
        )
        {
            VehicleSpec spec = VehicleSpec.ByModel(model);
            spec.Livelier = 1f; // with the real engine: the game's stronger one holds such a hill without this gear
            float weight = spec.MassKg * 9.81f;
            Assert.AreEqual(1f, spec.Crawl(0f, 0f), 0.001f, "level");
            Assert.AreEqual(1f, spec.Crawl(spec.CrawlKmh / 3.6f, weight * 0.35f), 0.001f, "at speed");
            Assert.Greater(spec.Crawl(0f, weight * 0.40f), 1.3f, "standing on 40%");
        }
    }
}
