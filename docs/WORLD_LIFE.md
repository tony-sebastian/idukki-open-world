# Houses, traffic and saving

## His house and houses for sale

- Model: `Tools/blender/make_home.py` writes three FBX files (house and yard wall, furniture, door with its origin at the hinge).
- `HomeFactory.ForRegion` lists the houses of a region: name, which spot of the map data it stands near, price (0: his own) and colours.
  `HomeFactory.FindPlot` takes the most level plot beside a gentle stretch of road, clear of water and other roads. The whole yard is levelled.
- `World/House.cs` is the house in the game (door, bed, parking, price); `Player/HomeLife.cs` is what he can do there.
- To add a house, add a line to `ForRegion`. Names must be different: the save file knows houses by name.
- Indoors the only reflection there would be is the sky's, so materials used indoors have environment reflections switched off, and each room has a lamp.

## Traffic

- `RoadGraph` (made by `TrafficFactory` in the import): a point every 4 m on every road at least 3 m wide (`Generated/Traffic/Roads.bytes`, 420,000 of them, found by a grid), and the points where roads meet.
- `TrafficDriver` works the pedals and wheel of an ordinary vehicle through `VehicleInput.Drive`, so it weighs and climbs like the player's.
- `Traffic` keeps 7 vehicles (3 on Extra Low) within 85 to 230 m of the player and re-uses them. They never appear or vanish in view.
- The direction at a junction is taken from the last few metres driven, never from the last step: the points of two roads at a junction lie on one another.
- Play tests switch traffic off; `OtherVehiclesDriveAboutKeepLeftAndDoNotCrash` watches it for a minute.

A driver goes on from the nearest of the next few points of his way, is slow until his nose points down the new road, swings to the far side before a left turn sharper than the wheel can take, and
backs a little if it still does not come round. `APatrolComesRoundTheSharpTurnOntoTheBridge` holds it at the worst corner near the start.

## Buses

`Editor/World/BusFactory` (two state buses, the Minnal and the Super Fast: `Tools/threejs/models/state_bus.js`; boards `Tools/assets/make_bus_boards.py`): the same vehicle code as the jeep with a bus's weight, engine and gears. `TrafficDriver.MakeBus`
makes it stop at every `BusStop` (the shelters of `Bazaar`) on its way. `SeatedPassenger` poses whoever sits in it. They bear their real names by the owner's word
(decision 0011). The doors are the rule's (`Rules/Vehicles/FoldingDoor`): two leaves that bend inwards, worked by air. They are open only while
the bus stands at a stop, or stands with the player at the wheel. In the evening the lamps under the roof burn (`BusFactory.Evening`).

## People about their day

`Person.Habit` is what somebody does where he stands: chat, telephone, fold arms, drink, sit, sit and talk. A `Seat` marks each place to sit; `PeopleFactory` fills some of them. The clip Sit was made on a low
chair: on a bench the knees are opened until the feet reach the floor. `World/Passersby` keeps a few people walking the roads round the player (9 in a village, 3 outside, fewer on weak machines), who
appear and vanish unseen like the traffic. Any group shown is half women.

## The town festival

`World/Festival`, `People/Drummer`, built by `FestivalGround`. One town in three has its feast at a time (the feast moves on after 25 minutes, never while the player is near; Melechinnar has the first). Flags of paper hang
over the main road from arecanut poles; on level ground beside it stand six chenda and two pairs of cymbals, bare-chested in white mundu with a gold border, and up to twelve people who listen. In heavy rain they pause.

Every stroke lands on a beat of the recording: `Tools/audio/make_festival.py` cuts a loop that closes on the same figure, and writes the beats and how strong each is beside it. The two leaders strike every beat, the others the
strong ones, the cymbals the strongest. Arms are led by the beat (two-bone reach, then the grip); the drum hangs in the drummer's own space, so any body fits it.

**It is switched off until the recording is there.** The one to use is "Chenda melam at temple 02" by Vis M (CC BY 4.0, https://commons.wikimedia.org/wiki/File:Chenda_melam_at_temple_02.ogg); Wikimedia refuses downloads from the
cloud workspace (429). Save the file, run the tool on it, add the credit to `ATTRIBUTION.md`, import. Do not use music made by AI services: a piece found on the Internet Archive under CC BY said in its own tags that it was, and
was thrown away. Somebody who knows the tradition should hear and see it (`docs/standards/AUDIO.md`).

## The police

`World/Law`: hurting people is reported if somebody sees it or the victim lives. Level 1 a fight, 2 a wound or somebody run over, 3 a death. A patrol (`TrafficDriver.Hunting`) takes the shortest way; constables
(`People/Fighter`) get down near him. Until they have seen him once, the time after which they give up runs four times slower. Taken in, he pays 2,000, 10,000 or 40,000 rupees and stands beside the road of the
nearest town. The police are shown fairly: they do their work and nobody is mocked.

## The time of day

`World/Daylight` (hour, sun, moon, colours), `Weather` (puts cloud on top and writes the light), `NightLights`, `StreetLamp`, `Vehicles/Headlamps`, shaders `Idukki/Sky`, `Idukki/Window`, `Idukki/Far Town`, `IdukkiLamps.hlsl`.

- The sun stands where it stands over 9.85 degrees north in February. Day (6.00 to 18.30) passes in 40 minutes, night in 20. A new game begins at 7.24; the hour is saved; sleeping sets 6.36.
- Everything comes from the sun's height through the tables in `Daylight`: colours of sun, sky, horizon, ground and haze. The last row of each is the scene's own light, made from the sky photograph. So while the sun is above 35 degrees the
  game looks as the importer made it, and tests hold the clock at 9.36; the approved pictures have no clock and show the same.
- The sky at other hours is painted from the photograph: what is not blue in it is cloud, lit anew. The photograph's own sun is burnt out, so a cap round it is replaced (`_PhotoSun`).
- Hills hide the sun before it sets: `Daylight.Reaches` looks for the ridge in its direction. 38% stays, because the light is one for the whole view and farther slopes still have it.
- Mirrors: by day the photograph as a cube; at other hours a 128-pixel probe that draws only the sky, every five seconds. It needs `QualitySettings.realtimeReflectionProbes`, which `Daylight` switches on.
- Lamps: glass that glows is a shared material (`NightLights.Glowing`). Real lights are few (2 to 20 by graphics level) and go to the nearest street lamps and shops. Leaves and grass get up to ten of them from global arrays, because they
  are lit at their points. Head lamps: one spot a vehicle, set a little above the glass, on the nearest one to eight vehicles.
- To look at an hour: god mode (F1), comma and full stop turn the clock. In a test: `Daylight.Instance.Hold(hour)`.
- Not yet: shops do not close at night, lamps cast no shadows, the moon is always nearly full.

## Weather

`World/Weather` owns everything the weather changes: sun, sky light, haze, `_SkyWeather` in the sky shader, falling rain (`Idukki/Rain`, one mesh round the camera), the gloss and colour of the tar, `Weather.Hold`
(the grip wheels keep) and the sounds. It only takes away from the scene's own light, so a scene without it looks as on a clear day. `DamGate` opens in rain, `Umbrella` opens, birds are silent.
For checking: the buttons on the teleport panel.

## Saving

`Core/SaveGame.cs`: one JSON file, written to a second file and swapped in. Raise `CurrentVersion` when a field changes meaning, and read the old one.
Tests point `FilePath` at a temporary file so that they never touch a player's game.

## Direction signs

`RoadSigns` (importer) puts a green board 28 m before a junction on every road wide enough for a centre line of its own (4.4 m), if there is something to choose: arrow, place in Malayalam and
English, kilometres. For every town, village and hamlet the way to it from each junction of the world is worked out once, preferring good roads; a board names, for each direction, the nearest
place and the nearest town. The lettering is one picture made by `Tools/assets/make_sign_atlas.py`: run it again when places are added, a name that is not in it is never put on a sign. Names come
of our own; housing colonies named by caste, and businesses, are left out of signs and maps.

## Work

`Player/FareWork` (T at the wheel): finds a grown bystander 40 to 900 m away who stands beside a road, marks him on the map; when the vehicle stops within 11 m he walks to the kerb-side door
and sits (`Person.Sit`, `VehicleCabin.PassengerSeat`), names a place 0.7 to 7 km off by road, and pays on arrival. Fare: 30 rupees for the first 1.5 km, then 15 a kilometre, 1.6 times that by
jeep; a tenth on top for a ride without a bump, a tenth less for each bump, never under half. The figures are the auto fare as the author knows it: the owner should correct them.

`Player/GoodsWork`: standing before the shop of a trader (`Shop.Trade`: cardamom, pepper, rice, manure, vegetables) the same key takes a load on board; it goes to a town or village 1.5 to 20 km off by road and
pays 90 rupees and 26 a kilometre (an auto carries less: six tenths). `FareWork` asks it first when the key is pressed. These figures too are the author's guess.

## Water

**Shape** (`Editor/World/Rivers`): `PoolsAndRapids` turns each river's even fall into near-level pools (1 in 1000) and short rapids; `Widen` gives every point its bed width from the length of streams
above it, less where a road runs beside; the river's line moves up to 11 m away from a road's bank; `Mouths` brings streams down to the river at its bank. `GroundShaper` cuts the beds and slopes the
ground down to the water. Each point of the surface mesh carries depth (red), white water (green) and the current in m/s (second texture coordinate).

**Knowing it** (`World/WaterMap`, `World/Water`): `WaterMap.Find(place, out Water)` gives the surface height, the current (Manning's rule for a stony bed, slower towards the banks) and the half width.
Level water stands still. Anything that can get wet asks there.

**Seeing it**: `Art/Shaders/IdukkiWater.shader` draws the surface from above and from below; `Rendering/UnderwaterView` on the camera puts `IdukkiUnderwater.shader` over the lens and dulls the sound.
Both read `T_Water_Patterns.png` (`Tools/assets/make_water_patterns.py`).

**Being in it**: `PlayerWalker.Swim` (drag by the square of the speed against the water, lift of the lungs until about ten metres down, 50 s of breath), `Vehicles/VehicleInWater` (lift at eight points of
the hull, drag, flooding, a drowned engine), `World/WaterEffects` (spray, foam, bubbles). `Tests/Play/WaterPlayTests` measures all of it in a tank of known depth and current.

## Water and tyres

`Audio/WaterSound` has three voices (brook, river, fall) that sit at the nearest water of their kind within 32, 95 and 150 m; `WaterMap.Around` gives width and slope. Loops come from
`Tools/audio/make_water_beds.py`, which also cuts the tyre loops; `VehicleController.OffTheTarmac` says how many wheels run on bare ground.

## Animals of the water

`Animals/FishSchools` keeps up to five schools near the camera where the water is over 1.1 m deep, drawn in one call (`Idukki/Fish`; skin from `Tools/assets/make_fish_skin.py`).
`Animals/WaterLife` puts crocodiles in reservoirs only, at places fixed by the map; `Animals/Crocodile` moves the model (`Tools/blender/make_crocodile.py`) bone by bone. Invented for the game:
the author knows of no wild crocodiles in these reservoirs.

## The off-road track

`Editor/World/OffRoadTrail` finds a way over the hillside near the start, lowers the terrain under it and lays a mesh with a point every 0.25 m. `World/TrailSurface` tells a wheel its grip and how
soft the ground is; `VehicleController` applies both, and `Vehicles/WheelSpray` throws mud and dust. `OffRoadPlayTests` drives all of it with the ordinary keys.
