# 0010 Movements that may be in the game but not handed out are kept locked

Date: 2026-12-30. Status: in force.

## What was asked
The owner wants Mixamo's animations in the game, beginning with swimming ("Mixamo has lot of free animations"), and wants them in
the build that his testers download from GitHub. He was ready to commit the files to this public repository ("I'll take the risk").

## What stands in the way
Adobe's terms for Mixamo allow its characters and animations in a game, royalty-free, and forbid distributing the raw files
(Mixamo FAQ: "Licensing, Royalties, Ownership, EULA and TOS", Adobe community; the FAQ at helpx.adobe.com/creative-cloud/faq/mixamo-faq.html).
A public repository distributes whatever is committed to it, whoever is or is not looking, and copies taken while it is public
remain after it is made private. That rule is Adobe's; neither the owner nor an agent can waive it. The movement brief of
2026-12-29 already said so, and rule 6 of `CLAUDE.md` forbids assets without a licence that covers how they are kept.

## Decision
1. The plain files live in `Game/Assets/_Project/Art/Characters/Licensed/`, which `.gitignore` keeps out of git.
2. The repository holds them only locked: `LicensedAssets/*.enc` (AES-256, `Tools/dev/licensed.sh lock`) with a list of their
   checksums. Locked, they are of no use to anyone without the key.
3. The key is a repository secret, `LICENSED_ASSETS_KEY`, which the owner saves himself. The GitHub build unlocks the files before
   Unity starts (`Tools/dev/licensed.sh unlock`, in both jobs), so the game it builds has them. In the built game they are allowed.
4. Without the key (a fork, a pull request, anyone who clones) nothing is unlocked and the game is built with our own movement of
   the same name: `CharacterFactory` takes `Licensed/Animations/ANIM_Human_<Name>.fbx` where it is there and
   `Human_A/Animations/ANIM_Human_<Name>.fbx` otherwise. So **every licensed movement keeps an open one of the same name behind it**,
   and the public code always builds a whole game.
5. Files are fetched with the owner's private Claude skill `idukki-game-logins` (never in this repository), signed in with the owner's own Adobe session, which he exports himself. No
   password is typed by an agent, and no login is taken out of a browser by an agent.
6. Credit in the game's credits and in `docs/ATTRIBUTION.md`, with which movements are Mixamo's.

## When this changes
The day the repository is private and stays private, the files may be committed plainly (sharing inside a project team is allowed)
and the lock can go. Before the game is sold, read Adobe's terms again as they then stand.

## What it costs
One secret for the owner to save. A second copy of each file in git, locked (about 2 MB a movement with its skin; fetch later ones
"Without Skin" once one file with the skeleton is there, a tenth of the size). The world's signature counts the plain files, so a
build that has the key makes the character's animator anew when they change, and one without the key has another signature.

## Added on 2026-12-31: our own good movements too
The owner, 00:05: "the animation we make ourselves should be encrypted with that key as well, before it is pushed ... so that nobody else can take it"
while the repository is public. From now on every movement we make that is worth taking is kept in the same locked folder: the clips under
`Licensed/Animations`, and what makes them (scripts, paths of the hands) under `Licensed/Making~`, a name Unity passes over. First: the folding of the
mundu. Nothing of it goes into a commit in plain form, not even one that is not pushed yet. This keeps the files of the repository to ourselves; from the
finished game a skilled person can still take a movement out, as from any game.
