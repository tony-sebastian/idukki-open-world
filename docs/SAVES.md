# What the player keeps, and what an update does to it

An update never costs him anything, and neither does going back to the version before (the owner, 2027-01-02).

| | Where | Comes through an update because |
|---|---|---|
| What he has: money, health, houses, clothes, the time of day | `save.json` in the player's own folder (`Application.persistentDataPath`: Windows `AppData/LocalLow/<company>/<game>`, Android the app's own storage) | nothing of the game lies there: a new `.exe` may lie anywhere, an `.apk` put over the old one keeps its storage as long as it is signed with the same key (it is: `docs/BUILD.md`). Taking an app **off** a phone deletes it, as with every app |
| His settings, keys, touch layout | Unity's store for settings (`PlayerPrefs`), one name each | each is read by itself, with its usual value where it is missing and kept within its limits. A name is never given another meaning: a changed setting gets a new name |

The game had another name until 2027-01-02; a save under that name is taken over (`GameName.Before`). So it is done again if the name changes.

## The saved game
What is in it and how it is read is a rule without Unity: `Scripts/Rules/Saves` (`SavedGame`, `SaveForm`, `Json`), tests `Tests/Rules/SaveFormTests`. The file on the disk: `Runtime/Core/SaveGame`, tests `Tests/Editor/SaveGameTests`.

- **Something new to keep** (a mission, a vehicle in the yard): a property in `SavedGame` and its name in `SaveForm.Take` and `Members`. Older files lack it and get its usual value. The version stays.
- **Something changed** (another name, unit or shape): `SaveForm.Version` up by one, one step added that turns the old form into the new, a file of the old form into the tests. A step that has been in a build is never changed or taken out:
  a file from any build ever goes through all of them in turn. If the older game could no longer play with the new file, `ReadableFrom` goes up too.
- **What the game does not know in a file is kept and written back.** So he can play a day with the older game and lose nothing of the newer one.
- **A file of a newer form that ours cannot play with is left alone**; ours goes on in a file of its own beside it (`save.form1.json`).
- **A file that is broken** (power cut, full disk) is kept aside as `save.unreadable.json`, and the one before it (`save.before.json`) is played. Writing goes to a second file first, which then takes the place of the first.
- The log says at every start which file was read, in which form, and what became of it (`save`).
