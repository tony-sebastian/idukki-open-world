# Vehicles

Every drivable vehicle is defined by a `VehicleSpec` (`Game/Assets/_Project/Scripts/Runtime/Vehicles/VehicleSpec.cs`): real
figures for the engine, gearbox, weight, tyres and drag. The physics, the sound and the tests all read the same spec. Nothing
is tuned "by feel" except where a figure could not be found, and those are marked here.

## Mahindra Major (CL 550 MDI), soft top, 4WD

| Figure | Value | Source |
|---|---|---|
| Engine | MDI 3200 TC, 2523 cc turbo diesel, 4 cylinders | Wikipedia "Mahindra Major"; owner's data sheet on 4-the-love-of-jeeps.com |
| Power | 63 hp at 3200 rpm | same |
| Torque | 176.5 Nm (18 kgm) at 1500 rpm | same |
| Kerb weight | 1310 kg (CL 550 soft top 4WD); gross 1950 kg | owner's data sheet |
| Axle ratio | 3.73 : 1 | owner's data sheet |
| Transfer case | high 1 : 1, low 2.46 : 1 | owner's data sheet (low range is not modelled yet) |
| Gear ratios 1-4, reverse | 3.986, 2.368, 1.473, 1.000, 5.315 | published four-speed set for Mahindra jeeps (Team-BHP data sheet) |
| Fifth gear | 0.80 | **assumed**: the Major has a five-speed box whose ratios were not found |
| Tyres | 235/75 R15, loaded radius 0.367 m | CarDekho "Mahindra Jeep" specifications |
| Top speed | "around 120 km/h" | Wikipedia; at 3200 rpm in fourth the gearing gives 119 km/h |
| Drag area, rolling resistance, driveline efficiency | 1.70 m2, 0.018, 0.88 | **estimated** for an upright open jeep on road tyres |
| Torque curve between the two published points | see `VehicleSpec` | **shaped** to pass through 176.5 Nm at 1500 rpm and 63 hp at 3200 rpm |

What the model gives on a level road, full throttle (`VehicleSpec.FullThrottleRun`, checked by `VehicleSpecTests`): top speed
between 100 and 124 km/h and 0-60 km/h between 7 and 15 seconds. No published acceleration time was found, so that bound is a
plausibility check, not a match to a measured figure.
