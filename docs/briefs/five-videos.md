# Five videos of the owner (N41, 2027-01-01, 07:44)

He asked: pictures five a second, the speech as text, what is required, how it goes into our game. The videos themselves are not kept here. Looked at whole; what was said is given in short.

| | Shows | We have | To build | Cost |
|---|---|---|---|---|
| 1 | **No two trees alike.** Few models; each branch carries its number, where it joins the trunk, and its height. The place of the tree (a grid of 6 cm) is a seed; the shader turns, droops and stretches branches, shrinks some away and bends the trunk. Shadows by the same rule | 18 kinds, each ONE shape, turned and scaled | `Tools/blender/make_trees.py` writes number, joint and height into the points; `OpenWorld/Foliage` and `OpenWorld/Bark` move them by the seed, in the shadow pass too | No draws more; some sums for each point |
| 2 | **Rain as in GTA 6.** Dark and shiny only what faces up; a picture of depth from where the rain comes: under awning and car it stays dry; puddles in low places with rings; kerbs dry first, then the road, puddles last | Wet roads, mirrors, rings. Wrong: dry places under roofs get wet; puddles go FIRST when it dries; since this morning whole walls get wet | `RainShelter`: one small depth picture from above round the player, drawn anew when he has gone some metres; all wet shaders ask it. A second number for puddles, which goes down later | One small picture now and then; one look-up a point in the rain |
| 3 | **People who never move alike.** Movements in blocks (legs, torso, left arm, right arm) mixed live; stride fitted to height; in a crash they brace on the bonnet and step back to catch themselves | One layer for the whole body; 30-odd acts; hits by body part; IK for driver and umbrella | Layers for torso and each arm in the animator; a rule that picks for each person; then bracing and the catching step by IK before a fall | A little of the processor for each person near |
| 4 | **Stream and pool without simulation.** Foam drawn out along the flow, picture carried by the flow, net of light on the bed, colour by depth | Flow, foam, waterfall, colour by depth, and (found on a second look) the net of light on the bed and a thin white line at the bank | Foam in long threads where it runs fast | One or two look-ups on water near by |
| 5 | **Rings that spread** (Clearwater, github.com/Aureliengmz/clearwater, MIT, for the web): a stone, rain, a boat | Rings of rain drawn from a formula; a swimmer leaves none | A grid of heights round the player (256 x 256) that waves run through; feet, swimmer, crocodile, wheels, rain disturb it | One small picture a step; not on the two lowest levels |

Done 2027-01-01: 2 (rain), 1 (trees), 4 and 5 (rings by our own sum, no code of Clearwater taken). 3, first part: everybody's own walk (`WayOfWalking`), by turning bones after the one movement, which costs less than layers. Open of 3: what the arms do meanwhile (behind the back, holding the
mundu, a bag), bracing and the catching step.

Order: 2 (mends what is wrong), 1 (seen everywhere), 4 and 5 (water), 3 (longest; rule 12 asks for real reference first).
What is said in video 3 of GTA 6 in numbers (600,000 movements, under 4 GB) is the maker's own claim; nothing is built on it.
