# Brief: the women's clothes, made real

From the owner, 2026-12-30, 17:41 IST, after seeing the six women on the library's body in the old tailoring. Binding, like the
movement brief. In his words: "Sari is a single cloth, long cloth. So make sure that is kept like that only ... there will be
blouse, there will be pavada ... you need to check how actual churidar look like before creating those dresses ... because mundu
and shirt we kept real, so similar way you need to keep this also real."

He also agreed that faces may be changed a little from one character to the next ("Changing the face little bit, for different
characters, we can do that"), which opens backlog N9 (a).


**The layers test is run on every piece (the owner, 2026-12-31 02:56):** skin, inners, pavada (outside and inside), blouse, and the saree's two sides each in a flat
test colour; inners never seen, no lower layer over a higher one. `docs/ANIMATION.md` step 6b. The pavada is never folded up.
## The saree

What a woman has on, from the skin out: underwear; a **blouse** on the upper body; a **pavada** (the underskirt, tied at the waist,
down to the ankles) on the lower body; and round these the **saree, one single long cloth**. It is never to be made as a skirt and
a separate sash.

How it is put on (the common drape, called Nivi; read on 2026-12-30, sources below; written here in our own words):

1. The pavada is tied firmly at the natural waist and reaches the ankles. Everything is tucked into it.
2. The plain end of the saree is tucked into the pavada at the right of the waist, and the cloth is taken once round the body, its
   lower edge just touching the floor.
3. The cloth that comes next is folded into **five to seven pleats, each about a hand wide (some 12 cm)**, all lying the same way,
   opening to her left. They are tucked in at the navel or a little beside it and fall straight to the floor, fanning out.
4. What is left goes round her left hip and across her back, comes forward under her right arm, and rises across her chest to her
   **left shoulder**.
5. From the shoulder the end (the pallu, the decorated end) hangs down her back. It is either folded into narrow pleats and pinned
   on the shoulder, or left open over the arm.

What this means for how it looks: at the front, the fan of pleats in the middle and a band of cloth rising from her right hip to
her left shoulder, with her waist bare on her left between blouse and skirt; at the back, the first round falling to the floor
and over it the second pass, its lower edge climbing from her left ankle towards her right hip, and the pallu hanging from the
left shoulder.

The Kerala set-mundu (mundum neriyathum) is two cloths, not one: a mundu below and the neriyathu tucked in at the waist and laid
over the left shoulder, cream with a kasavu border. It is made as those two cloths.

## The churidar

Read the same day. A **kameez**: a tunic cut straight, here to about the knee, with the side seams left open from the hip down
(the slits that let her walk), sleeves to the elbow or shorter. Under it the **churidar**: trousers loose at the hip and close on
the leg from the knee down, cut longer than the leg so that the spare length gathers in rings above the ankle (the "bangles" it is
named for). A **dupatta**, a long shawl, over one shoulder or across the chest over both.

## How they are made now (2026-12-31; this wins over the older notes below)

One way for all six: **every garment is cut from a form drawn tight over what she already has on**, never from her own surface moved outwards, and never thrown
over her by a cloth solver (that gave a rag: P-0048). In order, for each piece:

1. *Form* (`womens_wear.cloth_form`, `saree.tight_form`): a net of small squares over her body, a closed block of the shape a skirt falls in (`saree.solid`,
   `gown.falling`) and the garments under this one; pulled tight and each time kept clear of all of it.
2. *Cut* along a line given as a formula (`level`, `saree.cut_out`), so the edge is an even curve.
3. *Folds* laid into it along its normal; hung cloth (pallu, dupatta) is laid as lines that fall straight and never go back in towards her.
4. *Picture* in metres of real cloth; seams, darts, stitches and borders drawn where they are sewn (`close_piece`, `dyed`, `sewn`).
5. *Weights*: close pieces as the skin under them; skirts as the mundu; **two skirts over one another share one set, point for point** (the pavada takes the saree's).
6. *Press* what is under by a few millimetres in every movement. Never deep: a lined piece crumples. Never the hands. No face may turn over.
7. *Lighter*: fewer points where nobody looks. Then the see-through test **and** the layers test from Blender, and the pictures looked at by eye.

| Who | What she has on, from the skin out | Code |
|---|---|---|
| `Woman_Saree`, `Woman_Stout` | brassiere, brief, pavada with its string, blouse, saree | `saree.drape` |
| `Woman_SetMundu` | the same, but a mundu and, over it, the neriyathu | `saree.drape(two=True)` |
| `Woman_Churidar`, `Woman_Young` | brassiere, brief, churidar with rings above the ankle, kameez open at the sides, dupatta | `gown.gown`, `gown.churidar`, `gown.dupatta` |
| `Woman_Nightie` | brassiere, brief, nightie with yoke and button band | `gown.gown(home=True)` |

One woman: `make_man.py ... person <Name>` with `IDUKKI_SKIN=skin_<Name>`; `IDUKKI_LAYERS=1` makes the pictures that `Tools/dev/layers_islands.py` reads; `IDUKKI_KEEP=<file>`
keeps her dressed, to measure in.

## How they were made at first

As the mundu and the shirt were: each garment starts as the shape the cloth would hang in, is let fall by the cloth solver against
her body, and is then given its edges, its picture and the bones it follows (`Tools/blender/garments.py`). Not the body's own
surface moved outwards, which is how the stand-in tailoring of `make_people.py` makes them and why they look painted on.

Sources read: azafashions.com (how to wear a saree step by step; Nivi style draping), lashkaraa.com (beginner's guide to draping a
saree; churidar), kalkifashion.com (saree draping), en.wikipedia.org (Shalwar kameez), mirraw.com and entri.app (the churidar's
cut and its gathers).

## What the reference pictures show (looked at 2026-12-30, after the owner said the first saree left her front open)

Kept outside the repository; a drape diagram and painted front and side views among them.

- **The front is covered.** The upper edge of the cloth, where the border shows, runs straight from her right waist to her left
  shoulder. Below that line the whole width of the cloth hangs: over her chest and her waist, down to her hip. In front no skin
  shows on her left; the blouse shows on her right shoulder and upper right chest, and her waist is bare only at her right side
  and at the back.
- The width is gathered only at the shoulder, into a hand's width of folds. What hangs from the shoulder down her left side is
  that gathering opening out.
- **The pallu hangs down her back to about the knee**, a foot wide, the decorated end at the bottom.
- About six pleats at the centre front, falling straight, their edges showing as upright lines.
- A saree has its border along **both** long edges: one is at the floor, the other is the line across her chest.

## Rules taken from the skills the owner sent (2026-12-30), and how each is applied

From `3d-cloth-material` (Meng To, MIT; written for Three.js, applied here in Blender and Unity):

| Rule | Here |
|---|---|
| Folds keep the cloth's own length, so weave and print never stretch | the saree's picture is laid in cloth metres along its length (done). **To do:** where the width is gathered (chest, shoulder, pallu) the gathering must be real folds across the cloth, not the picture squeezed |
| Picture coordinates are the cloth's metres and are not refitted | done for the saree; the sewn tops still take theirs from the body (to redo with the blouse) |
| A thread-level weave, each thread a little different (plain for cotton, satin for silk) | **to do:** a weave relief made in code, tiled by the thread in Unity's detail map |
| Two dyes, tone thread by thread | **to do:** in the cloth pictures (silk sarees shot with a second colour; cotton uneven) |
| Sheen small, silk with a lengthwise highlight, cotton matt | **to do:** smoothness per cloth in `MaterialLibrary.Character`; URP's Lit has no sheen term, so it is approximated |
| Shadow in the folds is not optional | real folds first (cloth solver), then the game's own shadows; a baked fold shade if they are not enough |
| Edges have thickness: every free edge turned under | **to do:** hem of the saree, pallu end, sleeve ends, kameez hem |
| Stitches follow the cloth | **to do** with the blouse and the kameez (seams, neck) |

From `simulate-character-cloth` (Meng To, MIT; found on the owner's question "did you go through all four links?", it sits beside
the cloth-material skill and had not been read):

| Rule | Here |
|---|---|
| Diagnose first: cloth alone, dressed, front, side, rear, close on the fastening | every garment is looked at from front, back and both sides before it is called done |
| Mark the zones: what is tied or tucked is fixed; a short transition; free panels each with their own freedom | saree: fixed at the pavada's string all round, at the pleats' tuck, and on the shoulder; free: the pleats' fall, the cloth across the chest, the pallu |
| Layers of folded cloth are never welded together | the saree's stations stay one strip; pleats are not merged |
| Solve the large fall on a proxy with the body as collider (Blender's own cloth or a constraint graph) | **to do:** Blender's cloth on the saree strip, her body and the pavada as colliders, pins as above |
| Check the delivered file, not the build: hem against limbs in every pose; pins that stay; edge strain (mean and 99th percentile of posed length / rest length - 1) | **to do (N28):** the skin-through-cloth check runs on the game's own prefab through its movements; edge strain of each garment reported |
| Dense mesh where the silhouette folds; weave and print are maps | folds as geometry, weave in the detail map |

The fourth link (skilldb, "fashion-designer-styles") was opened and is not used: fifteen notes on designers' philosophies, nothing
on how a garment is built or worn, and no licence stated.

From `fashion-design` (0x-wzw, MIT): before a garment is built, its spec is written here: measurements on her body, where its
seams run, which way the grain of the cloth lies, what it is made of.

From `claudedesignskills` (freshtechbro, MIT): nothing on garments; its Blender and texturing notes are background.

**Order of work (said to the owner, 18:10):** the saree's path from the references; let it fall with the cloth solver; gathers as
real folds; **skin seen through clothes found and fixed on everybody, the man's shirt and mundu too, with a check that stays in
the tests** (the owner, 18:09); the cloth's material; hems and the blouse; then set-mundu, churidar and nightie the same way.

## What the three videos show (the owner's links, 2026-12-30 18:40; studied frame by frame, with a depth model)

Three saree-draping lessons, split at five frames a second, their spoken steps read with their times, and a depth map made of
the finished saree in each (Depth Anything V2). Frames and depth maps are kept outside the repository and were only looked at.

**The order she puts it on (the same in all three):**
1. The plain end is tucked into the underskirt at her right and taken once round her, tucked flat all the way, the lower edge
   just clear of the floor ("our toes should show").
2. **The pallu comes before the pleats.** She takes the other end, passes it behind her from her left to her right, brings it
   up across her front and lays it on her left shoulder. Its length is set now: the end hangs to the back of her knee, up to a
   hand below it.
3. For the everyday pinned style the pallu is folded along its length into pleats (five to seven, each a hand wide or less),
   starting from the edge whose border will show; the folds are pinned together on the shoulder.
4. The cloth is pulled tight round her and **pinned to the underskirt where her right thigh begins**, with two or three "hip
   pleats" gathered into that pin. This pin is what makes the fan of folds across her front.
5. What is left between the first tuck and that pin is a loop of cloth at her navel: it is folded into the centre pleats (the
   first a little larger), pinned, and tucked in at the navel, opening to her left.

**How it sits when finished (front, three-quarter and side views):**
- On the shoulder the pleats lie in a band a hand wide, from beside her neck to the middle of the shoulder. **The border that
  shows is on the outer edge of that band, toward her arm: it is the cloth's lower edge, and it lies on top.** The upper edge
  is the one by her neck.
- From the shoulder that border runs in **one straight line** down across her chest and belly to the pin at her right thigh,
  and on down to the floor at her right. Everything to her right of that line is the cloth of this last pass, lying smooth
  and close; to her left of it the centre pleats show, and her left hip in the first round.
- The upper edge runs from under her right arm, over her bust, to the neck side of her left shoulder. Her right shoulder and
  the upper right of her chest are the only parts of the blouse that show in front.
- The pallu hangs behind her left arm, clear of her body, to below the knee.
- **Depth:** the saree reads as one smooth shell close on her body; her bust and hips show through it. The folds are shallow:
  where the measurement is clean they are about a fifth of the body's own curve across the same width, a centimetre or two,
  not ridges that stand out. (Rough: hands and edges in the measured line disturb it.) The only part that stands away from
  her is the hanging pallu, a separate layer behind her arm.

**What this changes in the model:**
- No folds standing out like fins, no thick roll across the chest: a close, smooth cloth with shallow folds; most of the fold
  detail belongs in the surface (normal map), a little in the shape.
- The pleats on the shoulder are stacked with the lower edge on top and outermost. (They had been stacked the other way.)
- The cloth is put on her by the cloth solver with the same holds she uses: tucked at the waist, **pinned at the right
  thigh**, pinned on the shoulder; the end thrown over and let go. (The thigh pin was missing; without it the cloth had
  nothing to fan from.)
- The lower edge must come out as one straight border line from her right shin to her left shoulder. That line is the check.

## Where it stands (2026-12-31, 14:10)

All six are in the game. The layers test in Unity (264 pictures of each: every movement, eight sides): **no innerwear in any picture.** What is still counted is
natural (feet in sandals, legs in the slits of a kameez, the neck between dupatta and kameez) or a hair's breadth: the blouse between two folds of
the pallu at the shoulder (up to 42 points of a picture 512 wide, in 10 of 264), the petticoat's edge at the waist (up to 20).
Skirts are closed inside at 0.56 m (`garments.close_inside`), as wide as the skirt itself: who lies on the ground shows cloth from her feet's end.
