# Backlog

**Nothing is pushed until every item here is done or the owner says to push (his instruction, 2026-12-27).**

What the owner has asked for and is not built yet, in the order it will be done. Move an item to `CHANGELOG.md` when it ships.

1. Tune graphics levels on the owner's laptop (Intel UHD, 1920 x 1080) from the level and frame rate he reports.
2. Mouse camera: built (see changelog), not yet tried on a real PC. Tune sensitivity and settle time from the owner's feedback.
3. Driver's seat: the steering wheel, the driver's body, closed hands on the rim and a working speedometer are built.
   Still to do: numbers on the dials, fuel and temperature gauges, a hand that turns to lie along the rim (the wrist keeps
   the animation's angle), the thumb, mirrors that reflect, the driver's head looking where the camera looks.
4. The player's body is built (`docs/CHARACTERS.md`): walking, running, third person on foot, seated at the wheel.
   Still to do: Kerala clothes modelled in Blender (mundu, lungi, sari, churidar; the CC0 pack has none), more faces and
   builds so that no two people look alike, blinking and expressions, doors that open with a getting-in and getting-out
   movement, the body seen in first person on foot, and then other people in the world (item 11).
4a. Settings menu is built (see changelog). Still to do: gamepad button remapping, a resolution list, Malayalam text.
5. HUD is built (minimap, health, place, speed, gear, revs). Still to do: place names on the map, a full-screen map,
   a waypoint, vehicle damage shown separately from the player's health.
6. Tests: code, world rules, picture check and play tests are built and gate the GitHub build. Add a play test with
   every new thing the player can do.
7a. Jeep speed: built from the Mahindra Major's published figures (`docs/VEHICLES.md`). To confirm with the owner: that
   the Major is the jeep he means, and how it feels. Low range, fifth-gear ratio and a measured 0-60 time are unknowns.
7. Driving physics and sound, researched: suspension, tyres, gears, engine braking, weight transfer, engine and tyre audio.
8. Auto rickshaws are built (see changelog): drivable, one near the start, stands of three at the four busiest junctions.
   Still to do: its own horn and a sound checked by ear, the hand gear change, passengers and fares, drivers waiting at
   the stands, a stand at every named town once the towns are built, the colour scheme confirmed by the owner, dents and dirt.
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
10d. Birds are built (see changelog): 26 kinds heard, 6 kinds seen flying. Still to do: the owner's ears on every call
   (`Builds/Previews/bird_calls.wav`; the recipes are from written descriptions and some will be wrong), real recordings
   under a free licence as the better end state (xeno-canto cannot be reached from the cloud workspace), calls by place
   (water birds by the river, forest birds in forest) and by time of day once there is one, perched birds, birds that take
   off when the player comes near, more kinds seen (swifts, bee-eaters, a kingfisher over the river).
   Animals (cow, goat, dog, hens, then forest animals): not started, on purpose. A four-legged animal built from simple
   shapes with a hand-made walk looks like a toy, which is the cartoon look the owner has ruled out, and the free realistic
   sources reachable from the cloud workspace are stylised low-poly sets. It needs one of: models from the owner's friends
   who model, a CC0 or bought realistic set the owner picks, or a session spent sculpting and rigging one animal properly
   in Blender and judging it by eye. Decision for the owner.
10e. People are built (see changelog). Still to do, in order of how much it shows: other faces, builds and ages, and
   women and children (everyone is the one man in a different shirt); Kerala clothes (mundu, lungi, sari, churidar);
   Malayalam script in subtitles (needs a font and text shaping that draws conjuncts correctly; until then it is written
   in Latin letters) and the owner's correction of every line in `People/Lines`; voices; people who do things (drink tea,
   sweep, wait for a bus, ride as passengers); a lighter model for people far away (each is 30,000 triangles and they are
   simply switched off beyond 110 m); stepping out of the way of a vehicle.
11. Later: traffic and pedestrians, missions, festivals, weather, online play (see `ROADMAP.md`).
