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
        public float TyreRadius;                           // metres, loaded
        public float DragArea;                             // drag coefficient x frontal area, square metres
        public float RollingResistance;                    // coefficient on tarmac
        public float ShiftUpRpm, ShiftDownRpm;             // how the driver changes gear
        public float EngineBrakingNm;                      // friction torque at the crank with the throttle closed, at GovernedRpm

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
            TyreRadius = 0.367f, DragArea = 1.70f, RollingResistance = 0.018f, ShiftUpRpm = 2900f, ShiftDownRpm = 1250f, EngineBrakingNm = 55f,
        };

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

        /// <summary>Air drag plus rolling resistance on a level road, in newtons.</summary>
        public float Resistance(float metresPerSecond) => 0.5f * 1.2f * DragArea * metresPerSecond * metresPerSecond + RollingResistance * MassKg * 9.81f;

        /// <summary>The gear a driver would be in after this instant: change up near peak power, down when the engine labours.</summary>
        public int NextGear(float metresPerSecond, int gear)
        {
            float rpm = RpmAt(metresPerSecond, gear);
            if (rpm > ShiftUpRpm && gear < GearRatios.Length - 1 && DriveForce(metresPerSecond, gear + 1) > Resistance(metresPerSecond) * 0.6f) return gear + 1;
            if (rpm < ShiftDownRpm && gear > 0) return gear - 1;
            return gear;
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
