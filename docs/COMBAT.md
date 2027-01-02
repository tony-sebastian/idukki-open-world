# Combat

The game is for adults (18+). The first weapon is the **urumi**, the flexible sword of kalaripayattu: one double-edged blade of spring steel. Put away it is not shown on
him (the owner did not like it round the waist) (Kerala swordsmen use a single long blade; many blades on one grip is the Sri Lankan form).

- `Q` draws it and puts it away. A press of the left mouse button is a stroke, and strokes chain if the next is asked for in time: across, back across, and a leaping full turn that takes
  heads. Held down, the blade is kept going in a figure of eight until the button is let go.
- `Combat/SteelRibbon`: the blade. 1.65 m x 24 mm x 0.4 mm of steel in 28 nodes, steps of 1.2 ms, the hand moved evenly between them. It keeps its length exactly (all links solved at once),
  bends over its flat side with steel's own stiffness and hardly over its edge, twists, is held back by the air on its flat side, lies on the ground, slides off his body. Nothing else moves it:
  no force is added to make a stroke look good. If a movement looks wrong, change the hand (`UrumiForm`), not the steel.
- `Combat/UrumiForm`: the way of hand, grip and trunk for each stroke and the whirl. A flexible blade needs circles; reversing its turning makes it fall together, and the hand has to lead it by
  about a quarter turn. The whirl's numbers come from `UrumiPreview.Search`, which tries thousands and keeps what holds the blade open (0.93 of its length) and off his body.
- `Combat/UrumiRig` poses trunk, arm and wrist on top of the animation; `BladeLook` draws the strip and the short sheen behind a fast stroke.
- Whoever the steel itself touches faster than 6.5 m/s is cut, once a stroke (in the whirl, twice a second at most). Not through a wall. On walls and vehicles it stops and rings.
- A film without running the game: `-executeMethod Idukki.Editor.World.UrumiPreview.Film` (pictures in `Game/Builds/Previews/urumi`). Look at it after any change here.
- `People/Person.Struck`: the first cut wounds (he staggers, cries out and runs), the second kills; everybody within 30 m runs away. **A child is never touched**: `Urumi` passes over them
  and `Struck` refuses, and a play test holds both.
- `People/Gore`: blood in the air, stains where it lands (at most 40), and `Behead`, which copies the triangles that follow the head bone into a thing that falls and rolls, shrinks the head on
  the body to nothing and closes both cuts. For that the character models are kept readable. Settings > Graphics > Game > "Blood and severed heads (18+)" switches it off.

**Fists** (`Combat/Fists`, left mouse button with the blade away): jab, punch, and a block for who has the wits. `People/Fighter` is anybody who fights: the brave (two grown men in five) hit back, the
others run. Bare fists knock people down; they get up again. `Person.IsChild` is asked before anything else.

Still to come: health for others shown, missions.
