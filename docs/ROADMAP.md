# Roadmap

| Milestone | Goal | State |
|---|---|---|
| 0.1 Real Ground | Real terrain and roads for one region, drivable, project standards in place | Done |
| 0.2 Feels Real | Look: scanned ground, real sky and light, forest from land cover, grass, modelled jeep, houses and shops, stream banks (done). Still to do: researched vehicle physics (suspension, tyres, gears, engine braking, weight transfer), engine and tyre sound, wind in trees, proper river water, bridges and culverts, road edges and markings | In progress |
| 0.3 A Place With People | Landmark buildings from reference photos (church, school, shops), pedestrians, traffic on the road graph | Planned |
| 0.4 Something To Do | Mission system, first missions (jeep taxi, spice delivery), save and load, menus | Planned |
| 0.5 More Idukki | Streaming and 120 squares of 2 km, with Adimali and the dams (done 2026-12-28); the whole district | In progress |
| 0.6 Store Ready | Steam integration (achievements, cloud saves), settings, localisation, installer | Planned |
| Later | Festivals and art-form events, monsoon and landslides, online play, Android | Planned |

What the owner has asked for next is kept in `docs/BACKLOG.md`.

Known gaps now: the first build stuttered on the owner's PC, (Intel UHD integrated graphics), so graphics
settings were added but are not yet tuned on real hardware; houses and shops stand at generated positions and are simple (OpenStreetMap has 3 footprints in
the playable area; real ones must come from the owner's photos and local knowledge); trees do not move in wind and
only those within 16 m of a road have collision; the forest reads as separate trees from the air; water is a flat
reflective surface without flow or foam; bridges are flat ribbons; the world ends at an unmarked edge;
driving physics is first-pass; there is no audio.
