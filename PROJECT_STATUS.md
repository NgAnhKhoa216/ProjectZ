# Project Status

**Current phase:** Phase 2, Core Survival. Step 1 works in Unity. Step 2 is being playtested.

## Phase 1, Playable Prototype: complete

Movement, aim, camera, pistol, one zombie type, spawner, health, death, restart, test arena, builds.
Reviewed by Codex and Antigravity at `4af5811`; one confirmed bug fixed.

## Phase 2

| Step | Content | State |
|---|---|---|
| 1. Scavenge and survive | Sprint and stamina, hunger, thirst, 8-slot inventory, loot boxes, finite ammo, food, water, bandages | Works, reported by the project owner |
| 2. Fight and craft | Knife, breakable spiked bat, shotgun, SMG, weapon switching, 4 recipes, discarding, experience and levels | Playtested once: slot keys failed. Fixed, retest needed |

## Test results

| Check | Result |
|---|---|
| `ProjectZ.Core` NUnit tests, run on .NET 8 | 46 passed, 0 failed |
| Type check against Unity 2021.1 assemblies, with stubs for Input System and URP | Compiles |
| Phase 1 play, EditMode tests, Windows and Linux builds | Works, reported by the project owner |
| Phase 2 step 1 in Unity | Works, reported by the project owner |
| Phase 2 step 2 in Unity | 2 bugs found: number keys crafted instead of using slots while the panel was open; the item of an owned weapon did not equip it. Fixed, not retested |
| Performance | Not measured |

## Known limitations

- Company name is still Unity's `DefaultCompany`. It is part of the save path, so set it before Phase 7 adds saves.
- Items cannot be moved between slots, and throwing a stack away destroys it.
- Crafting gives no message when the bag is too full for the result.
- No rifle yet. More weapons are Phase 6.
- Melee and bullets can hurt other players. Decide on friendly fire in Phase 4.
- Loot and need numbers are first guesses and need playtesting.
- Graphics are primitives. There is no audio or animation. Keyboard and mouse only.

## Next tasks

1. In Unity, run **Project Z > Set Up Prototype** again, run the EditMode tests, and playtest step 2.
2. Commit the generated files, then tune the assets in `Assets/_Project/Configs/`.
3. Have Antigravity and Codex review Phase 2, then start Phase 3.
