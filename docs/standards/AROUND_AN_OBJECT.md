# Everything round an object

Owner's mandatory rule (2027-01-02, 14:00), rule 18 of `CLAUDE.md`. He asked whether one can get out of a vehicle under water, or while it flies into the river. Nobody had gone through it:
five of eight situations were wrong. He does not want to have to ask.

## How

1. Name the object and what is being changed.
2. Write its table: one line for each situation. Begin with the questions below and strike out only what cannot happen.
3. For each line: what happens in life, what the game does (read in the code or seen, not supposed), and the test that holds it.
4. Mend what is wrong in the same change, or, if it is large, give it a line of its own in `docs/BACKLOG.md` and tell the owner.

## The questions

- **He:** inside, as driver or passenger; beside, on top of it, under it, holding it; coming to it and leaving it; hurt or knocked out in it; swimming to it.
- **It:** standing, rolling slowly, at speed, in the air, on its side, on its roof, against a wall, half over an edge, burning, wrecked, without fuel.
- **Where:** road, slope, mud, bridge, indoors, shallow water, deep water afloat, sinking, wholly under, on the bed; day, night, rain; a square of the world that is just loading or being left.
- **Between:** every way from one of these to another, above all in the middle of it, and turning back half way.
- **Which:** each kind (jeep, auto, buses, motorcycle; each person, each garment), his own and those of the traffic.
- **Who is near:** people, **children (never hit, never hurt)**, police, animals, other vehicles.
- **Played with:** keyboard, gamepad, touch; every camera; every level of graphics; saved and loaded in the middle of it.

## Tables

### Leaving a vehicle (2027-01-02)

| Situation | In life | In the game before | Now | Held by |
|---|---|---|---|---|
| Stands on the road | steps out | right | the same | `AlightingRulesTests`, `LivingPlayTests` |
| Goes faster than a walk | can jump, and is hurt by it | locked in | key held 0.35 s: leaps, keeps its speed, tumbles, hurt by the speed | `AlightingRulesTests`, `DrivingPlayTests.Leaving` |
| Flies, over land or water | jumps clear | locked in; over water he stood in the river at once | leaps in the air with its speed, falls by himself | the same |
| Floats or sinks | swims out | right | the same | `WaterPlayTests` |
| Under water, on the bed | comes out down there | set at the surface | beside it, as deep as it lies; swims up himself | `AlightingRulesTests`, `WaterPlayTests` |
| Sits in it under water | holds his breath, then drowns | breathed for ever | his breath goes | `DrivingPlayTests.Leaving` |
| It goes on without him | rolls on and stops | its handbrake went on at once | rolls till it stands, then stays | `DrivingPlayTests.Leaving` |
| Motorcycle without its rider | runs on a little, falls | rode on upright and put down its own stand | falls when it gets slow | `BalanceTests` |
| Thrown against a tree or wall | badly hurt | nothing | loses his speed there, hurt by it | `OnFootRulesTests` |
| On its side or roof | climbs out | right | the same | `AlightingRulesTests` |

### His house door (2027-01-02)

| Situation | In life | In the game before | Now | Held by |
|---|---|---|---|---|
| Nobody near | opens, shuts | right | the same | play test of buying a house |
| He stands behind it, or before it as it shuts | stops against him, or he steps aside | pressed him away | turns all the way, he stays | `HisDoorOpensThoughHeStandsBehindIt...` |
| He walks out of the leaf | solid again | | solid again | `LeafBeforeHim` |
| He turns it back half way | follows his hand | right | the same | `House.Update` |
| Somebody else stands there | as he | nobody lives in his house yet | open: when people come in | `docs/BACKLOG.md` N53 |

### Two vehicles that touch (2027-01-02)

| Situation | In life | In the game before | Now | Held by |
|---|---|---|---|---|
| Side along side, moving | scrapes past, loses a little speed, sparks | stuck, or a blow from the air | slides along, sparks | trial with motorcycle and jeep; `VehicleShapeTests` |
| Square into it | stops, dents, the rider may come off | the wheel went in first | stops at the wheel | the same; `ComesOff` |
| Against a corner | turns away from it, or hooks | square corner in the air | round bar, close corner | the same |
| One stands, one comes from behind | pushes it on | right | the same | `DrivingPlayTests.Crashes` |
| One on its side or roof | slides, scrapes | box edges | the shells touch the ground | `SettingUpright` tests |
| Over a kerb or a stone | wheels climb it | right | nothing lower than before | off-road track play test |
| A person between them | the children's rule and `SomebodyRunInto` | right | the same | `FightPlayTests` |
| In water, sinking | as on land, slower | right | the same | `VehicleInWater` tests |

### A driver of the traffic, and what is in his way (2027-01-02)

Looked at first: open traffic projects of 2025 and 2026 (hoot, wait, go round when the other lane is free, back off when close; a temper that is the driver's own). Ideas only, no code.

| Situation | In life | In the game before | Now | Held by |
|---|---|---|---|---|
| He steps into the road far ahead | stops in time | saw him, along one straight line only | sees along the road and round its bend, stops 2.5 m before him | `ADriverStopsForHim...` |
| He stays there | hoots, waits, goes round slowly | went round after 3 s at full speed | waits 9 s, backs off at a walk, past him at 20 km/h | the same; `DriversSeeHimTests` |
| He walks to the door | stays | drove off under his hand | stays up to 12 s | the same |
| His vehicle stands in the lane | goes round | went round, whoever came the other way | only when that side is free | `RoundAJeepThatStandsInHisLane...` |
| The road is shut | waits, hoots; some shove | waited | one in six shoves the vehicle, at a walk | `DriversSeeHimTests` |
| Somebody stands close behind him | does not back | backed into it | does not | the same |
| A child or anybody on foot ahead | stops, never shoves | stopped | the same, never shoves | the same |
| He is struck | thrown, hurt by its speed | nothing at all | thrown and hurt; at a walk pushed | `StruckOnFoot...` |
| He leaps off his own moving vehicle | it does not strike him | | what counts is how fast they meet | the same rule |
| The police after him | does not wait for him | right | the same | `FightPlayTests` |
| A bus | as the others, never shoves | right | the same | `Temper` is not given to it |
