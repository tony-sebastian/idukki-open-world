# Coding standard (C#)

## Layout
- One public type per file; file name = type name. Folder = feature (`Vehicles`, `World`, `Missions`), not type kind.
- Namespaces mirror folders under `Idukki` (`Idukki.Vehicles`). Editor code lives under `Idukki.Editor` and in
  `Scripts/Editor`; it must never be referenced by runtime code.
- New code area = new assembly definition only when it has a clear boundary (for example `Idukki.Platform.Steam`).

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
- One statement a line, one job a method. A method that needs section comments wants to be several methods.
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
- Zero compiler errors and no new warnings.
- Edit-mode tests for pure logic (data conversion, mission rules) in `Assets/_Project/Tests`. Add tests with the
  first system that has logic worth testing.
- Performance budget on the Low tier: 60 fps on the minimum PC in the test region; no per-frame GC allocations
  in gameplay code.
