# 0013 The core for the next game is a package of its own

Date: 2027-01-02. Asked by the owner on 2026-12-31, 21:46: "we are planning to reuse this engine"; part 8 of the refactor (N65) and N37.

## Decision

1. **One package, `Game/Packages/com.tonysebastian.openworld`**, with two assemblies: `OpenWorld.Rules` (cannot see the engine) and `OpenWorld.Runtime`. Two thirds of the game's own code, 340 files and about 33,000 lines, are in it. Not one package for each
   part (vehicles, water, people): they use one another, and many small ones would have to be kept in step by hand. Its layers are kept apart by `LayersTests` as before.
2. **What belongs there was not chosen by taste but worked out**: everything that needs nothing of Idukki (dress, homes, work, money, festivals, drums, urumi, crocodile, lines people say, screens), by following who uses whom to the end.
   What stood in the way by a thread was turned round: the hour of the saved game (`IKept`), the lines people say (handed to `Person.Speak`).
3. **The compiler keeps it so.** The package cannot name `Idukki.*`: it does not refer to it.
4. **Namespaces say where a thing stands:** `OpenWorld.*` in the package, `Idukki.*` in the game. Scripts keep the number Unity knows them by, so scenes, prefabs and saved games do not notice.
5. **Settings of players are kept** under the same keys as before; the one place where the next game puts its own is `ThisGame`.

## Where a new thing goes

Would a game in another country want it as it is? Then into the package, with its tests. If it speaks of this land, these people or this story: into the game. When unsure, into the game; it moves the day the second game needs it.

## Not done, on purpose

The world builder stays in the game: the next game's world is not known. (The shaders followed the same night, as `OpenWorld/...`; materials know them by their number, so none noticed.) The screens (map, pause, touch) are this game's look; their rules are in the package already.
