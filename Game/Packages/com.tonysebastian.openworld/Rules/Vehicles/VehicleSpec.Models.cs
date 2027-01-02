namespace OpenWorld.Rules.Vehicles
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
                ShiftSeconds = 0.35f,
                ShiftUpRpm = 4300f,
                ShiftDownRpm = 2000f,
                EngineBrakingNm = 6f,
                LowRange = 1.8f,
                CrawlKmh = 14f,
            };
        }

        /// <summary>
        /// A state bus of 222 inches between the axles, about half full. Published figures of a chassis of just this size, BS III: six cylinders, 5.76 litres,
        /// 135 kW at 2500 rpm, 550 Nm from 1500 to 2100, 10.9 m long, at most 80 km/h (docs/VEHICLES.md); gears and axle of an older sheet of the
        /// same chassis. Its weight with body, seats and twenty people is worked out from the chassis's.
        /// </summary>
        public static VehicleSpec Bus()
        {
            return new VehicleSpec
            {
                Name = "State bus",
                KerbWeightKg = 10300f,
                IdleRpm = 600f,
                GovernedRpm = 2700f,
                LaunchRpm = 1200f,
                LeastClimbKmh = 24f,
                TorqueCurve = new[]
                {
                    new TorquePoint(600f, 330f),
                    new TorquePoint(1000f, 460f),
                    new TorquePoint(1500f, 550f),
                    new TorquePoint(2100f, 550f),
                    new TorquePoint(2500f, 516f),
                    new TorquePoint(2700f, 380f),
                },
                GearRatios = new[] { 6.50f, 4.22f, 2.44f, 1.52f, 1.00f },
                ReverseRatio = 8.05f,
                FinalDrive = 5.857f,
                DrivelineEfficiency = 0.86f,
                TyreRadius = 0.51f,
                DragArea = 5.2f,
                RollingResistance = 0.011f,
                ShiftSeconds = 0.75f,
                ShiftUpRpm = 2200f,
                ShiftDownRpm = 1050f,
                EngineBrakingNm = 190f,
                LowRange = 1.5f,
                CrawlKmh = 9f,
            };
        }

        /// <summary>
        /// The Bullet of 350 cc with its engine and gears in one case, 2010 to 2015. The owner's manual gives every ratio: 2.15 before the gears, 3.06, 2.01,
        /// 1.52, 1.21 and 1.00 in them, 2.375 behind; 28 Nm at 4000, idling at 1050; 19.8 bhp at 5250 (docs/VEHICLES.md).
        /// </summary>
        public static VehicleSpec Bullet350()
        {
            return new VehicleSpec
            {
                Name = "Motorcycle, 350 cc",
                KerbWeightKg = 183f,
                IdleRpm = 1050f,
                GovernedRpm = 5600f,
                LaunchRpm = 2200f,
                LeastClimbKmh = 45f,
                TorqueCurve = new[]
                {
                    new TorquePoint(1050f, 19f),
                    new TorquePoint(2000f, 24f),
                    new TorquePoint(3000f, 27f),
                    new TorquePoint(4000f, 28f),
                    new TorquePoint(5250f, 26.85f),
                    new TorquePoint(5600f, 23.5f),
                },
                GearRatios = new[] { 3.06f, 2.01f, 1.52f, 1.21f, 1.00f },
                ReverseRatio = 9f, // it has none: he walks it backwards
                FinalDrive = 5.106f, // 2.15 x 2.375
                DrivelineEfficiency = 0.88f,
                TyreRadius = 0.325f,
                DragArea = 0.62f,
                RollingResistance = 0.018f,
                ShiftSeconds = 0.30f,
                ShiftUpRpm = 4300f,
                ShiftDownRpm = 1800f,
                EngineBrakingNm = 9f,
                LowRange = 1f,
                CrawlKmh = 8f,
            };
        }

        /// <summary>
        /// The Minnal: the same chassis with the stronger engine of a long-distance coach and a longer axle, because it is the fastest bus on these roads and
        /// faster than any jeep (the owner, 2027-01-02). Its real figures were not found: engine and axle are chosen, for 110 km/h.
        /// </summary>
        public static VehicleSpec Minnal()
        {
            VehicleSpec coach = Bus();
            coach.Name = "State bus, Minnal";
            coach.FinalDrive = 4.60f;
            coach.Livelier = 1.75f;
            coach.ShiftSeconds = 0.60f;
            return coach;
        }

        /// <summary>The figures for a vehicle by the short name its prefab carries, as the game drives it.</summary>
        public static VehicleSpec ByModel(string model)
        {
            VehicleSpec spec = model switch
            {
                "BajajRE" => BajajRE(),
                "Bullet350" => Bullet350(),
                "Bus" => Bus(),
                "Minnal" => Minnal(),
                _ => MahindraMajor(),
            };
            if (model != "Minnal")
            {
                spec.Livelier = model == "Bus" ? 1.3f : 1.35f;
            }

            return spec;
        }
    }
}
