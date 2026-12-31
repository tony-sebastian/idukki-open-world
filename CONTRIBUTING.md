# Contributing

## Workflow

1. Create a branch from `main`: `feature/<short-name>`, `fix/<short-name>`, `art/<short-name>`, `world/<region>`.
2. Make one logical change. Keep commits small and written as in [docs/standards/GIT.md](docs/standards/GIT.md).
3. Check it: the project compiles with no errors or new warnings, the scene plays, and the previews look right
   (`Idukki > Build > Capture Previews`).
4. Update `CHANGELOG.md` under `[Unreleased]` and any documentation your change affects.
5. Open a pull request. Describe what changed, why, and how you tested it. Attach a screenshot for visual changes.

## Definition of done

- Follows the [coding](docs/standards/CODING.md), [art](docs/standards/ART.md) and [audio](docs/standards/AUDIO.md) standards, and `Tools/lint/lint.sh` says "clean" ([checks](docs/standards/CHECKS.md)).
- What the game decides is a rule in `Scripts/Rules` with code tests; components only pass numbers in and apply what comes back
  ([decision 0009](docs/decisions/0009-rules-in-plain-code.md)). `ArchitectureTests` pass without the list of old components growing.
- No placeholder is introduced without the word `Placeholder` in its asset name.
- Every third-party asset or data source is listed in [docs/ATTRIBUTION.md](docs/ATTRIBUTION.md) with its licence.
- Runs on the minimum target (see [docs/VISION.md](docs/VISION.md)) at the Low quality tier.

## Reporting bugs

Open an issue with: build version, what you did, what you expected, what happened, and `Player.log`
(`%USERPROFILE%\AppData\LocalLow\Tony Sebastian\Idukki Open World\Player.log` on Windows).

## When something goes wrong

Search `docs/PROBLEMS.md` first. When you have fixed a fault, add its entry there in the same change: what was seen, the root
cause, the fix, and the guard (a test, a script check or a written rule) that stops it coming back.
