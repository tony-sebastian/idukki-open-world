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
curl -A "idukki-open-world" -o WorldData/<region>/source/osm_extract.osm "https://api.openstreetmap.org/api/0.6/map?bbox=W,S,E,N"
pip install numpy scipy tifffile imagecodecs
python Tools/geo/build_world_data.py --dem dem.tif --osm WorldData/<region>/source/osm_extract.osm \
  --out WorldData/<region> --bbox S,W,N,E --dem-origin 9,77 --region <region>
```
Region `perinjamkutty` uses bbox `9.853,77.022,9.948,77.122` (11.0 km x 10.5 km) at `--res 2049`. The
OpenStreetMap API limits one request to 50,000 nodes, so the area is fetched as two halves split at longitude
77.072 (`osm_extract_w.osm`, `osm_extract_e.osm`); pass both to `--osm`.

## Output format
- `heightmap_r16.raw`: unsigned 16-bit little-endian, `res` x `res` (2049), row 0 = south edge, column 0 = west.
  Height in metres = `minHeight + value / 65535 * (maxHeight - minHeight)`.
- `world.json`: `sizeX`, `sizeZ`, `minHeight`, `maxHeight`, and arrays `roads`, `waterways`, `buildings`,
  `places`. Geometry is in local metres from the south-west corner; `pts` is a flat array `[x0, z0, x1, z1, ...]`.
  Roads carry `cls` (OSM highway class), `width` in metres, `bridge`, `name`.

## Import into Unity
`Idukki > World > Import Perinjamkutty`, or headless:
```
Unity -batchmode -nographics -projectPath Game -executeMethod Idukki.Editor.World.WorldImporter.ImportPerinjamkutty
```
The importer orders every waterway from its high end to its low end, clamps the water level so it never rises
downstream and carves a bed below it; then resamples each road every 2 m, smooths its height profile, carves
the terrain 0.30 m below the road, builds road meshes with colliders, lays water meshes at the water level, places buildings on OSM footprints and paints
terrain layers by slope. It is deterministic and overwrites `Assets/_Project/Generated/<Region>` and the region scene. That output is
not committed: every clone and every CI build runs the importer first.

## Adding a region
Pick a bbox of at most about 6 km per side, run the tool, add an `Import<Region>` method next to the existing
one, and record the region in `CHANGELOG.md`.
