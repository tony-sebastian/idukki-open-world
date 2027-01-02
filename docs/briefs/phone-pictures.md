# What a picture may cost, on a phone and elsewhere

The owner, 2026-12-31 10:22, on an iQOO Neo7 Pro (Snapdragon 8+ Gen 1, Adreno 730): "in Android my phone is powerful one but it runs in
ultra low ... At least High should work." On High "it started getting too much stuck".

## How it is measured

- `-idukki-cost 1,4` (any built game, or the editor through `Idukki.Editor.Build.PlayHere.Begin`) or **Measure this device** in
  Settings > Graphics: the view as it is, then with one part of the world left out after another (`DevTools/CostProbe`). Triangles and
  draws are the same on every machine; milliseconds count only on the device itself. `-idukki-phone` shows on a computer what a phone draws.

## What was found (the view at the start)

| | draws | triangles |
|---|---|---|
| Extra Low, as he had it | 27,782 | 1,447 k |
| of these trees and shrubs | 26,406 | 32 k |
| Extra Low, trees drawn in groups | 1,610 | 1,474 k |
| of these people | 285 | 649 k |

1. **Every tree was a draw of its own** (P-0061). The processor could not hand them over fast enough, on any level, on any device.
2. **People had one shape for every distance.** Now Unity's Mesh LOD makes simpler ones at import (`AssetImportRules`).
3. **A phone got a computer's levels:** its distances, and smoothing over time (TAA), which reads and writes the whole picture again.
   Phones have five levels of their own (`Rules/Picture/PictureLevel`) and smooth with two or four samples a point, which a phone's chip
   does in its own small memory.
4. **Auto judged while the world was loading** and never went up again (`Rules/Picture/AutomaticLevel`).

## Rules from this

- A plant's material is never one that suits the SRP Batcher: one property stands outside its block, on purpose.
- What may be there a hundred times has simpler shapes for further off.
- The picture behind the water and its depth are asked for near water only (`WaterMirror`).
- Before a new kind of thing goes into the world in number: `-idukki-cost` before and after.

## What other games do, and what of it is ours (looked up on 2026-12-31, asked for by the owner)

| What they do | Who | Here |
|---|---|---|
| Far off, a tree is a picture taken from many sides (impostor) | Unreal and Unity games in general; Serious Sam 4 for whole forests | yes, 256 views and lit by the sun (`FarTreeBaker`) |
| Thousands of the same thing in one draw (instancing) | all | **was broken until today** (P-0061) |
| A whole far hill or district is one simple shape with one picture: 2,500 triangles, one draw | GTA V | far squares and far towns yes; **houses in the near squares since 2026-12-31**: from some sixty metres on one draw each, their paints as colours of the points (`FarHouse`) |
| Simpler shapes of people and vehicles with distance | all | since today (Mesh LOD) |
| Far off, only the headlamps of a car | GTA V | not yet; there is little far traffic |
| A mirror in water is small (240 x 120), and off when unseen | GTA V | a quarter of the picture on a phone, near water only, sees 450 m |
| Far shadows are not drawn anew in every picture | Genshin Impact: near four every time, one of four far ones in turn | not in URP; on phones the shadows end at 65 m |
| A simpler shape casts the shadow; the last tree shapes cast none | Unity's own samples, mobile games | far pictures of trees cast none; houses since today (`BuildingFactory.Shadow`) |
| Fewer points when it gets slow, 70 to 80% | most games on phones | since today, Auto eases to 85 and 72% before it draws less |
| Leaves: a simple light, no relief, a bent normal | Horizon, Unreal practice | yes (`OpenWorld/Foliage`) |
| Leaves smoothed by the samples of the chip (alpha to coverage) | games with MSAA | phones: next, for calm edges |
| People further off move and think less often | Unreal's Significance Manager | yes (`Rules/People/Attention.Every`) |
| Small things inside a vehicle are left out from outside | all | since 2026-12-31: gauges beyond about six metres (`GaugeFactory`), 140 draws less at the bus stop |
| Only what is near is in memory, brought in as one goes | all open worlds | yes (`WorldStreamer`, texture streaming) |
| What stands behind a hill or a wall is not drawn | all; mostly on the chip | not yet: Unity's GPU Resident Drawer could do it for houses; it does not take terrain trees |

**Measured again the same day, with what a phone really draws with** (`-idukki-phone` had been using the computer's own renderer, with its
soft contact shadows and four shadow cascades; now it takes `Mobile_RPAsset`): High **1,699 k triangles in 1,432 draws** (it began the day at
3,214 k in 3,346), Extra Low 645 k in 855. The processor's part with nothing drawn: scripts 3 ms, physics 3 ms, and the vehicles' sound,
which took more than all else together, until P-0062.

The owner's thread from r/Unity3D ("How Do You Optimize Your Unity Game", 2026-12-31) says the same in short: measure on a real build; find
out whether the processor or the chip is the limit; draw calls first; shapes that only cast shadows; no garbage.

Sources: adriancourreges.com (GTA V graphics study, parts 1 and 2); GDC and SIGGRAPH talks on Far Cry 5, Horizon Zero Dawn, Serious Sam 4
(gpuopen.com); notes on miHoYo's talk about Genshin Impact (nugglet.github.io); unity.com blog (Homestead, "Rendering at scale"); Epic's
documentation (Significance Manager, HLOD); Unity's manual (removing SRP Batcher compatibility, Mesh LOD, URP for better performance,
on-tile rendering); Qualcomm's Adreno game developer guide; discussions.unity.com, "Unity 6 Mobile Graphics Optimization Tips and Tricks".

## Trees, 2027-01-01

What others do: SpeedTree's own library cuts a forest into cells and goes through the trees one by one only in cells that are near (docs.unity.com, SpeedTree Runtime SDK, "CPU performance");
Taken from it: the cells. The engine's own terrain stays, in small pieces, because our leaves, wind, shadows and the change from one shape to the
next hang on it. What was measured and why a shorter tree distance does nothing: P-0074.
