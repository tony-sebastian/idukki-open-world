using UnityEngine;

namespace Idukki.Vehicles
{
    /// <summary>
    /// The numbers that make a vehicle behave like the real one: engine, gearbox, weight, tyres, drag. No Unity objects, so the same
    /// figures drive the physics, the sound and the tests. Sources for each vehicle are listed in docs/VEHICLES.md.
    /// </summary>
    public sealed class VehicleSpec
    {
        public string Name;
        public float KerbWeightKg, DriverKg = 75f;
        public float IdleRpm, GovernedRpm;                 // the governor cuts fuel above GovernedRpm
        public float LaunchRpm;                            // what a driver holds on the clutch when pulling away at full throttle
        public Vector2[] TorqueCurve;                      // (rpm, Nm) at full throttle, ascending rpm
        public float[] GearRatios;                         // first gear first
        public float ReverseRatio, FinalDrive, DrivelineEfficiency;
        public float LowRange = 1f, CrawlKmh = 14f;        // see Crawl
        public float TyreRadius;                           // metres, loaded
        public float DragArea;                             // drag coefficient x frontal area, square metres
        public float RollingResistance;                    // coefficient on tarmac
        public float ShiftUpRpm, ShiftDownRpm;             // how the driver changes gear
        public float EngineBrakingNm;                      // friction torque at the crank with the throttle closed, at GovernedRpm

        /// <summary>How long the power is off during a gear change.</summary>
        public const float ShiftSeconds = 0.45f;

        public float MassKg => KerbWeightKg + DriverKg;

        /// <summary>
        /// Mahindra Major / CL 550 MDI, soft top, four-wheel drive: the hill jeep of Idukki. Engine MDI 3200 TC, 2523 cc turbo diesel,
        /// 63 hp at 3200 rpm, 176.5 Nm at 1500 rpm; kerb weight 1310 kg; axle ratio 3.73; tyres 235/75 R15. First four gear ratios are
        /// the published four-speed set; fifth is an overdrive whose exact ratio was not found and is assumed.
        /// </summary>
        public static VehicleSpec MahindraMajor() => new VehicleSpec
        {
            Name = "Mahindra Major (CL 550 MDI)", KerbWeightKg = 1310f, IdleRpm = 800f, GovernedRpm = 3600f, LaunchRpm = 1500f,
            TorqueCurve = new[] { new Vector2(800f, 128f), new Vector2(1200f, 165f), new Vector2(1500f, 176.5f), new Vector2(2200f, 170f), new Vector2(2800f, 154f), new Vector2(3200f, 140.2f), new Vector2(3600f, 112f) },
            GearRatios = new[] { 3.986f, 2.368f, 1.473f, 1.000f, 0.80f }, ReverseRatio = 5.315f, FinalDrive = 3.73f, DrivelineEfficiency = 0.88f,
            TyreRadius = 0.367f, DragArea = 1.70f, RollingResistance = 0.018f, ShiftUpRpm = 2900f, ShiftDownRpm = 1250f, EngineBrakingNm = 55f, LowRange = 2.3f, CrawlKmh = 15f,
        };

        /// <summary>
        /// Bajaj RE petrol auto rickshaw: 236.2 cc single cylinder, 7.6 kW (10.2 hp) at 4500 rpm, 19.2 Nm at 3250 rpm, kerb weight
        /// 362 kg, four gears and reverse, top speed 65 km/h. The gear ratios and final drive are not published: they are chosen so that
        /// top gear reaches 65 km/h at about 5000 rpm and first climbs the published 20% gradient fully loaded. Tyres 4.00-8 assumed.
        /// </summary>
        public static VehicleSpec BajajRE() => new VehicleSpec
        {
            Name = "Bajaj RE (petrol)", KerbWeightKg = 362f, IdleRpm = 1300f, GovernedRpm = 5300f, LaunchRpm = 2600f,
            LeastClimbKmh = 35f,
            TorqueCurve = new[] { new Vector2(1300f, 13.5f), new Vector2(2200f, 17.2f), new Vector2(3250f, 19.2f), new Vector2(4000f, 17.8f), new Vector2(4500f, 16.13f), new Vector2(5000f, 13.6f), new Vector2(5300f, 11.5f) },
            GearRatios = new[] { 5.10f, 2.90f, 1.80f, 1.26f }, ReverseRatio = 5.60f, FinalDrive = 4.60f, DrivelineEfficiency = 0.85f,
            TyreRadius = 0.205f, DragArea = 1.05f, RollingResistance = 0.020f, ShiftUpRpm = 4300f, ShiftDownRpm = 2000f, EngineBrakingNm = 6f, LowRange = 1.8f, CrawlKmh = 14f,
        };

        /// <summary>
        /// A full-sized private bus on a 12-tonne chassis, half full: typical figures of the class (about 5.7 litres, 97 kW at 2400 rpm, 420 Nm at 1500 rpm, five gears), not of one maker's model.
        /// </summary>
        public static VehicleSpec Bus() => new VehicleSpec
        {
            Name = "Private bus", KerbWeightKg = 8200f, IdleRpm = 600f, GovernedRpm = 2650f, LaunchRpm = 1200f, LeastClimbKmh = 24f,
            TorqueCurve = new[] { new Vector2(600f, 300f), new Vector2(1000f, 385f), new Vector2(1500f, 420f), new Vector2(2000f, 400f), new Vector2(2400f, 372f), new Vector2(2650f, 300f) },
            GearRatios = new[] { 7.10f, 4.20f, 2.55f, 1.56f, 1.00f }, ReverseRatio = 6.60f, FinalDrive = 5.83f, DrivelineEfficiency = 0.86f,
            TyreRadius = 0.47f, DragArea = 5.0f, RollingResistance = 0.011f, ShiftUpRpm = 2150f, ShiftDownRpm = 1000f, EngineBrakingNm = 170f, LowRange = 1.5f, CrawlKmh = 9f,
        };

        /// <summary>The figures for a vehicle by the short name its prefab carries.</summary>
        public static VehicleSpec ByModel(string model) => model == "BajajRE" ? BajajRE() : model == "Bus" ? Bus() : MahindraMajor();

        /// <summary>Full-throttle engine torque in Nm at an engine speed; zero above the governor.</summary>
        public float TorqueAt(float rpm)
        {
            if (rpm >= GovernedRpm) return 0f;
            rpm = Mathf.Max(rpm, TorqueCurve[0].x);
            for (int i = 1; i < TorqueCurve.Length; i++)
                if (rpm <= TorqueCurve[i].x) return Mathf.Lerp(TorqueCurve[i - 1].y, TorqueCurve[i].y, Mathf.InverseLerp(TorqueCurve[i - 1].x, TorqueCurve[i].x, rpm));
            return TorqueCurve[^1].y;
        }

        /// <summary>
        /// Engine speed for a road speed in a gear (0-based). Never below idle; in first gear the driver slips the clutch, holding the
        /// revs up in proportion to the pedal until the road speed catches up.
        /// </summary>
        public float RpmAt(float metresPerSecond, int gear, float pedal = 1f)
        {
            float locked = Mathf.Abs(metresPerSecond) / TyreRadius * GearRatios[gear] * FinalDrive * 60f / (2f * Mathf.PI);
            return Mathf.Max(gear == 0 ? Mathf.Lerp(IdleRpm, LaunchRpm, pedal) : IdleRpm, locked);
        }

        /// <summary>Total force at the tyres, in newtons, at full throttle.</summary>
        public float DriveForce(float metresPerSecond, int gear) => TorqueAt(RpmAt(metresPerSecond, gear)) * GearRatios[gear] * FinalDrive * DrivelineEfficiency / TyreRadius;

        /// <summary>
        /// Help on steep climbs, for every vehicle (the owner's wish; the real ones crawl): this much more pull at the wheels and this much more speed in the same gear. It
        /// comes in between the two grades and is not there on the level or downhill.
        /// </summary>
        public const float ClimbTorque = 1.30f, ClimbSpeed = 1.20f, SteepFrom = 0.05f, SteepFully = 0.09f;
        /// <summary>However steep, at full throttle this vehicle is no slower than this (the owner's wish: jeep 40, auto 35): below it the pull is always enough to go on gaining speed.</summary>
        public float LeastClimbKmh = 40f;
        const float GainsAtLeast = 1.1f;

        /// <summary>The least pull at the tyres on a slope, in newtons: enough to hold the hill and gather speed up to <see cref="LeastClimbKmh"/>, gone just above it.</summary>
        public float LeastPull(float metresPerSecond, float hill) => Steep(hill) * (hill + Resistance(metresPerSecond) + GainsAtLeast * MassKg) * (1f - Mathf.InverseLerp(LeastClimbKmh + 0.5f, LeastClimbKmh + 5f, metresPerSecond * 3.6f));

        /// <summary>How much of that help there is, 0 to 1, for the force a slope pulls back with.</summary>
        public float Steep(float hill) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(SteepFrom, SteepFully, hill / (MassKg * 9.81f)));

        /// <summary>Total force at the tyres at full throttle on a slope.</summary>
        public float DriveForce(float metresPerSecond, int gear, float hill) { float steep = Steep(hill); return Mathf.Max(LeastPull(metresPerSecond, hill), DriveForce(metresPerSecond / Mathf.Lerp(1f, ClimbSpeed, steep), gear) * Mathf.Lerp(1f, ClimbTorque, steep)); }

        /// <summary>Air drag plus rolling resistance on a level road, in newtons.</summary>
        public float Resistance(float metresPerSecond) => 0.5f * 1.2f * DragArea * metresPerSecond * metresPerSecond + RollingResistance * MassKg * 9.81f;

        /// <summary>
        /// The gear a driver would be in after this instant: up near peak power, down when the engine labours. <paramref name="hill"/> is the
        /// force the slope pulls back with, in newtons. Nobody changes up into a gear that cannot hold the hill, nor into one that will be
        /// labouring once the speed lost during the change is gone, so on a climb the vehicle stays in first at full song instead of
        /// swapping between first and second.
        /// </summary>
        public int NextGear(float metresPerSecond, int gear, float hill = 0f, bool helped = true)
        {
            float road = metresPerSecond; metresPerSecond /= Mathf.Lerp(1f, ClimbSpeed, Steep(hill));          // geared a little longer on a steep climb: the same gear as without the help, only faster
            float rpm = RpmAt(metresPerSecond, gear), load = Resistance(metresPerSecond) + Mathf.Max(0f, hill);
            if (rpm > ShiftUpRpm && gear < GearRatios.Length - 1)
            {
                bool climbing = hill > 0.03f * MassKg * 9.81f; float after = Mathf.Max(0f, metresPerSecond - load / MassKg * ShiftSeconds);
                if (Mathf.Max(DriveForce(after, gear + 1), helped ? LeastPull(road, hill) : 0f) > load * (climbing ? 1.15f : 0.6f) && RpmAt(after, gear + 1) > ShiftDownRpm * (climbing ? 1.12f : 1.02f)) return gear + 1;
            }
            if (rpm < ShiftDownRpm && gear > 0) return gear - 1;
            return gear;
        }

        /// <summary>
        /// How much shorter first gear is made when even it cannot get up the hill: the jeep's low range, a driver slipping the auto's
        /// clutch. 1 when it is not needed; it fades out by <see cref="CrawlKmh"/>, so it adds nothing to speed on the level.
        /// </summary>
        public float Crawl(float metresPerSecond, float hill)
        {
            float needed = Mathf.InverseLerp(0.75f, 0.95f, (hill + Resistance(0f)) / DriveForce(0f, 0)), slow = 1f - Mathf.InverseLerp(CrawlKmh * 0.6f, CrawlKmh, Mathf.Abs(metresPerSecond) * 3.6f);
            return Mathf.Lerp(1f, LowRange, needed * slow);
        }

        /// <summary>Full throttle up a steady grade from rest: the speed at the end, the gear it settles in, and how often the gear changed.</summary>
        public (float speedKmh, int gear, int changes) Climb(float grade, float seconds = 40f, bool helped = true)
        {
            const float dt = 0.02f; float v = 0f, pause = 0f, hill = Mathf.Sin(Mathf.Atan(grade)) * MassKg * 9.81f, longer = helped ? Mathf.Lerp(1f, ClimbSpeed, Steep(hill)) : 1f; int gear = 0, changes = 0;
            for (float t = 0f; t < seconds; t += dt)
            {
                int next = NextGear(helped ? v : v * Mathf.Lerp(1f, ClimbSpeed, Steep(hill)), gear, hill, helped); if (next != gear) { gear = next; pause = ShiftSeconds; changes++; }
                float force = pause > 0f ? 0f : (helped ? DriveForce(v, gear, hill) : DriveForce(v, gear)) * (gear == 0 ? Crawl(v / longer, hill) : 1f); pause -= dt;
                v = Mathf.Max(0f, v + (force - Resistance(v) - hill) / MassKg * dt);
            }
            return (v * 3.6f, gear + 1, changes);
        }

        /// <summary>Flat-road, full-throttle run from rest: the speed reached and when 60 km/h was passed. Used by tests and for tuning.</summary>
        public (float topSpeedKmh, float zeroToSixtySeconds) FullThrottleRun(float seconds = 180f, float shiftPauseSeconds = 0.6f)
        {
            const float dt = 0.02f; float v = 0f, toSixty = -1f, pause = 0f; int gear = 0;
            for (float t = 0f; t < seconds; t += dt)
            {
                int next = NextGear(v, gear); if (next != gear) { gear = next; pause = shiftPauseSeconds; }
                float force = pause > 0f ? 0f : DriveForce(v, gear); pause -= dt;
                v = Mathf.Max(0f, v + (force - Resistance(v)) / MassKg * dt);
                if (toSixty < 0f && v * 3.6f >= 60f) toSixty = t;
            }
            return (v * 3.6f, toSixty);
        }
    }
}
