# Hand-over

For whoever picks this project up next, person or agent. Read this after `CLAUDE.md` and the project skill
(`.claude/skills/idukki-game/SKILL.md`); it says where things stand, what to do next and what goes wrong.
Keep it true: when a task here is done, move it to `CHANGELOG.md` and delete it from this page.

## Where things stand
- `main` builds on GitHub: the world is imported, 91 edit tests and 17 play tests run, and only then is the Windows game
  built. A failed test means no game.
- Playable: the Perinjamkutty area (3.2 km x 2.9 km) on real elevation, roads with junctions and bridges, a jeep and
  auto rickshaws to drive, walking, people to talk to, birds, a settings menu with graphics levels and key mapping.
- Never done: a run on a real PC with someone watching the frame rate, and Claude hearing any sound (the owner listens and marks it). This
  workspace has no graphics card and no sound card. Treat every number about speed or loudness as unproven.

## How to work, every time
1. `Tools/skills/update_skills.sh`, then read the project skill.
2. Make the change. Compile before any long run.
3. `Tools/dev/check.sh` (import, edit tests, play tests). All must pass.
4. Look at pictures: `Idukki > Build > Capture Junctions` after road work, `Tools/dev/shots.sh` for the real game.
   Tests do not see everything: earth showing through roads was at 2% of the road surface while every test passed.
5. Changelog, docs, skill; commit to `main`; push (unless the owner has said to hold).
6. Tell the owner what was done, with a picture, and what is still wrong.

## Next tasks, in order
Each has a check that says when it is done. Do one at a time.

1. **Numbers on the dials** of the jeep and the auto (0 to 120 and 0 to 80 km/h), readable from the driver's seat.
   *Done when:* a play test reads the needle against the vehicle's speed at three speeds, and `player_driver.png` and
   `player_auto_driver.png` show the numbers.
2. **Place names on the minimap and a full-screen map** (key `M`). *Done when:* a play test opens the map, finds the
   label "Perinjamkutty" and closes it, and the key appears under Settings > Controls.
3. **Layers for physics.** Vehicles, people and scenery each on their own layer; every raycast passes a mask instead of
   `~0`. *Done when:* no `~0` is left in `Scripts/Runtime` and all tests pass.
4. **The last road steps** (two places, listed with their numbers in `docs/BACKLOG.md` 10b; the step test prints them as
   `IDUKKI_ROAD_STEPS` in the edit-test log). *Done when:* the count is 0 and the limit in
   `RoadsThatMeetHaveNoStepBetweenThem` is 1.
5. **Retaining walls where hairpin legs overlap** on the map. *Done when:* a new world-rule test finds no road strip
   hanging more than 0.6 m over ground that belongs to the leg below without a wall under its edge.

6. **The other dense files**, the same way as the importer was done (list the scene before and after; no difference):
   `RoadNetwork`, `VehicleFactory`, `BuildingFactory`, `VegetationFactory`. One file at a time, when next touching it.

Needs the owner first (ask, do not guess): photos for the town shops; how each graphics level runs on his laptop; how
animals are to be made; the autos' colours; whether the bird calls and the engine sound right; the Malayalam lines.

## What goes wrong
- **Two Unitys.** One Unity or game process at a time; a second is killed for memory (exit code 137). `check.sh` and
  `shots.sh` wait their turn. If you write your own wait, use `pgrep -x "Unity|IdukkiOpenWorld.*"`: with `pgrep -f`
  inside `bash -c` the shell finds itself and waits for ever.
- **Changing the world by accident.** For a tidy-up, list the scene before and after (`Idukki > World > List Scene`) and
  `diff` the two files. No difference is the proof; the fingerprint alone covers only the ground and the roads.
- **An old report.** A loop that waits for `DONE` in a report file ends at once on the last run's file. The scripts delete
  theirs when they start, so sleep a few seconds before polling.
- **Editing during a build.** A build must be of one commit. Commit, then build, then touch nothing until it ends.
- **A test that samples the wrong thing.** The old ground test looked at the road's centre line; the earth came through
  beside it. Sample the surface that is drawn, and after any change to what is drawn, look at it.
- **Loosening a test.** If a rule does not hold yet, keep the test, put the measured number in it and in the backlog,
  and lower the limit as the number falls. Never raise it.
- **Holes.** A step in a road is a defect; a hole is worse. Any change to which stretches of road get a strip must keep
  `EveryRoadIsPavedAlongItsWholeLength` passing.
- **Google.** No Google Maps, Earth or Street View data in the project, in any form. Passwords are never typed or stored
  by an agent, whoever offers them.

## What to give a larger model
Open-ended shape and look: road and terrain geometry, character rigging and animation, lighting and "does this look
like Idukki". These took several attempts each and were judged from pictures. Work with a number to hit and a test to
pass (a vehicle from published figures, a bird, a menu page, a bug with a failing test) suits a smaller model well.
