# Two-wheelers: how the next one is made

For every motorcycle, scooter, moped and bicycle after the first (the 350 of N46). The first took a night, because balance, stand, seat, hands and clothes were all found out on the way. They are found
out now: **copy, fill in the measures, run the checks in this order.** When something here proves wrong or too short, it is mended here in the same change.

What exists already and is used again as it is: `Rules/Vehicles/Balance` (what holds it up), `Runtime/Vehicles/TwoWheels` (fork, stand, pivot), `VehicleController` (engine, gears, wheels),
`VehicleCabin.ConfigureAstride`, `Rules/Dress/Shown` (what of him and his clothes is drawn), `Tools/blender/astride.py`, the tests. **None of them is copied for a second machine.**
What a machine has of its own: a model, a `VehicleSpec`, a factory, perhaps a shape of the mundu.

## The order

| | Step | Done when | The first one took |
|---|---|---|---|
| 1 | Measures and photographs | the table below is full, each number with its source | 15 min |
| 2 | Model in Three.js | five pictures looked at | first picture 5 min, good about 1 hour |
| 3 | `VehicleSpec` and factory | it stands on its wheels in the yard | 30 min |
| 4 | Stand and balance | the log of lean says so, standing, bending, parked | 2 hours (now: minutes) |
| 5 | He sits on it | both hands **measured** on the grips, knees beside the tank | 1 hour |
| 6 | His mundu rides up | flat colours clean from ten sides | 5 hours (now: about 20 min) |
| 7 | Sound, lights, needle, dirt | heard and seen in the game | |
| 8 | Tests, documents | `lint.sh` clean, code tests green, play test written | |

## 1. Measures
Published figures first (owner's manual, then bikez.com or the like), photographs only looked at. Needed: wheelbase, length, width over the bar, height, **seat height**, tyre size (gives the radius),
clearance, kerb weight, power and torque with their speeds, all gear ratios with primary and final drive, rake of the fork, where the rests are, which side stand and kick-start are on.
They go into `docs/VEHICLES.md` with sources; what is estimated is marked so. No maker's name, badge or tank lettering.

## 2. Model
Skill `threejs-models`. Begin with a copy of `Tools/threejs/models/motorcycle.js` and its folder (`frame`, `engine`, `front`, `wheels`, `shared`): `shared.js` holds the measures, change those first.
Parts of their own, each with its origin at its hinge: `Body`, `Steering` (bar, upper fork), `Legs` (slide in the fork), `Wheel` (front), `WheelRear`, `Stand`, `Kick`.
- **The stand of the model must be longer than it looks right**: the machine has to lean on it. With the machine upright its foot goes into the ground.
- A dial shows a scale that fits the machine (`Tools/assets/make_dial_numbers.py`), with its needle apart.
- A scooter: a floor for the feet instead of a tank, body over the rear wheel, small wheels. A bicycle: cranks and pedals are two more parts (see the end).

## 3. Factory
Copy `MotorcycleFactory.cs`; the numbers at its top are the machine:

| Number | The 350 | How it is found |
|---|---|---|
| `Ride` | 0.45 | height of the prefab's origin over the ground, near the middle of its weight; taken off every y |
| `Radius`, `HalfBase` | 0.325, 0.685 | tyre size, half the wheelbase |
| `Travel`, springs | 0.11; 11,000 and 15,500 N/m | spring = weight on that wheel with a rider, over half the travel, or a little more; damper 0.085 of it |
| `Rake`, `s_head` | 27 degrees, the foot of the bar | photograph from the side |
| `Cushion` | 0.816 | seat height, pressed in |
| `s_standHinge` | | from the model's `.json` |
| Middle of the weight | (0, 0.08, -0.06) from the origin | about 0.5 to 0.55 m over the ground with the engine in it |
| `TwoWheels.s_turns` | (32, 28, 12) kg m2 | how hard it is to turn, **with a man on it**. By its narrow boxes alone it spins like a stick. A light scooter about two thirds, a bicycle a third. It is one number for all now: the second machine makes it a setting |

Two wheels are two `WheelCollider`s in the middle line; a tyre that leans grips by its shape too (sideways 1.9).

## 4. Balance and the stand
- **It tips over the line on which its tyres stand, not about its own middle.** So the same push turns it *and* moves its middle aside (`TwoWheels.FixedUpdate`). Turned alone it is four times too weak;
  made stronger it shakes itself to pieces (P-0122).
- It leans by the bend: `atan(v² · tan(steer) / wheelbase / g)`, 42 degrees at most. Never by the key that is pressed: then it is a picture that tilts.
- **The stand really bears:** a small ball of its own at the foot, there only when the stand is all the way down. Parked, nobody else holds it. Over 24 degrees it has fallen, and nobody picks it up.
- The foot of the stand reaches out **28 cm** and the machine rests 7 to 11 degrees over (`IDUKKI_STAND` in the log of the import). At 20 cm its own springs lifted it over to the other side.
- His feet (`FeetDown`): under 1.4 m/s they hold it, also against turning on the spot.
- **First tries write lean and speed at every step (`ZE` lines), not every half second**: shaking to pieces takes ten steps.
- Looked up afterwards, 2027-01-02 (rule 15 asks for it before): SanAndreasUnity has no bicycle or motorcycle that rides, only the word in its list of vehicles; open projects of 2025 and 2026 lock the body upright and
  tilt the picture, or tip it fore and aft only; the well-known script of Unity's forum pulls it upright and does not lean it. Nothing there is better than this. **Worth having from them: in a hard crash it goes down and he comes off** (backlog N46 g).

## 5. He sits on it
- Hips at the seat's lowest place, **far enough forward that his arms reach**. An arm that does not reach stops short without a word and the hand hangs in the air (P-0123). Shoulder to grip at most 58 cm.
- `ConfigureAstride(degrees)` bows him from the hips: 13 for the 350, about 0 to 5 on a scooter, 20 to 30 on a sporting one.
- Feet on the rests, and so far out that the knees are **beside** the tank (20.5 cm from the middle for a tank 30 cm broad).
- The wrist is behind the middle of the grip: `ConfigureHandlebar`.
- **Measured, both hands**, with `ZZBones`: every hand under 10 cm from its grip by the wrist, no finger over 6. Then both looked at enlarged. A picture of the whole man is not a check.

## 6. His clothes
**Why a mundu needs a shape of its own.** In the game clothes follow his bones like a second skin; only hems move as cloth, and only his legs have capsules for it. A closed cloth round both legs must strike
tank and seat and ride up over the thighs. That is worked out beforehand with real cloth physics, body and machine as solids, and is then one more part of his figure: `MunduAstride`.

**Is a new shape needed?** Put him on the new machine with the one that exists and look from ten sides in flat colours. Tank and seat of much the same breadth and height: it fits. A scooter without a tank,
or a bicycle with its bar between the knees: it does not.

**A new shape** (the workshop is `Licensed/Making~/mundu`, unlocked with the key; about 20 minutes, most of it waiting):
1. `ZZBones`: how his bones lie on this machine. The directions go into `SEAT` (`Tools/blender/astride.py`) and `DIR` (`astride_pose.py`); a second machine makes `SEAT` a table by name.
2. `astride_measure.py`: the machine's `Body` FBX as triangles. In `astride_cloth.py` the line `Q=np.c_[...]` puts it under him: how far his hips are behind its middle, and how high over the ground.
3. `astride_pose.py` (in Blender), then `python3 astride_cloth.py 150`. The machine comes up from below into the hanging cloth, as sitting down on it does. 2 minutes.
4. `astride_look.py`: six sides. Then `astride_back.py`, `astride_add.py` (Blender): onto his figure.
5. Flat colours in Unity: `touch /tmp/flat; orbit.sh`. Then as it is.

**What made the cloth look like cloth, and what did not:**

| Seen | Cause | What is done |
|---|---|---|
| Shards and creases at hips and back | points pushed out of the body one by one, each its own way | ironed a little after **every** push; what one point is pushed its neighbours go with it. More room made it **worse** |
| Large grey patches on a smooth cloth | normals worked out in the standing shape | taken from the seated cloth and carried back: `light_from_the_seat` |
| Pale tatters over the shirt's hem | the inner layer's edge as high as the outer one's | it ends 18 mm lower |
| The shirt's tail under him on the seat | the hem ended above the cushion | behind him the hem sinks 3.5 cm into the cushion, as under a man's weight |
| Stands up in a roll at his hips | the cloth he sits on had nowhere to go | what hangs behind is taken 42 % shorter as he comes down |

**A long mundu needs no shape:** one folds it up before getting on (the owner, 2027-01-02; `FoldsFirst`). Worked out long it lay over the whole tank, in the way of the bar.

**What lies under it is not drawn** (P-0124). No spot is ever mended by pressing skin in or letting cloth out on a seat: what nobody can see there is left out by the rule (`Shown.Skin`, `Shown.BoxerLeftOut`), and it is
there again as soon as the eye is low or he swims or climbs.

## 7. What else a vehicle needs
Sound (a real recording with its licence), headlamp, tail lamp, indicators, needle, splashes, `VehicleInWater`, damage, shadow (`_Rim` is left out of it: spokes cost 3,000 triangles), the passenger's place, a name in
the credits for every part. Cost measured on every level. Kept clean if it is his: `_DirtFrom`.

## 8. Checks before he sees it
- [ ] Import log: `IDUKKI_STAND`, 7 to 11 degrees.
- [ ] It stands ten seconds without creeping, and falls when the stand is taken away.
- [ ] Straight on, lean within 4 degrees; in a bend 12 to 42; braked to a stop, upright on his feet; he gets off and it is on its stand.
- [ ] Both hands and both feet measured, then looked at enlarged.
- [ ] Ten sides in flat colours (shirt, mundu, skin, boxer each its own): no patch of one inside another, no boxer anywhere. Mundu folded, mundu long, without a shirt.
- [ ] Ten sides as it is, **and from both sides while it rides** (`s_*` of `orbit.sh`, 34 and 44 km/h): elbows down and beside him, the same as at rest (P-0126).
- [ ] The first picture after he was out of sight shows his shirt on him (P-0125).
- [ ] A play test like `HisMotorcycleStandsInTheYardAndRides`; tests of any new rule.
- [ ] `docs/VEHICLES.md`, `docs/ATTRIBUTION.md`, `CHANGELOG.md`, this file.

## Still open for all of them
- Getting on and off, the heel on the stand, the ball of the foot that flicks it up, the kick-start: real film first (rule 12).
- He comes off in a hard crash.
- **A bicycle besides:** cranks that turn with the wheel, feet that go round with the pedals (the rests move: `ConfigureFeet` each picture from the crank's angle), no engine (its power is his: about 100 W for long, 300 W uphill),
  standing up on the pedals, a bell. A mundu on a gents' bicycle is folded up or tucked; look at film.
