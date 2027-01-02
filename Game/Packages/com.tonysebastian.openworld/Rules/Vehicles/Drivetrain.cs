using System;

namespace OpenWorld.Rules.Vehicles
{
    /// <summary>What the driver does and what the road does, at one step.</summary>
    public struct OnTheRoad
    {
        /// <summary>The pedal: 1 ahead, -1 back.</summary>
        public float Throttle;
        public bool Handbrake;

        /// <summary>The engine has fired and has power (see <see cref="Drivetrain.Cranked"/>).</summary>
        public bool EngineRuns;

        /// <summary>The share of its power that is left after damage.</summary>
        public float PowerLeft;

        /// <summary>Metres a second the way it points; negative backwards.</summary>
        public float Forward;

        /// <summary>How far it points up: the sine of the slope.</summary>
        public float Uphill;
        public bool Grounded;

        /// <summary>How much the tyres slide, 0 to 1.</summary>
        public float Slip;
    }

    /// <summary>What comes out at the wheels, in newton metres at each.</summary>
    public readonly struct AtTheWheels
    {
        /// <summary>The drive at each driven wheel; negative backwards.</summary>
        public readonly float Drive;

        /// <summary>The brake at every wheel.</summary>
        public readonly float Brake;

        public AtTheWheels(float drive, float brake)
        {
            Drive = drive;
            Brake = brake;
        }
    }

    /// <summary>
    /// From the pedal to the wheels: the engine is cranked, the driver picks the gear, slips the clutch on the way off the line, takes low range against a
    /// ledge, and the engine holds the vehicle back downhill. The figures are the vehicle's (<see cref="VehicleSpec"/>).
    /// </summary>
    public sealed class Drivetrain
    {
        /// <summary>From the key to the running engine: Vehicles/VehicleSoundBank's start is cut to match.</summary>
        public const float StartSeconds = 0.6f;

        const float Gravity = 9.81f;
        const float PedalDown = 0.05f;
        const float PedalUp = 0.02f;
        const float StillRolls = 1f;
        const float FootBrake = 0.7f;
        const float DragsWithoutAPedal = 60f;
        const float FollowsTheWheels = 12f;
        const float FallsIntoTheGear = 2.6f; // while it is changed the revs fall, or are brought up, to those of the next gear

        readonly LowRangeLever _lever = new LowRangeLever();
        readonly Gearbox _box;
        readonly int _drivenWheels;
        readonly float _brakeTorque;
        float _started;
        float _hill;

        public Drivetrain(VehicleSpec spec, int drivenWheels, float brakeTorque)
        {
            Spec = spec;
            _box = new Gearbox(spec);
            Rpm = spec.IdleRpm;
            _drivenWheels = drivenWheels;
            _brakeTorque = brakeTorque;
        }

        public VehicleSpec Spec { get; }

        public float Rpm { get; private set; }

        /// <summary>1 is first gear; -1 is reverse.</summary>
        public int Gear => _box.Gear;

        /// <summary>A gear is being changed this moment, up (1) or down (-1); 0 otherwise.</summary>
        public int Changing => _box.Changing;

        /// <summary>How far the pedal reaches the engine, 0 to 1: nothing while a gear is changed or the brake is wanted.</summary>
        public float Pedal { get; private set; }

        /// <summary>How hard the engine works, 0 to 1.</summary>
        public float Load { get; private set; }

        /// <summary>The foot or the hand is on the brake.</summary>
        public bool Braking { get; private set; }

        /// <summary>0 on the level, 1 on a steep climb (VehicleSpec.ClimbTorque).</summary>
        public float ClimbHelp { get; private set; }

        /// <summary>How far low range is taken against something that holds him.</summary>
        public float LowRange => _lever.Taken;

        /// <summary>The engine has been cranked long enough to fire.</summary>
        public bool Cranked => _started >= StartSeconds;

        bool Backwards => Gear == -1;

        bool Lowest => Gear <= 1;

        /// <summary>Somebody at the controls cranks it; without him, or under water, it stops.</summary>
        public void Crank(bool wanted, float dt) => _started = wanted ? _started + dt : 0f;

        public AtTheWheels Step(OnTheRoad now, float dt)
        {
            bool againstMotion = AgainstMotion(now.Throttle, now.Forward);
            PickAGear(now, againstMotion, dt);
            float way = Backwards ? -1f : 1f;
            float pull = now.Uphill * way * Spec.MassKg * Gravity;
            float hill = Backwards ? pull : _hill;
            ClimbHelp = Spec.Steep(hill);
            float geared = now.Forward / Maths.Lerp(1f, VehicleSpec.ClimbSpeed, ClimbHelp);

            float ratio = (Backwards ? Spec.ReverseRatio : Spec.GearRatios[Gear - 1]) * Spec.FinalDrive;
            float lever = _lever.Step(dt, MathF.Abs(now.Throttle), now.Forward, now.Slip, now.Handbrake);
            if (Lowest)
            {
                ratio *= Spec.CrawlWith(geared, pull, lever);
            }

            bool cut = againstMotion || !now.EngineRuns;
            Pedal = cut ? 0f : MathF.Abs(now.Throttle) * _box.Holds;
            Load = Pedal * Maths.InverseLerp(0f, Spec.GovernedRpm, Rpm);
            Rev(MathF.Abs(geared) * ratio, dt);
            Braking = now.Handbrake || againstMotion;
            return new AtTheWheels(way * Drive(now, ratio, way, hill), Brake(now, ratio, againstMotion));
        }

        static bool AgainstMotion(float throttle, float forward)
        {
            return (throttle > PedalDown && forward < -StillRolls) || (throttle < -PedalDown && forward > StillRolls);
        }

        // Reverse, or the forward gear a driver would pick for this speed.
        void PickAGear(OnTheRoad now, bool brakes, float dt)
        {
            bool back = now.Throttle < -PedalDown && now.Forward < StillRolls;
            _box.Takes(back);
            if (back)
            {
                return;
            }

            float slope = now.Uphill * Spec.MassKg * Gravity;
            if (now.Grounded)
            {
                _hill = Maths.Lerp(_hill, slope, 1f - MathF.Exp(-3f * dt)); // the slope he feels, not every bump
            }

            _box.Step(now.Forward, MathF.Max(0f, now.Throttle), brakes || now.Handbrake, _hill, dt);
        }

        // In first and reverse the clutch slips on the way off the line, so the revs rise with the pedal before the wheels catch up.
        void Rev(float gearedSpeed, float dt)
        {
            float least = Lowest ? Maths.Lerp(Spec.IdleRpm, Spec.LaunchRpm, Pedal) : Spec.IdleRpm;
            float locked = gearedSpeed / Spec.TyreRadius * 60f / (2f * MathF.PI);
            float follows = Changing == 0 ? FollowsTheWheels : FallsIntoTheGear / Spec.ShiftSeconds;
            Rpm = Maths.Lerp(Rpm, MathF.Max(least, locked), 1f - MathF.Exp(-follows * dt));
        }

        // Full-throttle torque from the curve, scaled by the pedal, through the gears to the driven wheels; up a steep road never less than climbs it.
        float Drive(OnTheRoad now, float ratio, float way, float hill)
        {
            float stronger = Maths.Lerp(1f, VehicleSpec.ClimbTorque, ClimbHelp);
            float torque = Spec.TorqueAt(Rpm) * now.PowerLeft * Pedal * ratio * stronger * Spec.DrivelineEfficiency / _drivenWheels;
            if (ClimbHelp <= 0f || Pedal <= 0f || !now.EngineRuns)
            {
                return torque;
            }

            float least = Spec.LeastPull(MathF.Max(0f, now.Forward * way), hill) * Spec.TyreRadius * now.PowerLeft * Pedal / _drivenWheels;
            return MathF.Max(torque, least);
        }

        // With the pedal up the engine holds the vehicle back, more in the low gears: this is what makes hill descents safe.
        float Brake(OnTheRoad now, float ratio, bool againstMotion)
        {
            if (now.Handbrake)
            {
                return _brakeTorque;
            }

            if (againstMotion)
            {
                return _brakeTorque * FootBrake;
            }

            float rolls = MathF.Abs(now.Throttle) < PedalDown ? DragsWithoutAPedal : 0f;
            if (Pedal > PedalUp || Changing != 0)
            {
                return rolls;
            }

            return Spec.EngineBrakingNm * Maths.InverseLerp(Spec.IdleRpm, Spec.GovernedRpm, Rpm) * ratio / _drivenWheels + rolls;
        }
    }
}
