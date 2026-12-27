# Project Status

**Current phase:** Phase 3, Zombie AI and World. Step 1 is written and reviewed, and needs a playtest.

## Phase 1, Playable Prototype: complete

Movement, aim, camera, pistol, one zombie type, spawner, health, death, restart, test arena, builds.
Reviewed by Codex and Antigravity at `4af5811`; one confirmed bug fixed.

## Phase 2

| Step | Content | State |
|---|---|---|
| 1. Scavenge and survive | Sprint and stamina, hunger, thirst, 8-slot inventory, loot boxes, finite ammo, food, water, bandages | Works, reported by the project owner |
| 2. Fight and craft | Knife, breakable spiked bat, shotgun, SMG, weapon switching, 4 recipes, discarding, experience and levels | Works, reported by the project owner |

## Phase 3

| Step | Content | State |
|---|---|---|
| 1. Zombies and time | Runner, tank and screamer, wandering, hearing, searching, day/night cycle, spawns that grow by night and by day | Written, not run in Unity |
| 2. World | Larger map with distinct places, loot by location, indoor and outdoor light | Not started |

## Test results

| Check | Result |
|---|---|
| `ProjectZ.Core` NUnit tests, run on .NET 8 | 62 passed, 0 failed |
| Type check against Unity 2021.1 assemblies, with stubs for Input System and URP | Compiles |
| Phase 1 play, EditMode tests, Windows and Linux builds | Works, reported by the project owner |
| Phase 2 step 1 in Unity | Works, reported by the project owner |
| Phase 2 step 2 in Unity | 2 bugs found: number keys crafted instead of using slots while the panel was open; the item of an owned weapon did not equip it. Fixed, and works in a retest |
| Codex review of `4af5811..d70f2ff` | No actionable defects |
| Antigravity review of `4af5811..d70f2ff` | 1 finding confirmed and fixed: a breakable first weapon would crash the game, now refused at start |
| Phase 3 step 1 in Unity | Setup menu ran and its files are committed. Playtest result not reported yet |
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

1. Run the EditMode tests in Unity and playtest Phase 3 step 1.
2. Build Phase 3 step 2, then profile with the maximum number of zombies.
