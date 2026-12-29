# World data pipeline

## Sources (open data only)
| Data | Source | Licence | Notes |
|---|---|---|---|
| Elevation | Copernicus DEM GLO-30, tiles N09/N10 E076/E077 | Copernicus free and open licence, attribution required | 30 m surface model: includes tree canopy and roofs |
| Roads, water, buildings, places, Malayalam names | OpenStreetMap | ODbL 1.0, attribution required | fetched in 24 pieces |
| Land cover | ESA WorldCover 2021, 10 m | CC BY 4.0 | forest, open land, crops, settlement, lakes |

**Do not use Google Maps, Google Earth or Street View data.** Their terms prohibit downloading, storing or
deriving content from them. Looking at them as a human reference is fine; tracing, scraping or measuring from
them is not. Prefer your own photos, Mapillary (CC BY-SA) and local knowledge. Corrections to roads and
buildings should be made in OpenStreetMap itself, then re-extracted, so everyone benefits.

## The world: `WorldData/idukki`
26.6 km x 32.8 km, of which 127 squares of 2 km are built, 56 m to 2621 m above the sea, from Kattappana in the south to Panickankudy and Parathode in the north and Nedumkandam in the east:
4,151 roads (2,136 km), 2,851 waterways, 4,698 surveyed buildings, 8 dams. It is divided into **13 x 16 squares of 2,048 m**, and the hills are drawn seven kilometres further out on
every side. `Tools/geo/fetch_world.sh` downloads everything (about 400 MB, outside the repository) and builds the files:

- `heights_r16.raw`: a height every 10 m (`nx` x `nz`, unsigned 16 bit little-endian, row 0 = south), metres above `minHeight` = `value / 65535 * (maxHeight - minHeight)`.
  It reaches `margin` (160 m) past the edge, so that squares at the rim have ground under their own margins.
- `landcover_u8.raw`: the same area, one ESA class per 10 m (10 trees, 30 grass, 40 crops, 50 built-up, 80 water).
- `far_r16.raw`, `far_u8.raw`: the coarse sheet round the world (`farRes` squared).
- `world.json`: roads, waterways, buildings, places in metres from the south-west corner. `ml` is a place's Malayalam name. `KNOWN_AS` in `build_world.py` gives the few
  settlements that the map has only as a named point their proper kind and spelling.

To make the world larger, change the numbers of tiles (and the pieces fetched) in `fetch_world.sh`; nothing in the importer knows the size.

## Import into Unity
`Idukki > World > Import the Whole World` (12 minutes, about 3 GB of generated files) or `Import round the Start Only` (nine squares, under 2 minutes: enough for almost any
work). From the command line `Tools/dev/check.sh` imports the nine and runs the tests; `Tools/dev/check.sh whole` imports all, as GitHub does. The importer bakes tree pictures, so
it needs a graphics device; without one, software OpenGL under a virtual display does (see the script).

1. **What all squares share**: sky, sun and post-processing (`SkyAndLighting`), plants (`VegetationFactory`), vehicles, people, materials (`MaterialLibrary` makes each once).
2. **The plan of the whole world** (`WorldPlan`): the course and height of every road and river, bridges and junctions, worked out once. A road's height depends on roads kilometres
   away, so squares that each worked it out for themselves would not meet. Lakes (`Lakes`) get their level, their bed and a dry shore. Direction signs (`RoadSigns`) are worked out here too.
3. **Each square** (`WorldPlan.Window` gives its piece with 128 m of its neighbours round it, so both sides of a seam come out the same):
   - `GroundShaper`: fine relief; a low bank beside each stream, then its channel; road beds, building pads, cuttings; no ground above any tarmac.
   - `TerrainBuilder` (four ground layers by land cover, slope, roads and water), `RoadAndWaterBuilder` (each junction one surface, bridges, paint, water), `RoadSigns`,
     `BuildingFactory` (surveyed buildings first, then likely ones along the roads, bazaars where a village is), `AutoStands`, `PeopleFactory`, `VegetationPlanter`, `MapBaker`.
   - It builds only what is its own: every two-metre piece of road, every house and every tree belongs to exactly one square (`WorldBuild.Owns`).
   - Saved as a scene, `Generated/Tiles/Tile_<x>_<z>.unity`.
4. **The main scene** `Scenes/Idukki.unity`: the far hills, a plain stand-in for every square (`BackdropBuilder`), lakes, his houses, the player, screens, large map, traffic, sound and `WorldStreamer`.

It is deterministic and overwrites `Assets/_Project/Generated` and the main scene. That output is not committed: every clone and every CI build runs the importer first.

## In the game
`World/WorldStreamer` keeps the squares within 380 m (Extra Low) to 1,100 m (Ultra) of the player loaded, one load at a time, and lets go of a square 260 m later than it took it.
Where a square is not loaded its stand-in is shown. If the player is put somewhere whose ground is not there yet, the world stands still until it is. A vehicle left behind waits for its
ground; one he drives moves to the main scene and goes with him. The scene's origin is the corner of Perinjamkutty's square, so positions are exact where the game begins;
the furthest corner is 20 km away, where a position is still exact to 2 mm. `Corner` is the world's south-west corner in the scene.

## Dams

`Tools/geo/dams.py` holds each dam's crest line, levels and gates (figures of KSEB's Dam Safety Organisation, dams.kseb.in, and OpenStreetMap) and carries the valley floor up to the foot of its wall,
because the satellite saw a dam as a soft bank. `Editor/World/DamBuilder` builds the walls from the same numbers. The gorge under the Idukki arch is a drawn V, not a measurement.
