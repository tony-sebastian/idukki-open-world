# Vehicles

Every drivable vehicle is defined by a `VehicleSpec` (`Game/Assets/_Project/Scripts/Runtime/Vehicles/VehicleSpec.cs`): real
figures for the engine, gearbox, weight, tyres and drag. The physics, the sound and the tests all read the same spec. Nothing
is tuned "by feel" except where a figure could not be found, and those are marked here.

## Mahindra Major (CL 550 MDI), soft top, 4WD

| Figure | Value | Source |
|---|---|---|
| Model | "Mahindra Major" by Aakash Damare (CGTrader), brought to its real size and thinned by `Tools/blender/convert_major.py`; 35,000 triangles, 6,700 beyond some 40 m; wheelbase 2.311 m, track 1.474 m, tyre 0.36 m | the model, checked against its blueprint |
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

## State bus (Minnal, Super Fast)

Figures in `VehicleSpec.Bus`; model `Tools/threejs/models/state_bus.js`; 60,000 triangles near, 21,000 in the traffic. A bus of 222 inches between the axles, as the state's bodies are built on.

| Figure | Value | Source |
|---|---|---|
| Wheelbase, length, width, height | 5.65, 10.7, 2.5, 3.35 m | the model; the chassis maker's brochure has 222 in (5.64 m) |
| Weight in the game | 10,300 kg | **estimated**: chassis 4,320 kg (brochure), body and seats about as much again, some twenty people; gross 14,660 kg (brochure) |
| Power, torque | 135 kW at 2500 rpm, 550 Nm from 1500 to 2100 rpm | the chassis maker's brochure |
| Top speed | 80 km/h | the chassis maker's brochure |
| Turning radius | 11.05 m | the chassis maker's brochure; it gives a lock of 38 degrees |
| Gear ratios, axle | 6.50, 4.22, 2.44, 1.52, 1.00; reverse 8.05; 5.857 | see `VehicleSpec.Bus` |
| Tyres | radius 0.51 m | the model (10.00-20) |
| Drag area, rolling resistance, driveline efficiency | 5.2 m2, 0.011, 0.86 | **estimated** |

## Motorcycle, 350 cc (the Bullet of 2010 to 2015)

How it was made, and how the next one is: [TWO_WHEELERS.md](TWO_WHEELERS.md).

Figures in `VehicleSpec.Bullet350`; model `Tools/threejs/models/motorcycle.js`, without the maker's name or badge. What holds it up is a rule of its own (`Rules/Vehicles/Balance`, `TwoWheels`): it leans as far as the bend
needs at its speed, 42 degrees at most, stands on its rider's feet, and rests 9 degrees to the left on its stand.

| Figure | Value | Source |
|---|---|---|
| Engine | 346 cc, one cylinder, 70 x 90 mm | owner's manual of the Bullet 350 (royalenfield.com) |
| Power, torque | 19.8 bhp at 5250 rpm, 28 Nm at 4000 rpm | owner's manuals of the same engine |
| Idling | 1050 rpm | the same |
| Gears | 3.06, 2.01, 1.52, 1.21, 1.00; 2.15 before them, 2.375 behind | the same |
| Kerb weight | 183 kg (kick start) | the same |
| Wheelbase, length, width, height, seat | 1370, 2140, 810, 1120, 800 mm | bikez.com, 350 of 2011 |
| Tyres | 3.25-19 both, radius 0.325 m | the same |
| Drag area, rolling resistance, driveline efficiency | 0.62 m2, 0.018, 0.88 | **estimated** |
| Torque curve between the two published points | see `VehicleSpec` | **shaped** |
| Sound | the auto's single cylinder, much deeper | **until there is a recording of one** |

## Bajaj RE (petrol) auto rickshaw

The three-wheeled taxi that waits at every junction. One steered wheel at the front, two driven wheels at the back, the driver
in the middle behind a handlebar, open sides. Figures in `VehicleSpec.BajajRE`; model built by `Tools/blender/make_auto.py`.

| Figure | Value | Source |
|---|---|---|
| Engine | 236.2 cc, single cylinder, four stroke | bajajauto.com, Bajaj RE specifications |
| Power | 7.6 kW (10.2 hp) | bajajauto.com (7.6 kW); trucksbuses.com gives 10.2 hp at 4500 rpm, the only rpm found |
| Torque | 19.2 Nm at 3250 rpm | trucks.tractorjunction.com, trucksbuses.com |
| Kerb weight, gross weight | 362 kg, 672 kg | bajajauto.com |
| Gearbox | 4 forward, 1 reverse | trucks.cardekho.com |
| Length, width, height | 2635, 1300, 1700 mm | bajajauto.com |
| Wheelbase, ground clearance | 2000 mm, 170 mm | bajajauto.com |
| Minimum turning radius | 2.88 m | trucks.tractorjunction.com |
| Top speed, gradeability | 65 km/h, 20% | trucks.tractorjunction.com |
| Gear ratios and final drive | 5.10, 2.90, 1.80, 1.26; reverse 5.60; final 4.60 | **assumed**: not published. Chosen so top gear gives 65 km/h at about 5000 rpm and first gear climbs 20% at gross weight |
| Tyres | 4.00-8, radius 0.205 m | **assumed**: the usual size for this class |
| Rear track | 1.15 m | **assumed** from the 1.30 m overall width |
| Idle, rev limit | 1300, 5300 rpm | **assumed** |
| Drag area, rolling resistance, driveline efficiency | 1.05 m2, 0.020, 0.85 | **estimated** |
| Torque curve away from the two published points | see `VehicleSpec` | **shaped** to pass through 19.2 Nm at 3250 rpm and 7.6 kW at 4500 rpm |

Steering lock is 42 degrees, which gives the published turning radius on the 2 m wheelbase. A three-wheeler tips over before
it slides, and keys are either down or up, so the driver's lock is limited to what 0.42 g of sideways acceleration allows at
the speed it is doing (`VehicleController._steerWithinG`): full lock in a yard, a few degrees at 50 km/h. The centre of mass
is set lower than the real vehicle's for the same reason. Both are choices made for play, not measurements.

Colours: black body, cream-yellow band along the top of the metal body, black canvas hood, as autos commonly look in Kerala.
A rule text was found that prescribes exactly this ("the hood ... painted in cream yellow and the rest of the body in black",
with a 75 mm cream-yellow band where the hood is removable) but the page did not say which state's rules it was from, so
the scheme is **to be confirmed by the owner**. The number plate is yellow, as for any hired vehicle.

What the model gives on a level road at full throttle (`VehicleSpecTests`): top speed between 60 and 71 km/h.

The speedometer on the handlebar pod works (`Dial`). Not modelled: the real machine's sequential hand gear change on the left grip and its kick/pull start, passengers, the fare
meter, the horn's own sound (it uses the jeep's), and the lean of the body on its suspension is only what the physics gives.

## Hills

- Help on steep climbs (the owner's wish, 2026-12-29): `VehicleSpec.ClimbTorque` 1.30 and `ClimbSpeed` 1.20 for every vehicle, traffic too. It comes in between a 5% and a 9% grade, never on the level or downhill.
  It belongs to the vehicle, which feels the slope it stands on; roads know nothing of it. And however steep, at full throttle neither is slower than its `LeastClimbKmh`, 40 km/h for the jeep and 35 for the auto (`LeastPull`), as far as its tyres grip.
  The gear is chosen as without it. Because of the extra pull the speed gained is 20 to 41%: the jeep up 20% goes 66 km/h instead of 47, the auto about 37 instead of 17.

- `VehicleSpec.NextGear` gets the force the slope pulls back with. It changes up only if the next gear, after the speed lost in the 0.45 s of
  the change, still pulls 15% more than the hill and is not labouring. Test: `ClimbsEveryGradeWithoutHuntingBetweenGears`, 0 to 35%, both vehicles.
- `VehicleSpec.Crawl` shortens first gear (jeep's low range 2.3, auto 1.8) only when first alone is close to failing, and fades out by
  about 15 km/h, so top speed is untouched.
- Satellite heights gave roads of 50 to 60%. `RoadNetwork.LimitGrades` holds the whole network to what is really built.
- The clutch is down during a gear change: no engine braking then, or every change on a hill loses too much speed.

## The cabin

`VehicleCabin` says where a driver's hips, eyes, hands and feet go. `ConfigureFeet` gives both ankles, how far the toes point up and the height
of the floor; the test `NothingOfTheDriverGoesThroughTheFloorOfTheJeepOrTheAuto` checks it and writes `Builds/Previews/seated_*.png`. Look at them
after any change to a vehicle, a seat or the Drive clip. A vehicle's body model holds nothing that moves: steering wheel, handlebar, dials are parts of their own.

Mirrors (`Vehicles/Mirror`) are cameras of their own: only in the driver's view, only from Medium up. `Dial.Reading` says what a dial shows: speed, fuel or heat. A tank lasts for
hours; an engine that works hard gets hot, and cools when it idles. `HandGrip` turns the hand to the rim and closes the fingers after the animation has run; `SteeringWheel.GripLie` says how the rim lies.
A picture of this must be taken at the end of a frame with the animator set to always animate: who is seen by no camera is not posed (`ShowMe` in the play tests does it).

## Damage

`VehicleDamage` follows the pattern of the big open-world games: health 100; below 55 the engine smokes and is weaker, below 25 it has less than half its power, at 0 it
burns for 7 to 11 seconds and explodes. `Cost` turns the change of speed in a crash (impulse / mass) into health: nothing below 2.2 m/s, everything in one
blow at about 75 km/h into a wall; hits near the engine cost more. The bodywork's vertices are pushed in along the blow, at most 0.32 m, in a copy of the mesh
made at the first hit, so the vehicle meshes are imported readable. Effects are one prefab (`VehicleEffects`), put on a vehicle only when first needed.
Pictures: the play test `ACrashDentsAndABadOneBurnsExplodesAndHeWakesAtHome` writes `Builds/Previews/damage_*.png`.

## Dirt

`VehicleDirt` keeps one number from 0 (washed) to 1 (covered). It grows with speed on bare ground (covered in about two and a half minutes of dry earth, 22 seconds of deep mud), a little on wet tar, and falls in rain and in water
deeper than the axles. The shader `OpenWorld/Coachwork` shows it on paint, canopy and wheels: thickest low down, in patches and splashes, dull where the paint shines. Other people's vehicles start with 5 to 60%.

## Overturned

`VehicleRighting`: a vehicle whose up points less than halfway up can be pushed over (F). It turns about its lower edge for 2.8 s and is let go on its wheels.

## Getting into vehicles

Every vehicle carries a `VehicleCabin`: where the driver sits, where the driver's eyes are, which side the driver steps out
on, what the hands hold (`SteeringWheel`, which also serves as a handlebar), and how far back the outside camera stands.
`PlayerSession` takes whichever vehicle has a door within reach (`F`), and everything else (cameras, body, hands, sound, HUD)
follows the vehicle the player is in. A vehicle with nobody in it has its engine off and its brakes on.
