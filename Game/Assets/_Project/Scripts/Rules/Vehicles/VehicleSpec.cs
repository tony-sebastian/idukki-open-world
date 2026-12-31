using System;

namespace Idukki.Rules.Vehicles
{
    /// <summary>
    /// The numbers that make a vehicle behave like the real one: engine, gearbox, weight, tyres, drag. The same figures drive the
    /// physics, the sound and the tests. Sources for each vehicle are listed in docs/VEHICLES.md.
    /// </summary>
    public sealed class VehicleSpec
    {
        /// <summary>How long the power is off during a gear change.</summary>
        public const float ShiftSeconds = 0.45f;

        /// <summary>
        /// Help on steep climbs, for every vehicle (the owner's wish; the real ones crawl): this much more pull at the wheels.
        /// It comes in between the two grades below and is not there on the level or downhill.
        /// </summary>
        public const float ClimbTorque = 1.30f;

        /// <summary>The same help: this much more speed in the same gear.</summary>
        public const float ClimbSpeed = 1.20f;

        /// <summary>The grade at which the help on climbs begins.</summary>
        public const float SteepFrom = 0.05f;

        /// <summary>The grade from which the help on climbs is all there.</summary>
        public const float SteepFully = 0.09f;

        const float GainsAtLeast = 1.1f;
        const float Gravity = 9.81f;
        const float AirDensity = 1.2f;
        const float Step = 0.02f;

        public string Name { get; set; }
        public float KerbWeightKg { get; set; }
        public float DriverKg { get; set; } = 75f;
        public float IdleRpm { get; set; }

        /// <summary>The governor cuts fuel above this.</summary>
        public float GovernedRpm { get; set; }

        /// <summary>What a driver holds on the clutch when pulling away at full throttle.</summary>
        public float LaunchRpm { get; set; }

        /// <summary>Torque at full throttle, ascending engine speed.</summary>
        public TorquePoint[] TorqueCurve { get; set; }

        /// <summary>First gear first.</summary>
        public float[] GearRatios { get; set; }
        public float ReverseRatio { get; set; }
        public float FinalDrive { get; set; }
        public float DrivelineEfficiency { get; set; }

        /// <summary>How much shorter first gear can be made when even it cannot get up the hill (see <see cref="Crawl"/>).</summary>
        public float LowRange { get; set; } = 1f;

        /// <summary>The speed by which that low range has faded out.</summary>
        public float CrawlKmh { get; set; } = 14f;

        /// <summary>Metres, loaded.</summary>
        public float TyreRadius { get; set; }

        /// <summary>Drag coefficient times frontal area, in square metres.</summary>
        public float DragArea { get; set; }

        /// <summary>Coefficient on tarmac.</summary>
        public float RollingResistance { get; set; }

        /// <summary>How the driver changes gear: up above this engine speed.</summary>
        public float ShiftUpRpm { get; set; }

        /// <summary>And down below this one.</summary>
        public float ShiftDownRpm { get; set; }

        /// <summary>Friction torque at the crank with the throttle closed, at the governed speed.</summary>
        public float EngineBrakingNm { get; set; }

        /// <summary>
        /// However steep, at full throttle this vehicle is no slower than this (the owner's wish: jeep 40, auto 35): below it the pull is
        /// always enough to go on gaining speed.
        /// </summary>
        public float LeastClimbKmh { get; set; } = 40f;

        public float MassKg => KerbWeightKg + DriverKg;

        /// <summary>
        /// Mahindra Major / CL 550 MDI, soft top, four-wheel drive: the hill jeep of Idukki. Engine MDI 3200 TC, 2523 cc turbo diesel,
        /// 63 hp at 3200 rpm, 176.5 Nm at 1500 rpm; kerb weight 1310 kg; axle ratio 3.73; tyres 235/75 R15. First four gear ratios are
        /// the published four-speed set; fifth is an overdrive whose exact ratio was not found and is assumed.
        /// </summary>
        public static VehicleSpec MahindraMajor()
        {
            return new VehicleSpec
            {
                Name = "Mahindra Major (CL 550 MDI)",
                KerbWeightKg = 1310f,
                IdleRpm = 800f,
                GovernedRpm = 3600f,
                LaunchRpm = 1500f,
                TorqueCurve = new[]
                {
                    new TorquePoint(800f, 128f),
                    new TorquePoint(1200f, 165f),
                    new TorquePoint(1500f, 176.5f),
                    new TorquePoint(2200f, 170f),
                    new TorquePoint(2800f, 154f),
                    new TorquePoint(3200f, 140.2f),
                    new TorquePoint(3600f, 112f),
                },
                GearRatios = new[] { 3.986f, 2.368f, 1.473f, 1.000f, 0.80f },
                ReverseRatio = 5.315f,
                FinalDrive = 3.73f,
                DrivelineEfficiency = 0.88f,
                TyreRadius = 0.367f,
                DragArea = 1.70f,
                RollingResistance = 0.018f,
                ShiftUpRpm = 2900f,
                ShiftDownRpm = 1250f,
                EngineBrakingNm = 55f,
                LowRange = 2.3f,
                CrawlKmh = 15f,
            };
        }

        /// <summary>
        /// Bajaj RE petrol auto rickshaw: 236.2 cc single cylinder, 7.6 kW (10.2 hp) at 4500 rpm, 19.2 Nm at 3250 rpm, kerb weight
        /// 362 kg, four gears and reverse, top speed 65 km/h. The gear ratios and final drive are not published: they are chosen so that
        /// top gear reaches 65 km/h at about 5000 rpm and first climbs the published 20% gradient fully loaded. Tyres 4.00-8 assumed.
        /// </summary>
        public static VehicleSpec BajajRE()
        {
            return new VehicleSpec
            {
                Name = "Bajaj RE (petrol)",
                KerbWeightKg = 362f,
                IdleRpm = 1300f,
                GovernedRpm = 5300f,
                LaunchRpm = 2600f,
                LeastClimbKmh = 35f,
                TorqueCurve = new[]
                {
                    new TorquePoint(1300f, 13.5f),
                    new TorquePoint(2200f, 17.2f),
                    new TorquePoint(3250f, 19.2f),
                    new TorquePoint(4000f, 17.8f),
                    new TorquePoint(4500f, 16.13f),
                    new TorquePoint(5000f, 13.6f),
                    new TorquePoint(5300f, 11.5f),
                },
                GearRatios = new[] { 5.10f, 2.90f, 1.80f, 1.26f },
                ReverseRatio = 5.60f,
                FinalDrive = 4.60f,
                DrivelineEfficiency = 0.85f,
                TyreRadius = 0.205f,
                DragArea = 1.05f,
                RollingResistance = 0.020f,
                ShiftUpRpm = 4300f,
                ShiftDownRpm = 2000f,
                EngineBrakingNm = 6f,
                LowRange = 1.8f,
                CrawlKmh = 14f,
            };
        }

        /// <summary>
        /// A full-sized private bus on a 12-tonne chassis, half full: typical figures of the class (about 5.7 litres, 97 kW at 2400 rpm,
        /// 420 Nm at 1500 rpm, five gears), not of one maker's model.
        /// </summary>
        public static VehicleSpec Bus()
        {
            return new VehicleSpec
            {
                Name = "Private bus",
                KerbWeightKg = 8200f,
                IdleRpm = 600f,
                GovernedRpm = 2650f,
                LaunchRpm = 1200f,
                LeastClimbKmh = 24f,
                TorqueCurve = new[]
                {
                    new TorquePoint(600f, 300f),
                    new TorquePoint(1000f, 385f),
                    new TorquePoint(1500f, 420f),
                    new TorquePoint(2000f, 400f),
                    new TorquePoint(2400f, 372f),
                    new TorquePoint(2650f, 300f),
                },
                GearRatios = new[] { 7.10f, 4.20f, 2.55f, 1.56f, 1.00f },
                ReverseRatio = 6.60f,
                FinalDrive = 5.83f,
                DrivelineEfficiency = 0.86f,
                TyreRadius = 0.47f,
                DragArea = 5.0f,
                RollingResistance = 0.011f,
                ShiftUpRpm = 2150f,
                ShiftDownRpm = 1000f,
                EngineBrakingNm = 170f,
                LowRange = 1.5f,
                CrawlKmh = 9f,
            };
        }

        /// <summary>The figures for a vehicle by the short name its prefab carries.</summary>
        public static VehicleSpec ByModel(string model)
        {
            if (model == "BajajRE")
            {
                return BajajRE();
            }

            if (model == "Bus")
            {
                return Bus();
            }

            return MahindraMajor();
        }

        /// <summary>Full-throttle engine torque in Nm at an engine speed; zero above the governor.</summary>
        public float TorqueAt(float rpm)
        {
            if (rpm >= GovernedRpm)
            {
                return 0f;
            }

            rpm = MathF.Max(rpm, TorqueCurve[0].Rpm);
            for (int i = 1; i < TorqueCurve.Length; i++)
            {
                TorquePoint below = TorqueCurve[i - 1];
                TorquePoint above = TorqueCurve[i];
                if (rpm > above.Rpm)
                {
                    continue;
                }

                float share = Maths.InverseLerp(below.Rpm, above.Rpm, rpm);
                return Maths.Lerp(below.Nm, above.Nm, share);
            }

            return TorqueCurve[^1].Nm;
        }

        /// <summary>
        /// Engine speed for a road speed in a gear (0-based). Never below idle; in first gear the driver slips the clutch, holding the
        /// revs up in proportion to the pedal until the road speed catches up.
        /// </summary>
        public float RpmAt(float metresPerSecond, int gear, float pedal = 1f)
        {
            float locked = MathF.Abs(metresPerSecond) / TyreRadius * GearRatios[gear] * FinalDrive * 60f / (2f * MathF.PI);
            float least = gear == 0 ? Maths.Lerp(IdleRpm, LaunchRpm, pedal) : IdleRpm;
            return MathF.Max(least, locked);
        }

        /// <summary>Total force at the tyres, in newtons, at full throttle.</summary>
        public float DriveForce(float metresPerSecond, int gear)
        {
            float torque = TorqueAt(RpmAt(metresPerSecond, gear));
            return torque * GearRatios[gear] * FinalDrive * DrivelineEfficiency / TyreRadius;
        }

        /// <summary>
        /// The least pull at the tyres on a slope, in newtons: enough to hold the hill and gather speed up to
        /// <see cref="LeastClimbKmh"/>, gone just above it.
        /// </summary>
        public float LeastPull(float metresPerSecond, float hill)
        {
            float toGoOnGaining = hill + Resistance(metresPerSecond) + GainsAtLeast * MassKg;
            float goneBy = Maths.InverseLerp(LeastClimbKmh + 0.5f, LeastClimbKmh + 5f, metresPerSecond * 3.6f);
            return Steep(hill) * toGoOnGaining * (1f - goneBy);
        }

        /// <summary>How much of the help on climbs there is, 0 to 1, for the force a slope pulls back with.</summary>
        public float Steep(float hill)
        {
            float grade = hill / (MassKg * Gravity);
            return Maths.SmoothStep(0f, 1f, Maths.InverseLerp(SteepFrom, SteepFully, grade));
        }

        /// <summary>Total force at the tyres at full throttle on a slope.</summary>
        public float DriveForce(float metresPerSecond, int gear, float hill)
        {
            float steep = Steep(hill);
            float gearedLonger = metresPerSecond / Maths.Lerp(1f, ClimbSpeed, steep);
            float helped = DriveForce(gearedLonger, gear) * Maths.Lerp(1f, ClimbTorque, steep);
            return MathF.Max(LeastPull(metresPerSecond, hill), helped);
        }

        /// <summary>Air drag plus rolling resistance on a level road, in newtons.</summary>
        public float Resistance(float metresPerSecond)
        {
            float air = 0.5f * AirDensity * DragArea * metresPerSecond * metresPerSecond;
            float rolling = RollingResistance * MassKg * Gravity;
            return air + rolling;
        }

        /// <summary>
        /// Air, tyres and soft ground together, in newtons, at the speed it has now. These, not a speed limit, set the top speed. In the air nothing rolls.
        /// </summary>
        public float HeldBack(float metresPerSecond, bool grounded, float softGround)
        {
            float air = 0.5f * AirDensity * DragArea * metresPerSecond * metresPerSecond;
            float rolling = grounded ? RollingResistance * MassKg * Gravity : 0f;
            return air + rolling + softGround * Maths.Clamp(metresPerSecond, 0f, 1f);
        }

        /// <summary>
        /// The gear a driver would be in after this instant: up near peak power, down when the engine labours. <paramref name="hill"/> is
        /// the force the slope pulls back with, in newtons. Nobody changes up into a gear that cannot hold the hill, nor into one that
        /// will be labouring once the speed lost during the change is gone, so on a climb the vehicle stays in first at full song
        /// instead of swapping between first and second.
        /// </summary>
        public int NextGear(float metresPerSecond, int gear, float hill = 0f, bool helped = true)
        {
            // Geared a little longer on a steep climb: the same gear as without the help, only faster.
            float road = metresPerSecond;
            metresPerSecond /= Maths.Lerp(1f, ClimbSpeed, Steep(hill));
            float rpm = RpmAt(metresPerSecond, gear);
            float load = Resistance(metresPerSecond) + MathF.Max(0f, hill);
            if (rpm > ShiftUpRpm && gear < GearRatios.Length - 1)
            {
                bool climbing = hill > 0.03f * MassKg * Gravity;
                float after = MathF.Max(0f, metresPerSecond - load / MassKg * ShiftSeconds);
                float pullInTheNext = MathF.Max(DriveForce(after, gear + 1), helped ? LeastPull(road, hill) : 0f);
                bool holdsTheHill = pullInTheNext > load * (climbing ? 1.15f : 0.6f);
                bool willNotLabour = RpmAt(after, gear + 1) > ShiftDownRpm * (climbing ? 1.12f : 1.02f);
                if (holdsTheHill && willNotLabour)
                {
                    return gear + 1;
                }
            }

            if (rpm < ShiftDownRpm && gear > 0)
            {
                return gear - 1;
            }

            return gear;
        }

        /// <summary>
        /// How much shorter first gear is made when even it cannot get up the hill: the jeep's low range, a driver slipping the auto's
        /// clutch. 1 when it is not needed; it fades out by <see cref="CrawlKmh"/>, so it adds nothing to speed on the level.
        /// </summary>
        public float Crawl(float metresPerSecond, float hill)
        {
            return CrawlWith(metresPerSecond, hill, 0f);
        }

        /// <summary>
        /// The same, with the driver's own hand on the lever (<see cref="LowRangeLever"/>, 0 to 1): against a ledge the slope of the
        /// whole vehicle does not call for low range, and he takes it himself.
        /// </summary>
        public float CrawlWith(float metresPerSecond, float hill, float lever)
        {
            float byTheHill = Maths.InverseLerp(0.75f, 0.95f, (hill + Resistance(0f)) / DriveForce(0f, 0));
            float needed = MathF.Max(byTheHill, Maths.Clamp(lever, 0f, 1f));
            float slow = 1f - Maths.InverseLerp(CrawlKmh * 0.6f, CrawlKmh, MathF.Abs(metresPerSecond) * 3.6f);
            return Maths.Lerp(1f, LowRange, needed * slow);
        }

        /// <summary>Full throttle up a steady grade from rest: the speed at the end, the gear it settles in, and how often the gear changed.</summary>
        public (float speedKmh, int gear, int changes) Climb(float grade, float seconds = 40f, bool helped = true)
        {
            float speed = 0f;
            float pause = 0f;
            float hill = MathF.Sin(MathF.Atan(grade)) * MassKg * Gravity;
            float longer = helped ? Maths.Lerp(1f, ClimbSpeed, Steep(hill)) : 1f;
            int gear = 0;
            int changes = 0;
            for (float time = 0f; time < seconds; time += Step)
            {
                float asTheGearboxSeesIt = helped ? speed : speed * Maths.Lerp(1f, ClimbSpeed, Steep(hill));
                int next = NextGear(asTheGearboxSeesIt, gear, hill, helped);
                if (next != gear)
                {
                    gear = next;
                    pause = ShiftSeconds;
                    changes++;
                }

                float pull = helped ? DriveForce(speed, gear, hill) : DriveForce(speed, gear);
                float crawl = gear == 0 ? Crawl(speed / longer, hill) : 1f;
                float force = pause > 0f ? 0f : pull * crawl;
                pause -= Step;
                speed = MathF.Max(0f, speed + (force - Resistance(speed) - hill) / MassKg * Step);
            }

            return (speed * 3.6f, gear + 1, changes);
        }

        /// <summary>Flat-road, full-throttle run from rest: the speed reached and when 60 km/h was passed. Used by tests and for tuning.</summary>
        public (float topSpeedKmh, float zeroToSixtySeconds) FullThrottleRun(float seconds = 180f, float shiftPauseSeconds = 0.6f)
        {
            float speed = 0f;
            float toSixty = -1f;
            float pause = 0f;
            int gear = 0;
            for (float time = 0f; time < seconds; time += Step)
            {
                int next = NextGear(speed, gear);
                if (next != gear)
                {
                    gear = next;
                    pause = shiftPauseSeconds;
                }

                float force = pause > 0f ? 0f : DriveForce(speed, gear);
                pause -= Step;
                speed = MathF.Max(0f, speed + (force - Resistance(speed)) / MassKg * Step);
                if (toSixty < 0f && speed * 3.6f >= 60f)
                {
                    toSixty = time;
                }
            }

            return (speed * 3.6f, toSixty);
        }
    }
}
