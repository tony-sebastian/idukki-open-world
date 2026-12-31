namespace Idukki.Rules.Vehicles
{
    public sealed partial class VehicleSpec
    {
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
    }
}
