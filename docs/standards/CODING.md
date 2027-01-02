# Coding standard (C#)

## Rules and glue (the major rule; decision 0009)
This comes before everything else in this file. It is checked by the compiler and by `Tests/Rules/ArchitectureTests.cs`.
- **A rule is what the game decides** (how fast he wades, when he swims, how long his breath lasts, what a fare pays, what he wears,
  what a crash costs, what the weather does next). Rules live in `Scripts/Rules` (assembly `Idukki.Rules`), which cannot see the
  engine: `UnityEngine` does not compile there.
- **A component is glue.** A `MonoBehaviour` reads input and the scene, hands the rule plain numbers, and applies what comes back to
  the transform, the animator and the sound. It decides nothing about the game. An `if` in a component that is about the game, and
  not about Unity being ready, belongs in a rule.
- **What collides has the simplest shape that will do** (the owner, 2026-12-31). A person: one capsule to walk with and be run into, and a capsule for each part of the
  body (`BodyShape`), worked out only for whoever stands within reach of a blade or a fist; what a hit does goes by the part (`Rules/People/BodyPart`). A vehicle: a few
  boxes and wheel colliders, never its own mesh. What never moves (ground, houses, bridges): its mesh or boxes. Cloth: capsules under it. Read for this:
  SanAndreasUnity (a collider on every bone, damage by bone) and Unity's FPSSample (the same, switched on only when it is asked).
- **The engine keeps what it is good at**: physics contacts and queries, animation, cloth, rendering, audio. A rule is told the result
  as numbers ("the water here is 1.4 m deep and flows east at 0.6 m/s"), never handed a `Transform` or a `Collider`. No interface per
  engine call; a rule that truly must ask the world something gets one small interface.
- **A rule can be tested alone**: it keeps its own state, is stepped with a time step and plain inputs, uses `System.Numerics` for
  vectors, and reads no clock, no global and no random number it was not given.
- **Order of work for anything new**: 1. the rule with its code tests; 2. the glue; 3. a play test only if the engine must be running
  to show it works; 4. its cost measured and written down.
- **Speed**: write it clear and correct, test it, measure it, then optimise what the measurement shows is slow. Never optimise in
  advance at the price of readability. A rule's step allocates nothing (tested with `Is.Not.AllocatingGCMemory()`).
- **Components that still hold rules**: none since 2026-12-31. They were listed in `docs/standards/components-holding-rules.txt` with the number of things
  each decides (its `if`, loops, cases, `&&`, `||` and `? :`). The list stays empty: a component that decides more than 25
  things fails the tests, a listed one may not decide more than it does, and one that has been cut down is taken off the list in
  the same change. Decisions are counted and not statements on purpose: giving a long condition a name adds a statement and decides
  nothing more. Old code is moved a whole system at a time (order in decision 0009).

## The core and the game
What any open-world game could use as it is goes into the package `Game/Packages/com.tonysebastian.openworld` (`OpenWorld.Rules`, `OpenWorld.Runtime`, its tests in `Tests/Rules`); what speaks of this land, its people, its story or its screens goes
into `Assets/_Project/Scripts` (`Idukki.*`). When unsure: into the game. The core cannot name the game; what it needs of it, it asks for by an interface (`IHim`, `IKept`) or is handed (decision 0013).

## Who may use whom

The folders of `Runtime`, in the core and in the game alike, stand on one another. Each may use those below it and never one above it (`LayersTests` fails the run otherwise):

`Core` < `Controls` < `World` < `Rendering` < `Audio` < `Vehicles` < `People` < `Cameras` < `Player` < `Combat` < `Nature` < `Animals` < `Life` < `Diagnostics` < `DevTools` < `UI` < `Pictures`

`Scripts/Rules` lies under all of them. When a lower part needs something of a higher one, turn it round, in the first of these ways that fits:

1. **Ask less.** Often a fact is enough, and it is there already: `Outside` (rain, wet, hour, is there ground), `Drawn` (the level of graphics), `Him` (where the player is, on foot or in what, hurt him).
2. **Say what happened** and let the higher one listen: an event (`SomebodyRunInto.ByHim`; the police listen).
3. **Say what is needed**, as an interface beside the one who needs it, and let the higher one be that: `ISomebody` (whom a vehicle can meet), `IWalks` (what a camera must know of his walk), `IWearer`, `IStrikes`, `IMovableLights`.
4. **Move it**: it stood in the wrong folder (traffic, police and passers-by are `Life`, not `World`).

Asking for a part by `.Instance` is for the few that exist once (controls, world, levels). Their number only goes down; the test holds it. Hand a part what it needs in `Configure` or the constructor instead.

## Logging
- Runtime code says what it does through `Diagnostics.GameLog` (`Say` for an event, `Note` for what changes seldom, `Always` for what
  every log needs), with a short area name: `GameLog.Say("menu", "page " + page)`. Never a bare `Debug.Log` in `Scripts/Runtime` (the one exception is `WorldStreamer`'s `IDUKKI_STREAM` lines, which the build checks read);
  `Debug.LogWarning` and `Debug.LogError` stay for what is wrong, and reach the same file with where they happened.
- One line per event, never one per frame. What must be watched every frame is compared as numbers and written only when it changes
  (`Diagnostics/Diary.Watch`); a line builds its text only when it is written.
- Every new screen, setting, vehicle action or save path gets its line in the same change. A fault that a log sent in could not
  explain is fixed twice: the fault, and the line that was missing.
- A log line adds no decision to a component. What a line looks like, how much is written and which files are kept are rules
  (`Rules/Diagnostics`), with code tests.

## Layout
- One public type per file; file name = type name. Folder = feature (`Vehicles`, `World`, `Missions`), not type kind.
- Namespaces mirror folders under `Idukki` (`Idukki.Vehicles`). Editor code lives under `Idukki.Editor` and in
  `Scripts/Editor`; it must never be referenced by runtime code.
- Assemblies: `Idukki.Rules` (no engine), `Idukki.Runtime` (glue and what belongs to the engine), `Idukki.Editor`, the two test
  assemblies. Another assembly only for a clear boundary (for example `Idukki.Platform.Steam`).

## Naming
| Thing | Style | Example |
|---|---|---|
| Types, methods, properties, events | PascalCase | `VehicleController`, `Recover()` |
| Private and serialized fields | `_camelCase` | `_motorTorque` |
| Locals and parameters | camelCase | `steerAngle` |
| Constants | PascalCase | `SampleStep` |
| Interfaces | `I` prefix | `IPlatformServices` |
| Booleans | read as a question | `isGrounded`, `HasFuel` |
Units go in the name when not metres, seconds or degrees: `SpeedKmh`, `_topSpeedKmh`.

## Shape
- One statement a line, one variable a declaration, braces always (CSharpier writes it so). One job a method: at most 60 lines, a file at most 400
  ([CHECKS](CHECKS.md)). A method that needs section comments wants to be several methods.
- A long condition gets a name (`bool byWater = ...`). A line longer than about 160 characters is split.

## Unity rules
- Serialize with `[SerializeField] private`, never public fields (data-only components such as `WorldPlace` excepted).
- `sealed` by default. Cache component lookups in `Awake`. No `Find*` calls or allocations in `Update`.
- Physics in `FixedUpdate`, input reads and visuals in `Update`, cameras in `LateUpdate`.
- Input only through the Input System, only inside `*Input` classes.
- No magic numbers: tunables are serialized fields with sensible defaults; fixed values are named constants.
- Every public type has a one-line `///` summary saying what it is for. Comment why, not what.
- No store, platform or network API calls outside `Platform/` implementations.
- Dev-only features (`DevTools/`, `DevHud`) must be removable: nothing in gameplay code may depend on them.

## Quality gates
- `Tools/lint/lint.sh` says "clean" ([CHECKS](CHECKS.md)): no errors and no warnings, the compiler's or any analyser's.
- Every rule has tests in `Assets/_Project/Tests/Rules`, written with the rule: an assembly that cannot see Unity either. `dotnet test Tools/quick` runs them all in seconds without Unity; Unity runs them too. What needs Unity's
  types but no running game is in `Tests/Editor`. What the world builder **decides** goes into `Scripts/Planning` (decision 0012), which builds nothing, with tests in `Tests/Planning` (`dotnet test Tools/quick/planning`). Play tests are for what needs the
  engine running.
- `ArchitectureTests` pass: the rules cannot see the engine, are written one statement to a line, and no new component holds rules.
- What we draw ourselves (`Graphics.RenderMesh...`) chooses by `eye.cullingMatrix`, never by the eye's own place and angle: the view from above lends itself another's (P-0131).
- Performance budget on the Low tier: 60 fps on the minimum PC in the test region; no per-frame GC allocations
  in gameplay code. Cost is measured, not assumed: optimise what measures slow, after it is correct and tested.

## Faults

A fault is fixed at its root, and the fix comes with a guard: a code test where a rule was wrong, a play test or a script check
where the engine or a tool was. Its entry goes into `docs/PROBLEMS.md` in the same change (seen, cause, fix, guard). Search that
file before hunting a cause; read its "Know before you start" before beginning on an area.
