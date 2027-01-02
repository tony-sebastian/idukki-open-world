# Checks before a push

The owner's rule (2026-12-31): the whole code at the standard of a studio, no warnings, and nobody waits ten minutes to hear of one. C# and Python alike.

`Tools/dev/setup.sh` once on a machine; from then on `Tools/lint/lint.sh` runs by itself before every push and looks at what changed. `--all` looks at everything,
`--fix` puts right what can be put right by itself. GitHub's first job runs the same on everything, and no build starts before it is clean.

| Check | With | Time for everything (2 cores) |
|---|---|---|
| C# form: one step to a line, one variable to a declaration, braces always | CSharpier (`.csharpierrc.json`) | 6 s |
| C# patterns of our own (`Tools/lint/rules`) | ast-grep (Rust) | 1 s |
| C# with every type known: slow, wasteful and doubtful code | Microsoft's analysers and Unity's, without starting Unity (`Tools/lint/types`, `.editorconfig`) | 15 s, 3 s if little changed |
| Python form and patterns | Ruff (Rust, `ruff.toml`) | 1 s |
| Python types, Blender's too | ty (Rust, `ty.toml`) | 2 s |
| Python's calculations: bands round a body, water, the checks themselves (`Tools/tests`) | pytest | 6 s |
| Lengths: a method at most 60 lines, a file 400 | `Tools/lint/size.py` | 1 s |

- **A warning is an error.** It is mended at its cause. A rule that does not fit a game is switched off by its name, in the file named above, with the reason beside it;
  never for one place, never by a comment in the code.
- `known-too-long.txt` lists the methods and files that were too long when the check began. It only got shorter and is empty since 2027-01-02; nothing is ever added.
- Unity's compiler says the same: every assembly has a `csc.rsp` with `-warnaserror+`.
- **Shared values.** The editor no longer starts the program anew for each game (nor will Unity 7). A static value of the game that changes is marked
  `[AutoStaticsCleanup]` and its class `partial`; a table that never changes, or a value the class itself sets back at `SubsystemRegistration`, is marked
  `[NoAutoStaticsCleanup]`. Unity's compiler asks for one of the two. In `Scripts/Rules` a static value may not change at all.
- What no tool sees: whether a picture or a movement is right, and what costs time on a phone. Those stay with the pictures (`docs/ANIMATION.md`) and the measurements.
- Changing the form of code without changing what it does: compile before and after (`dotnet build -c Release`, deterministic) and compare the assemblies byte for byte.
  Python: compare `ast.dump`; where that cannot be the same (a function divided), make the models with both and compare them: `Tools/dev/same-models.sh <what>` (P-0078). The
  world: import it before and after and compare the `IDUKKI_` lines of the log.
- **Dividing a long method.** Its parts get names that say what they do. Where they share many values, the method becomes a small class of its own, nested in the one it came from,
  in a file `Owner.Part.cs`; what it shares are that class's fields.

Shell scripts are checked by ShellCheck (`.shellcheckrc` says what is off and why), the Three.js models by Biome (`Tools/threejs/biome.json`: form and patterns). The rules of the game are tested in the same run (`dotnet test Tools/quick`), and the plan of the world where Unity is installed
(`dotnet test Tools/quick/planning`).

## Secrets (the owner, 2027-01-02)
The repository is public. No password, key, token, login cookie or file that holds them comes into it, and no script that fetches with a login either: those are in the owner's private Claude skill `idukki-game-logins`.
What GitHub needs is a secret of the repository there and reaches a job through its environment. `Tools/lint/secrets_search.py` looks at every push twice: the hook here, and `.github/workflows/secrets.yml` there (also for
documents, and in every commit of the push). It names file and line, never the secret. On that day the whole history, 268 commits, was read: nothing found, also none of the 69 real keys and cookies known to the workspace.
If one ever gets in: it is changed at once where it belongs (a secret that was public for a minute is known), then taken out.
