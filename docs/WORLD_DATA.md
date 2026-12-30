# World data pipeline

## Sources (open data only)
| Data | Source | Licence | Notes |
|---|---|---|---|
| Elevation | Copernicus DEM GLO-30, tiles N09/N10 E076/E077 | Copernicus free and open licence, attribution required | 30 m surface model: includes tree canopy and roofs |
| Roads, waters, outline, houses, places and their names | our own, made by `Tools/geo/make_small_world.py` | ours | taken from no map |
| Land cover | ESA WorldCover 2021, 10 m | CC BY 4.0 | forest, open land, crops, settlement, lakes |

**Do not use Google Maps, Google Earth or Street View data.** Their terms prohibit downloading, storing or
deriving content from them. Looking at them as a human reference is fine; tracing, scraping or measuring from
them is not.

## The world: `WorldData/kunnimanikkavu`
A place of our own with the hills of Idukki (the owner, 2026-12-31; `docs/briefs/small-map.md`). 8.2 km square in **4 x 4 squares of 2,048 m**; inside it the playable land, 48 square kilometres, 3 to 4 km out from the
middle, ends on the ridges in a line of its own. 35 km of road, one river with two bridges, 44 streams, a waterfall, one town, two hamlets, one off-road track, a cardamom estate and a pepper garden.

`python3 Tools/geo/make_small_world.py WorldData/kunnimanikkavu --picture map.png` makes all of it in ten seconds, always the same. How it goes about it:

1. **The hills are real ones** (`Tools/geo/hills.npz`: a piece of Copernicus and WorldCover data, turned round as in a mirror, so that it is nowhere). A landscape drawn from a list of wishes was refused.
2. **The water finds its own way:** hollows are filled as a pond fills, every cell passes its water on, and where enough land lies above a cell there is a stream. The largest of them becomes the river.
3. **The outline** is the best line once round on high ground. `WorldEdge` stands a wall there that nobody sees.
4. **Roads** take the easiest way over the ground (slope, water and edge cost), through a few points given in `roads()`. **Houses** and **fields** go where the ground is gentle and a road is near.
5. **The waterfall:** the steepest stream is cut back to a wall with a pool (`Editor/World/Waterfall`).

To change the map, change the points and names in that script, run it, look at its picture, import, look again.

- `heights_r16.raw`: a height every 10 m (`nx` x `nz`, unsigned 16 bit little-endian, row 0 = south), metres above `minHeight` = `value / 65535 * (maxHeight - minHeight)`.
  It reaches `margin` (160 m) past the edge, so that squares at the rim have ground under their own margins.
- `landcover_u8.raw`: the same area, one class per 10 m (10 trees, 30 grass, 40 crops, 50 built-up, 80 water).
- `far_r16.raw`, `far_u8.raw`: the coarse sheet round the world (`farRes` squared).
- `world.json`: `start` (the first village), `edge`, `track`, `fall`, `fields`, roads, waterways, buildings, places, in metres from the south-west corner. `ml` is a place's Malayalam name.

The old world (530 square kilometres of the real district) and its data are in the history before 2026-12-31. `fetch_world.sh`, `build_world.py` and `dams.py` made it and stay for the day new hills are wanted.
**After the names change:** `Tools/assets/make_sign_atlas.py` (road signs), `make_bus_boards.py` (buses), the table in `Core/Malayalam.cs`, the picture test (`PreviewCapture.ApprovePictures`).

## Import into Unity
`Idukki > World > Import the Whole World` (4 to 5 minutes) or `Import round the Start Only` (nine squares, under 2 minutes: enough for almost any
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
ground; one he drives moves to the main scene and goes with him. The scene's origin is the corner of a square near the first village, so numbers stay small everywhere. `Corner` is the world's south-west corner in the scene.

## Dams

(The small map has none; `DamBuilder` stays for a later one.) `Tools/geo/dams.py` holds each dam's crest line, levels and gates (figures of KSEB's Dam Safety Organisation, dams.kseb.in, and OpenStreetMap) and carries the valley floor up to the foot of its wall,
because the satellite saw a dam as a soft bank. `Editor/World/DamBuilder` builds the walls from the same numbers. The gorge under the Idukki arch is a drawn V, not a measurement.
