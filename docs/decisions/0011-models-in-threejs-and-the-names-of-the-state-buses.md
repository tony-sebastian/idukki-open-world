# 0011 New models are written in Three.js, and the state buses bear their names

Date: 2027-01-01. Status: in force.

## What was asked
The owner brought a way of making models that he had worked out in another session: Three.js code, a GLB, and from it FBX parts by way of Blender that nobody opens. "First test it ... then decide." He
sent two state buses made that way, in place of the private bus that he did not like. On the buses (22:12): "You don't need to strip away anything from those ... No, don't strip away things like that."

## What the test showed
Both buses came into Unity at their right size, the right way round, with every hinge and hub in its place, at the first try. On a machine with two cores and no graphics card:

| Step | Time |
|---|---|
| One bus built, no pictures | 3 to 4 s |
| One bus built and looked at from four places inside | 23 s |
| Both buses, near and for the traffic, as FBX in the game's folder | 12 to 15 s |
| The same look by way of Unity (import, play, photograph) | 15 to 40 min |

Pedals, a gear lever, the cover of the engine, hand rails, steps at the door and the door that folds inwards (both buses) were added in about half an hour, each looked at before Unity was opened once.
What did not come by itself: materials (ours to make in URP), a shape for the shadow, and a model written for a film has no thought for the driver's eyes: a red band hid the road from him.

## Decision
1. New vehicles, props, signs, machines and buildings are written in Three.js first (rule 16). People, animals, clothes and plants stay in Blender. Good models that exist stay.
2. The two state buses bear the names KSRTC, Minnal, Super Air Deluxe and Kerala State Road Transport Corporation, by the owner's word. They are trade marks of a public corporation, and being public does not
   make them free to use in something that is sold. **Before the game is sold: a letter of permission, or the names come off** (`--set realNames=false` and the FBX made anew). The wheel in the green ring is a drawing of
   our own, not the corporation's emblem.
3. The maker of the chassis stays off: that is a private company. No other real name follows from this; the rule of `docs/standards/ART.md` holds for everything else.
