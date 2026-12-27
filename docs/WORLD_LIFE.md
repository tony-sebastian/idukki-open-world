# Houses, traffic and saving

## His house and houses for sale

- Model: `Tools/blender/make_home.py` writes three FBX files (house and yard wall, furniture, door with its origin at the hinge).
- `HomeFactory.ForRegion` lists the houses of a region: name, which spot of the map data it stands near, price (0: his own) and colours.
  `HomeFactory.FindPlot` takes the most level plot beside a gentle stretch of road, clear of water and other roads. The whole yard is levelled.
- `World/House.cs` is the house in the game (door, bed, parking, price); `Player/HomeLife.cs` is what he can do there.
- To add a house, add a line to `ForRegion`. Names must be different: the save file knows houses by name.
- Indoors the only reflection there would be is the sky's, so materials used indoors have environment reflections switched off, and each room has a lamp.

## Traffic

- `RoadGraph` (made by `TrafficFactory` in the import): a point every 2 m on every road at least 3 m wide, and the points where roads meet.
- `TrafficDriver` works the pedals and wheel of an ordinary vehicle through `VehicleInput.Drive`, so it weighs and climbs like the player's.
- `Traffic` keeps 7 vehicles (3 on Extra Low) within 85 to 230 m of the player and re-uses them. They never appear or vanish in view.
- The direction at a junction is taken from the last few metres driven, never from the last step: the points of two roads at a junction lie on one another.
- Play tests switch traffic off; `OtherVehiclesDriveAboutKeepLeftAndDoNotCrash` watches it for a minute.

## Saving

`Core/SaveGame.cs`: one JSON file, written to a second file and swapped in. Raise `CurrentVersion` when a field changes meaning, and read the old one.
Tests point `FilePath` at a temporary file so that they never touch a player's game.
