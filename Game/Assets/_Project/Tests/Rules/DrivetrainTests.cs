using NUnit.Framework;
using OpenWorld.Rules.Vehicles;

namespace Idukki.Tests
{
    /// <summary>From the pedal to the wheels, the hands on the wheel, and the ground under it (Rules/Vehicles).</summary>
    public sealed class DrivetrainTests
    {
        const float Dt = 0.02f;
        const float BrakeTorque = 4500f;

        static Drivetrain Jeep() => new Drivetrain(VehicleSpec.MahindraMajor(), 4, BrakeTorque);

        static OnTheRoad Road(float throttle, float forward, float uphill = 0f)
        {
            return new OnTheRoad
            {
                Throttle = throttle,
                Forward = forward,
                Uphill = uphill,
                EngineRuns = true,
                PowerLeft = 1f,
                Grounded = true,
            };
        }

        static AtTheWheels Settle(Drivetrain drive, OnTheRoad road, float seconds = 2f)
        {
            AtTheWheels now = default;
            for (float t = 0f; t < seconds; t += Dt)
            {
                now = drive.Step(road, Dt);
            }

            return now;
        }

        [Test]
        public void The_engine_fires_after_it_is_cranked_and_stops_when_he_leaves()
        {
            Drivetrain drive = Jeep();
            drive.Crank(true, Drivetrain.StartSeconds * 0.5f);
            Assert.IsFalse(drive.Cranked);
            drive.Crank(true, Drivetrain.StartSeconds * 0.6f);
            Assert.IsTrue(drive.Cranked);
            drive.Crank(false, Dt);
            Assert.IsFalse(drive.Cranked);
        }

        [Test]
        public void A_dead_engine_drives_nothing_and_the_brake_still_holds()
        {
            OnTheRoad road = Road(1f, 5f);
            road.EngineRuns = false;
            Assert.AreEqual(0f, Settle(Jeep(), road).Drive);
            road.Handbrake = true;
            Assert.AreEqual(BrakeTorque, Settle(Jeep(), road).Brake);
        }

        [Test]
        public void Back_from_a_stand_and_the_brake_while_he_still_rolls_ahead()
        {
            Drivetrain drive = Jeep();
            AtTheWheels rolling = Settle(drive, Road(-1f, 8f));
            Assert.AreEqual(0f, rolling.Drive, "no drive against the way he goes");
            Assert.Greater(rolling.Brake, 1000f);
            Assert.IsTrue(drive.Braking);
            AtTheWheels back = Settle(drive, Road(-1f, 0f));
            Assert.AreEqual(-1, drive.Gear);
            Assert.Less(back.Drive, 0f);
            Assert.IsFalse(drive.Braking);
        }

        [Test]
        public void No_pull_while_the_gear_is_changed()
        {
            Drivetrain drive = Jeep();
            Settle(drive, Road(1f, 2f));
            AtTheWheels now = Settle(drive, Road(1f, 9f), drive.Spec.ShiftSeconds * 0.4f);
            Assert.AreEqual(1, drive.Changing, "up");
            Assert.AreEqual(0f, now.Drive);
            Assert.AreEqual(0f, now.Brake, "the clutch is down: nor does the engine hold back");
        }

        [Test]
        public void With_the_pedal_up_the_engine_holds_back_more_in_a_low_gear()
        {
            Drivetrain drive = Jeep();
            AtTheWheels low = Settle(drive, Road(0f, 6f), 5f);
            Assert.AreEqual(1, drive.Gear);
            for (float speed = 6f; speed < 20f; speed += 2f * Dt)
            {
                drive.Step(Road(1f, speed), Dt);
            }

            AtTheWheels high = Settle(drive, Road(0f, 20f), 5f);
            Assert.Greater(drive.Gear, 2);
            Assert.Greater(low.Brake, high.Brake);
        }

        [Test]
        public void Up_a_steep_road_there_is_always_enough_to_go_on([Values("MahindraMajor", "BajajRE", "Bus")] string model)
        {
            VehicleSpec spec = VehicleSpec.ByModel(model);
            var drive = new Drivetrain(spec, 2, BrakeTorque);
            float uphill = 0.2f;
            float pull = Settle(drive, Road(1f, 4f, uphill)).Drive * 2f / spec.TyreRadius;
            Assert.Greater(pull, uphill * spec.MassKg * 9.81f + spec.Resistance(4f));
        }

        [Test]
        public void Hands_take_time_and_run_back_faster()
        {
            var hands = new Steering();
            hands.Step(1f, 0f, 0.1f);
            Assert.AreEqual(0.26f, hands.Taken, 1e-4f);
            Assert.AreEqual(34f, hands.LockNow, 1e-4f, "the whole lock at a stand");
            hands.Step(0f, 0f, 0.05f);
            Assert.AreEqual(0.035f, hands.Taken, 1e-4f);
        }

        [Test]
        public void What_tips_before_it_slides_is_not_turned_further_than_it_can_take()
        {
            var jeep = new Steering();
            var auto = new Steering { WithinG = 0.45f };
            jeep.Step(1f, 50f, Dt);
            auto.Step(1f, 50f, Dt);
            Assert.Less(auto.LockNow, jeep.LockNow);
            float speed = 50f / 3.6f;
            float sideways = speed * speed * System.MathF.Tan(auto.LockNow / 57.29578f) / auto.Wheelbase / 9.81f;
            Assert.AreEqual(0.45f, sideways, 0.01f);
        }

        [Test]
        public void The_tank_keeps_a_reserve_and_the_engine_warms_and_cools()
        {
            var tank = new TankAndHeat();
            for (int i = 0; i < 40000; i++)
            {
                tank.Step(true, 1f, 10f, 1f);
            }

            Assert.AreEqual(0.05f, tank.Fuel, 1e-5f);
            Assert.Greater(tank.Heat, 0.8f, "a long climb in a low gear");
            float hot = tank.Heat;
            tank.Step(false, 0f, 0f, 10f);
            Assert.Less(tank.Heat, hot);
            tank.Fill();
            Assert.AreEqual(1f, tank.Fuel);
        }

        [Test]
        public void Two_wheels_on_the_verge_are_half_off_the_tarmac()
        {
            var under = new UnderTheWheels(4);
            var road = new Footing { Grip = 1f, Load = 3000f };
            var earth = new Footing
            {
                Bare = true,
                Grip = UnderTheWheels.EarthGrip,
                Soft = UnderTheWheels.EarthSoft,
                Load = 3000f,
                Slides = 0.95f,
            };
            for (int step = 0; step < 100; step++)
            {
                under.Begin();
                for (int wheel = 0; wheel < 4; wheel++)
                {
                    under.Touches(wheel, wheel < 2 ? road : earth, 1f, Dt);
                }

                under.End(0f);
            }

            Assert.AreEqual(0.5f, under.OffTheTarmac);
            Assert.AreEqual(0.9f, under.Grip, 1e-4f);
            Assert.AreEqual(1f, under.Slip, 1e-4f);
            Assert.AreEqual(180f, under.HoldsBack, 1e-3f);
            Assert.AreEqual(0f, under.SoftGround, 1e-4f, "dry and beaten");
        }

        [Test]
        public void A_tyre_does_not_lose_its_grip_at_once()
        {
            var under = new UnderTheWheels(1);
            under.Begin();
            float grip = under.Touches(0, new Footing { Grip = 0.5f }, 1f, Dt);
            Assert.AreEqual(1f - 4f * Dt, grip, 1e-5f);
        }

        [Test]
        public void In_the_air_nothing_rolls_and_the_last_grip_is_kept()
        {
            VehicleSpec spec = VehicleSpec.MahindraMajor();
            Assert.Less(spec.HeldBack(10f, false, 0f), spec.HeldBack(10f, true, 0f));
            Assert.AreEqual(spec.Resistance(10f), spec.HeldBack(10f, true, 0f), 1e-3f);
            var under = new UnderTheWheels(4);
            under.Begin();
            under.End(1f);
            Assert.AreEqual(1f, under.Grip);
            Assert.AreEqual(0f, under.SoftGround);
        }

        [Test]
        public void A_bump_shakes_and_fades_and_being_put_down_is_no_bump()
        {
            var shaking = new Shaking();
            shaking.Step(0.5f, Dt);
            Assert.AreEqual(1f, shaking.Now, 1e-4f);
            shaking.Step(0.5f, Dt);
            Assert.AreEqual(1f - 3f * Dt, shaking.Now, 1e-4f);
            shaking.Still();
            shaking.Step(0f, Dt);
            Assert.AreEqual(0f, shaking.Now);
        }
    }
}
