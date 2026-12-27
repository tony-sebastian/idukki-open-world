# Combat

The game is for adults (18+). The first weapon is the **urumi**, the flexible sword of kalaripayattu: four thin steel blades from one grip, worn round the waist like a belt.

- `Q` draws it and puts it away; the left mouse button strikes. Strokes chain if the next one is asked for in time: across (80 degrees either side), back across, and a full turn that
  reaches all round him and takes heads. `Urumi.Strokes` holds clip, length, when it bites, reach and speed of each.
- `Combat/Urumi`: the blades are ropes of 15 points that keep their length, remember their spring and are thrown outwards by a stroke. Whom they reach is worked out from the stroke's sweep
  (2.25 m), not from the drawn blades, so it does not depend on the frame rate. Nothing is cut through a wall.
- `People/Person.Struck`: the first cut wounds (he staggers, cries out and runs), the second kills; everybody within 30 m runs away. **A child is never touched**: `Urumi` passes over them
  and `Struck` refuses, and a play test holds both.
- `Combat/Gore`: blood in the air, stains where it lands (at most 40), and `Behead`, which copies the triangles that follow the head bone into a thing that falls and rolls, shrinks the head on
  the body to nothing and closes both cuts. For that the character models are kept readable. Settings > Graphics > Game > "Blood and severed heads (18+)" switches it off.

Still to come: people who fight back, police, health for others, thumb and wrist following the grip, missions.
