# 0009 The game's rules live in plain code the engine cannot see

Date: 2026-12-30. Asked by the owner, in his words: "we are only in the beginning of the game development... make sure the code is
cleanly separated from MonoBehaviour glue so that in future, if I want to migrate to Unreal Engine, I should be able to do it very
easily... the test cases also will become faster... this is going to be a major rule." And on speed, settled the same night: "Like how
the experienced people write, they write clear code. Make sure it's proper. Measure it right and test it properly, and then optimize it
later." And: "make sure you are enforcing this kind of development going forward everywhere."

## Where the code stood

82 components in `Idukki.Runtime` deciding 3,186 things between them (every `if`, loop, case, `&&`, `||` and `? :`), 41 of them more than 25 each; the largest (`Person`, `PlayerWalker`, `Weather`,
`TrafficDriver`, `VehicleDamage`, `BirdLife`, `VehicleController`) are the rules themselves. So most behaviour could only be tested by
playing: 78 play tests in 32 minutes against 122 code tests in 2 minutes. Much of it is written many statements to a line, against
`docs/standards/CODING.md`.

## What others do (read before deciding)

- Unity's own guidance is the "humble object": logic that does not use the Unity API goes into a separate class the component refers
  to; plain C# classes can be shared with .NET code outside Unity.
  https://unity.com/blog/technology/unit-testing-part-2-unit-testing-monobehaviours ,
  https://unity.com/how-to/how-architect-code-your-project-scales
- The boundary is enforced by an assembly definition with `noEngineReferences`.
  https://docs.unity3d.com/Manual/assembly-definition-file-format.html
- A studio that keeps gameplay in a library with no reference to Unity reports simpler tests, clearer ownership and faster work after a
  painful split; its costs were data kept twice, engine features (triggers, coroutines) written again for gameplay, and an interface
  for every engine call being too heavy to keep up. https://gamedeveloper.com/programming/separation-of-gameplay
- How the two sides talk: the engine polls the simulation's state each frame and shows it; the simulation asks the host for a few
  services only. https://bootrako.github.io/decouple-game-from-engine/
- The external skills kept with this project say the same and warn against overdoing it: "prefer a few meaningful seams over
  abstraction for its own sake", "a few meaningful assemblies over many tiny ones" (`Besty0728_Unity-Skills`: `testability`,
  `asmdef`, `architecture`).

## Decision

1. **One assembly for the rules: `Idukki.Rules`** (`Game/Assets/_Project/Scripts/Rules`), with `noEngineReferences`. The compiler
   refuses `UnityEngine` there. `Idukki.Runtime` refers to it; it refers to nothing. (Not named `Idukki.Core`: that namespace already
   holds the saved settings, which are Unity code.)
2. **A rule is what the game decides**: how fast he wades and when he swims, how long his breath lasts, what a fare pays, what he is
   wearing, what a crash costs, what the weather does next, what a person does next. It keeps its own state, is stepped with a time
   step and plain inputs, and gives plain results. Vectors are `System.Numerics`. It reads no clock, no global, and no random number
   it was not given.
3. **A component is glue**: it reads input and the scene, hands the rule numbers, and applies what comes back to the transform, the
   animator and the sound. It decides nothing about the game.
4. **The engine keeps what it is good at**: physics contacts and queries, animation, cloth, rendering, audio. The rule is told the
   result as numbers ("the water here is 1.4 m deep and flows east at 0.6 m/s"), never handed a `Transform` or a `Collider`. No
   interface is written for every engine call; a rule that truly needs to ask the world something gets one small interface.
5. **State is not kept twice without need**: the rule owns what is a rule (what he is doing, breath, health, money, what he wears,
   time of day); the engine owns positions it resolves itself (the character controller's collisions) and tells the rule.
6. **Tests**: every rule has code tests that run in milliseconds, written with it. A play test is kept or written only for what
   needs the engine running (contacts, animation, what is drawn).
7. **Speed, as settled with the owner**: clear and correct first; tested; each moved system's cost measured (time for a step, and that
   a step allocates nothing) and the number written into the skill's performance note; heavy optimisation only where the measurement
   shows it is slow.
8. **Old code moves system by system**, never half a system. Each move: code tests written first from what today's play tests and
   code say it does; the rule moved without changing behaviour; the component cut down to glue; play tests green; cost written down.
   Faults are fixed after the move, in the rule, with a test that shows the fault first.

## How it is enforced (not left to good intentions)

- The compiler: `noEngineReferences` on `Idukki.Rules`; warnings are errors there as everywhere.
- `Tests/Editor/ArchitectureTests.cs`, run locally and on GitHub with every push:
  - the rules assembly has `noEngineReferences` and refers to no other assembly, and no file of it names the engine;
  - the rules are written one statement to a line, no line longer than 160 characters;
  - **no new component may hold rules**: a component that decides more than 25 things must be on the list
    `docs/standards/components-holding-rules.txt`, each with the number it decides. A listed component may not decide more than its
    number, and a component that has been cut down must be taken off the list. The list only gets shorter.
    What is counted are decisions (`if`, loops, cases, catches, `&&`, `||`, `? :`). The first night it was statements, and that was
    wrong twice over: it counted `using` lines, and it punished exactly the rewriting this decision asks for, because giving a
    condition a name or a declaration a line of its own adds statements and decides nothing. By decisions, every component that
    lost rules that night got smaller, however it was rewritten.
- `docs/standards/CODING.md` (the rule for people and agents), `CLAUDE.md` and `AGENTS.md` (read by every agent first), the project
  skill (rules never broken, the standard loop), `CONTRIBUTING.md` (definition of done), `docs/ARCHITECTURE.md` (where things are).

## Order

| Step | System | Done when |
|---|---|---|
| 1 | Water on foot: wading, swimming, breath (`PlayerWalker`'s water part) | **done 2026-12-30**: rules in `Idukki.Rules.Water` with code tests; water play tests green; the owner's water fault (backlog N6) fixed in the rule with tests |
| 2 | What he wears (`Mundu`, dress shop state; backlog N4a) | **done 2026-12-30** (`Rules/Dress`); the keys for taking clothes off (N4a) are still to come |
| 3 | The rest of `PlayerWalker` (pace, jumping, falling, landing, tricks, climbing decisions) | **partly 2026-12-30**: every figure and formula is a rule now (`Rules/OnFoot`: `Stride`, `Landing`, `ClimbOver`, `Acrobatics`) with code tests, movement play tests green. **Still in the component: the order of things** (which of walking, jumping, falling, rolling, climbing he is in, and when it changes). That is to become one rule stepped in two halves, before the engine moves him and after it reports what he touched; until then `PlayerWalker` stays on the list |
| 4 | Health and damage (`PlayerHealth`, `VehicleDamage`) | the player's health (`Rules/Body`) and the state of a vehicle (`Rules/Vehicles/Condition`) **done 2026-12-30**; dents, glass and effects stay in `VehicleDamage`, which is the engine's work |
| 5 | Vehicles' figures (`VehicleController`: engine, gears, torque; wheels stay the engine's) | `VehicleSpec` **moved 2026-12-30** (`Rules/Vehicles`); what `VehicleController` decides to come |
| 6 | Money and work (`FareWork`, `GoodsWork`, `HomeLife`) and saved state | what work pays (`Rules/Work/Fares`) and the course of a ride (`Rules/Work/Ride`, the first rule that asks the world through a small interface) **done 2026-12-30**; the course of a delivery (`Rules/Work/Delivery`) **done 2026-12-30** too; the home (`HomeLife`) to come |
| 7 | People (`Person`, `Passersby`, `Fighter`), traffic decisions, law | |
| 8 | Weather, daylight, festival calendar | the clock of the day, sun and moon, the festival calendar and the drummers' beats **done 2026-12-30** (`Rules/World`); the light of each hour and the weather to come |
| 9 | Birds, fish, crocodile: what they decide | |

The list gets shorter at every step. How far this has come is measured by two numbers: the components on the list, and the
decisions all components make between them. At the start: 41 components, 3,186 decisions. After the first night (2026-12-30):
40 components, 3,079 decisions; seven rule folders (`Water`, `Dress`, `Body`, `Vehicles`, `Work`, `OnFoot`, `World`) and 94 new
code tests that need no engine (266 where there were 172). The next morning's first new behaviour went in the same way, rule first:
`Rules/Vehicles/LowRangeLever` (a driver held by a ledge takes low range) with five code tests, and one line of glue in
`VehicleController`, whose count of decisions did not move. Then his home (`Rules/Home`: what a bed, a door for sale and a counter
offer, what the key does there, what is said, the notice that goes away, the dark of sleep, his vehicle in the yard; six code tests):
`HomeLife` went from 51 decisions to 35. Then the weather (`Rules/World`: `WeatherCourse`, which weather follows which, how long each lasts, the air between two weathers,
the wet ground and what a wheel holds on it, the wind; `Lightning`; `RainFall`; `Overcast`; eight code tests): `Weather` went from
89 decisions to 71 and shows and sounds what the rules say, with chance handed in as numbers so the same numbers give the same
weather. And the light of each hour (`Rules/World/HourLight`: the colours of sky, horizon, ground, haze and sun by the sun's height, the
moon's light, lamps, stars, the morning's mist, the sun behind the ridge; six code tests; the colour tables carried over number for
number, and the approved pictures still match): `Daylight` went from 38 decisions to 28. That makes 40 components, 3,035 decisions,
eight rule folders and 291 code tests. Item 5 of the order (weather and the light of each hour) is done. A vehicle's lamps followed (`Rules/Vehicles/Lamps`, five code
tests; `Headlamps` 39 down to 26), the lamps of the evening (`Rules/World/EveningLamps`, four tests; `NightLights` 47 down to 44) and
the people who walk the roads (`Rules/People/RoadWalkers`, five tests; `Passersby` 57 down to 46): 40 components, 3,008 decisions,
nine rule folders, 305 code tests. The game's log (the owner's request of 2026-12-30) was written this way from the start: a tenth
folder, `Rules/Diagnostics` (how much is written, how a line reads, what the frames came to, a wait in frames, which old files go;
12 code tests), and a new component, `Diagnostics/Diary`, that decides 21 things, all of them "has it changed" and "is Unity ready".
319 code tests run here. With Mixamo's swims came `Rules/Water/Strokes` (which movement he makes in the water; `PlayerBody` 133 down to 132): 320 code tests. With the dive and the rising in the shallows came `Rules/Water/HeadFirst` and `Rules/Water/Landfall` (`PlayerBody` 132 down to 131, though it does more): 325 code tests. With getting out of a vehicle in water came `Rules/Vehicles/Alighting` (`PlayerSession` 101 down to 100): 329 code tests. Diving by where he looks went into `Swimming.Pull` with one more: 330.

**Finished 2026-12-31 (the owner: "by today night, I need to complete the refactor completely").** The list is empty: no component decides more than 25
things, and `ArchitectureTests` refuse any that does. All 89 components together decide 1,221 things (3,186 at the start); 159 files of rules in 16 folders
decide 1,232 and cannot see the engine; 707 code tests run. The largest, `PlayerWalker`, went from 95 that morning to 18: the order of things on foot is
`Rules/OnFoot/Afoot`, and what moves him is in parts (`WalkParts`: on dry land, in the water, along a wall, up on something).

What is left on the engine's side, said plainly: the parts beside the components (`...Parts` folders, meshes, effects, looking about in the world with rays)
hold 1,356 decisions that are not rules of the game but the engine's work: is there ground here, is it in view, which bone, which sound. Another engine needs
those written again. New behaviour still begins as a rule; a part that grows a rule of the game gives it to `Scripts/Rules`.

## What this does and does not buy (said to the owner, and accepted)

- Tests of rules run in milliseconds instead of minutes, and a fault is either in a rule or in the glue.
- A move to another engine becomes easier, not easy: the rules carry over (to Godot as C#; to Unreal they are rewritten in C++,
  which is quick for clean logic), but scenes, materials, shaders, animation setup, physics tuning and the world's build tools
  belong to the engine and are made again.
- It costs some state kept on both sides and a little editor convenience (a rule's fields are not tuned in the Inspector unless the
  glue hands them in).
