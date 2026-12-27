# World data pipeline

## Sources (open data only)
| Data | Source | Licence | Notes |
|---|---|---|---|
| Elevation | Copernicus DEM GLO-30, tile `N09 E077` | Copernicus free and open licence, attribution required | 30 m surface model: includes tree canopy and roofs |
| Roads, water, buildings, places | OpenStreetMap | ODbL 1.0, attribution required | Extract saved in `WorldData/<region>/source/osm_extract.osm` |

**Do not use Google Maps, Google Earth or Street View data.** Their terms prohibit downloading, storing or
deriving content from them. Looking at them as a human reference is fine; tracing, scraping or measuring from
them is not. Prefer your own photos, Mapillary (CC BY-SA) and local knowledge. Corrections to roads and
buildings should be made in OpenStreetMap itself, then re-extracted, so everyone benefits.

## Build a region
```
curl -o dem.tif https://copernicus-dem-30m.s3.amazonaws.com/Copernicus_DSM_COG_10_N09_00_E077_00_DEM/Copernicus_DSM_COG_10_N09_00_E077_00_DEM.tif
curl -o worldcover.tif https://esa-worldcover.s3.eu-central-1.amazonaws.com/v200/2021/map/ESA_WorldCover_10m_2021_v200_N09E075_Map.tif
curl -A "idukki-open-world" -o WorldData/<region>/source/osm_extract.osm "https://api.openstreetmap.org/api/0.6/map?bbox=W,S,E,N"
pip install numpy scipy tifffile imagecodecs
python Tools/geo/build_world_data.py --dem dem.tif --osm <extract.osm> [<extract2.osm> ...] --landcover worldcover.tif \
  --out WorldData/<region> --bbox S,W,N,E --dem-origin 9,77 --lc-origin 9,75 --region <region> --res <res> --lc-res 1024
```
Two regions exist:

| Region | Role | bbox (S,W,N,E) | Size | `--res` |
|---|---|---|---|---|
| `perinjamkutty` | playable, full detail | `9.887,77.069,9.913,77.098` | 3.2 km x 2.9 km | 2049 (1.55 m) |
| `highrange` | backdrop hills around it | `9.853,77.022,9.948,77.122` | 11.0 km x 10.5 km | 1025 |

The OpenStreetMap API limits one request to 50,000 nodes, so the area is fetched as two halves split at longitude
77.072 (`WorldData/highrange/source/osm_extract_w.osm`, `osm_extract_e.osm`); both regions are built from those two files.

## Output format
- `heightmap_r16.raw`: unsigned 16-bit little-endian, `res` x `res` (2049), row 0 = south edge, column 0 = west.
  Height in metres = `minHeight + value / 65535 * (maxHeight - minHeight)`.
- `world.json`: `sizeX`, `sizeZ`, `minHeight`, `maxHeight`, and arrays `roads`, `waterways`, `buildings`,
  `places`. Geometry is in local metres from the south-west corner; `pts` is a flat array `[x0, z0, x1, z1, ...]`.
  Roads carry `cls` (OSM highway class), `width` in metres, `bridge`, `name`.
- `landcover_u8.raw`: `landcoverRes` x `landcoverRes` bytes, same orientation, ESA WorldCover class codes
  (10 tree cover, 30 grassland, 40 cropland, 50 built-up, 80 water).

## Import into Unity
`Idukki > World > Import Perinjamkutty`, or from the command line (the importer bakes tree billboards, so it needs
a graphics device; on a machine without a GPU use software OpenGL under a virtual display):
```
LIBGL_ALWAYS_SOFTWARE=1 xvfb-run -a -s "-screen 0 1280x720x24" Unity -batchmode -force-glcore -projectPath Game \
  -executeMethod Idukki.Editor.World.WorldImporter.ImportPerinjamkutty -logFile import.log
```
What it does, in order:
1. Sky, sun, sky light, post-processing (`SkyAndLighting`); vegetation prefabs with LODs and billboards (`VegetationFactory`).
2. Adds fine relief to the 30 m elevation. Orders every waterway from its high end to its low end and clamps the
   water level so it never rises downstream; raises a low bank beside it, then cuts the channel.
3. Resamples each road every 2 m, smooths its height profile, finds where roads pass over water and lifts those
   stretches into bridge decks, pins all roads at a junction to one height, and carves the terrain just below the road
   surface everywhere except under a bridge (`RoadNetwork`, `HeightField`). A last pass cuts down anything standing on a road.
4. Chooses building sites along roads near the hamlet and levels a pad for each (`BuildingFactory`). These
   positions are generated: OpenStreetMap has 3 building footprints in this area.
5. Builds a bridge or culvert at every crossing. Builds each junction as one surface (`RoadNetwork.BuildJunctions`):
   the roads arriving at it are cut back to where their tarmac is clear of each other, the surface fills the shape
   between those ends, and each road's own strip begins exactly on its rim. Junctions closer than 16 m along a road are
   one surface; one beside a bridge or culvert keeps a round patch. The ground is then put under the tarmac exactly:
   under a road it follows the slope between samples, under a junction it is cut cell by cell from the junction's
   surface, and a last pass (`HeightField.KeepBelow`) lowers any ground still within 4 cm of any strip or junction. Paints four ground layers by land cover, slope, road and water distance, mixed by noise; builds road, junction
   and water meshes; plants trees from land cover and grass as terrain detail; adds the backdrop terrain.
6. Spawns the jeep on the widest road near the hamlet and saves the scene.

It is deterministic and overwrites `Assets/_Project/Generated` and the region scene. That output is not committed:
every clone and every CI build runs the importer first.

## Adding a region
Pick a bbox of at most about 3.5 km per side for a full-detail region, run the tool, add an `Import<Region>` method next to the existing
one, and record the region in `CHANGELOG.md`.
