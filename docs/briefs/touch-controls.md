# The controls on a phone (2027-01-01)

The owner, 01:24: "I am still seeing press F to enter ... the entire control needs a complete redesign ... refer PUBG ... aesthetically it should be perfect ... very easy to play ... I don't want
a very high learning curve."

## What others do, and what is taken

| Seen | Where | Here |
|---|---|---|
| Left thumb walks, right thumb looks and hits; the main button right under the resting thumb | PUBG Mobile's two-thumb layouts | yes |
| The thumb slid up from the stick locks the run | PUBG Mobile, Call of Duty Mobile | yes (as the owner wished before), and a button |
| Every button can be moved, sized, made fainter | both | yes (Settings, Controls) |
| Buttons often used near the thumbs, but not on the areas for walking and looking; seldom used ones at the top | Apple's guidelines for game controls | yes |
| What is on the screen changes with what he does; the corners are the thumbs' | Epic's guide to Fortnite on phones | yes (`TouchSight`), offers in words (`TouchWords`) |
| A finger that came down on a button never turns the view | common advice | yes (`TouchHands`), but for the hit button, on purpose |

Open projects: a floating stick for UI Toolkit (enessayaci/unity-ui-toolkit-joystick). Nothing taken: ours has more and is tested without the engine.

## How it is built

Rules in `Scripts/Rules/Touch`: `TouchLayout` (where, how large, its shape, `Off` = how far a finger is from it), `TouchSight` (when it is there), `TouchWords` (sign and word), `TouchLearned` (its word goes
after three uses), `TouchHands` and `TouchStick` (what the fingers mean). Drawn by `TouchFaces` and `TouchFace`; the look is one file, `UI/Touch/Touch.uss`. Signs: `Tools/ui/signs/*.svg`, made into pictures by
`Tools/ui/signs.sh`. Pictures of all screens: `PlayHere` with `-idukki-hud -idukki-touch -idukki-phone`.

**Rule:** something new that can be done gets a word and a sign in `TouchWords` and a button; a text that names a key is never shown when `TouchScreen.Asked`.
