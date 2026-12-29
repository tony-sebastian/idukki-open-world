# The owner's videos: every one studied, and what became of it

The owner collects short videos on game graphics and speed and sends them as they come ("consider these as very important things, not something just look and throw away", 2026-12-29). He will ask about each of them later.
**This page is the answer.** Every video gets a row the day it arrives, with what it teaches, what our game has of it, and what is still to do; what is to do also stands in `docs/BACKLOG.md`.

## How a video is studied (always all of it)
`Tools/dev/study_video.sh <file> [name]` does the first four steps and puts everything in `/tmp/study/<name>`; for a link, fetch the file first with the owner's yt-dlp skill.
1. **Hear it:** speech to text with times (faster-whisper).
2. **See it:** three pictures a second, laid out as sheets; look at every sheet. Where something moves or changes in between, take every frame of that stretch.
3. **Read it:** text on the screen (tesseract); numbers and settings are often only there, and the sheets correct what it misreads.
4. Put the three side by side: what is said, what is shown at that moment, what is written.
5. **Check it:** makers of short videos exaggerate, and most of theirs is for the web. Look the technique up in Unity's manual or a paper before building.
6. **Compare with our game**, in the code and not from memory: have it, half, or not.
7. **Write it down:** a row here, the technique in `graphics-techniques.md` or `performance-techniques.md`, the task in the backlog. Technique and facts only; no transcript in this public repository. Tell the owner what was said and what it means for us.
8. **Build at once** what is small and safe; the rest goes in the owner's order.

Do not run it beside Unity without swap: speech recognition and Unity together ran out of memory once (2026-12-29).

## Register
| # | Came | Video | What it teaches | In our game | Still to do |
|---|---|---|---|---|---|
| 1 | 12-29 | youtu.be/yhVFZ98kTNM, six tips for grass on cards | clumps of four or more cards, off centre, different sizes and pictures, tilted to fill from above, foot faded into the ground | **Built** (`make_grass.py`, `Idukki/Grass`) | - |
| 2 | 12-29 | youtu.be/h_WVyT0SYN4, level of detail | fade the swap, a margin so that it does not flicker, levels for everything | **Built**: houses, shops, people, trees, roadside; the jeep has a plainer body far off | auto and bus have no plainer body |
| 3 | 12-29 | youtube.com/shorts/_7XgnvcIXnY, level of detail | whole neighbourhoods as one shape far off, less thinking far off, sharp textures only near | **Built** | - |
| 4 | 12-29 | Instagram, `kaivo_edits`, "say these ten words" (dragon) | ten techniques of the look by name | `graphics-techniques.md`; time of day **built** | mist in valleys, real rock, light through cloth and skin, weak motion blur, depth of field in talk |
| 5 | 12-29 | Instagram, `smartduke.studio`, "use these 8 keywords" (camper van) | eight more, and a page to choose colours and fittings | `graphics-techniques.md` | clear coat, puddles and wet edges, a workshop for the jeep |
| 6 | 12-29 | Instagram, "You asked AI for GTA 6" (twelve words) | seven words for speed, five for size | `performance-techniques.md`; seven had, static batching taken out | reuse of walkers, 16-bit points, painted light under lamps, hiding what hills hide |
| 7 | 12-29 | Instagram, a million trees in Three.js (37 s) | **impostors**: the far tree is one card of two triangles; 144 views of the real tree (12 x 12, from all round and above) in one picture; the shader blends the three views nearest to where one looks from (three are shown on the screen); normals and depth are baked too, so the light on it follows the sun. 19,921 triangles become 2; 20 billion become 2 million | **Built.** Before: ours had one view from the side and one from above, no normals and no depth. That is why the swap shows and why far trees look flat now that the sun moves | **built** on 2026-12-29: `World/FarTreeBaker`, `IdukkiFarTree.shader`, 16 x 16 views |
| 8 | 12-29 | Instagram, grass wind in Three.js, "Grassworks 2.0" (53 s) | **wind**: one noise pattern makes grass look as if it were under water. Three layers of noise at once: a large one, long and drawn out, along the wind; a middle one at a slant to it; a small one almost against it; all of them moving **much faster** than one thinks | ours was worse than what he warns of: two slow sine waves | built with the upgrade to Unity 6.7, see `IdukkiWind.hlsl`; the owner judges it by eye |

## Video 7 for us: far trees as impostors
What to build, for the 26 kinds of tree and shrub that have a far picture (`VegetationFactory.Bake`, `FarPictures`):
- **Bake** in the importer: hemisphere only (nobody sees a tree from below), 12 x 12 views laid out as a hemi-octahedron, 2,048 pixels for tall trees, 1,024 for shrubs; colour with cover, and normal with depth. BC7 and mip maps, with a margin round each view so that neighbours do not bleed.
- **Draw** one card turned to the eye; from the direction of the eye in the tree's own space find the cell and its three corners, blend them, and shift each by its depth (parallax). Light it like the leaves: sun, sky, lamps, light through the crown.
- **Turn and size** of each tree come from its instance, so neighbours do not look alike. Keep the outline the same as the model's at the distance of the swap; then the dotted fade can be short.
- **Shadows:** far trees cast none today; a card turned to the sun can cast one cheaply. Try it on High and Ultra.
- **Cost:** two textures of 2,048 for each kind, about 11 MB before packing for a tree and 3 MB for a shrub; compare with the 70 or so MB of tree models and pictures we have. On Extra Low blend one view instead of three.
- **Done when:** walking round a tree at the distance of the swap shows no jump, morning and evening light fall on the right side of far trees, and pictures of the same hill before and after show more depth.
Unity's own Asset Transformer makes such impostors but not for URP; paid assets are not used (owner's rule). Write ours.
