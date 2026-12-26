# Backlog

**Nothing is pushed until every item here is done or the owner says to push (his instruction, 2026-12-27).**

What the owner has asked for and is not built yet, in the order it will be done. Move an item to `CHANGELOG.md` when it ships.

1. Tune graphics levels on the owner's laptop (Intel UHD, 1920 x 1080) from the level and frame rate he reports.
2. Mouse camera: built (see changelog), not yet tried on a real PC. Tune sensitivity and settle time from the owner's feedback.
3. Driver's seat: the steering wheel is built (on the right, turns with the road wheels). Still to do: dashboard with
   working dials, hands on the wheel, a driver's body, mirrors that reflect.
4. Getting out and walking is built in first person (see changelog). Still to do, and it is the largest job left: a
   realistic human body (the player and everyone else) with motion-captured walk, run, sit and drive animations, clothed
   for Kerala; then third person on foot, the driver visible in the jeep, and doors that open. Plan: MakeHuman base
   (CC0) built in Blender, CMU motion capture (free for any use), clothes modelled in Blender. Not a cartoon figure.
4a. Settings menu is built (see changelog). Still to do: gamepad button remapping, a resolution list, Malayalam text.
5. HUD is built (minimap, health, place, speed, gear, revs). Still to do: place names on the map, a full-screen map,
   a waypoint, vehicle damage shown separately from the player's health.
6. Tests: code, world rules, picture check and play tests are built and gate the GitHub build. Add a play test with
   every new thing the player can do.
7a. Jeep speed: built from the Mahindra Major's published figures (`docs/VEHICLES.md`). To confirm with the owner: that
   the Major is the jeep he means, and how it feels. Low range, fifth-gear ratio and a measured 0-60 time are unknowns.
7. Driving physics and sound, researched: suspension, tyres, gears, engine braking, weight transfer, engine and tyre audio.
8. Auto rickshaws (drivable) and an auto stand at every town junction.
9. Town junctions that differ from place to place: tea shop, stationery shop, barber, bakery, signboards. Places named by
   the owner (decision 0003): Perinjamkutty, Bethel, Melechinnar, Manjappara, Panickankudy, Mullarikudy, Parathodu,
   Murickassery. Sources: the owner's photos, Mapillary, Wikimedia Commons. Google imagery is never downloaded or copied.
10. Review existing code against the external skills and apply what is better.
10b. Roads, what is built: bridges and culverts, cut and fill slopes beside roads, paint on the main road, tilted
   junction patches, no step where a bridge approach meets the next road.
   Roads, still wrong: (1) where roads meet, about a quarter of the points where their surfaces overlap still have a step
   of more than 15 cm (103 of 386 sampled; worst 0.96 m at Road 1491478074 near east 1693, north 1231). The test that
   states the rule is written and switched off (`RoadsThatMeetHaveNoStepBetweenThem`); switch it on when it passes. The
   likely cure is to build each junction as one mesh that includes the ends of its arms, instead of overlapping ribbons.
   (2) Hairpin legs overlap in plan and need retaining walls. (3) The river is drawn too wide under its bridge. (4) No
   roadside drains, kerbs, expansion joints or railings detail. (5) A heap of earth remains beside the shop at the main
   junction (inside its building pad).
10c. Vehicle sound is built (generated in code, see changelog) but has only been measured, never heard: it needs the
   owner's ears. Still to do: gear-change and crash sounds, surface-dependent tyre noise, cabin sound in first person.
10d. Birds: many Kerala kinds, heard (dozens of species, by place and time of day, never too loud; free-licensed
   recordings with attribution) and seen (flying and perched, common ones first). Animals: village and forest animals.
11. Later: traffic and pedestrians, missions, festivals, weather, online play (see `ROADMAP.md`).
