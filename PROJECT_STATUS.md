# Project Status

**Current phase:** Phase 2, Core Survival. Step 1 is written and needs a playtest in Unity.

## Phase 1, Playable Prototype: complete

Movement, aim, camera, pistol, one zombie type, spawner, health, death, restart, test arena, builds.
Reviewed by Codex and Antigravity at `4af5811`; one confirmed bug fixed.

## Phase 2

| Step | Content | State |
|---|---|---|
| 1. Scavenge and survive | Sprint and stamina, hunger, thirst, 8-slot inventory, loot boxes, finite ammo, food, water, bandages | Written, not run in Unity |
| 2. Fight and craft | Melee, more guns, weapon switching, crafting, basic progression | Not started |

## Test results

| Check | Result |
|---|---|
| `ProjectZ.Core` NUnit tests, run on .NET 8 | 35 passed, 0 failed |
| Type check against Unity 2021.1 assemblies, with stubs for Input System and URP | Compiles |
| Phase 1 play, EditMode tests, Windows and Linux builds | Works, reported by the project owner |
| Phase 2 step 1 in Unity | Not run |
| Performance | Not measured |

## Known limitations

- Company name is still Unity's `DefaultCompany`. It is part of the save path, so set it before Phase 7 adds saves.
- Items cannot be dropped or moved between slots.
- Loot and need numbers are first guesses and need playtesting.
- Graphics are primitives. There is no audio or animation. Keyboard and mouse only.

## Next tasks

1. In Unity, run **Project Z > Set Up Prototype** again, run the EditMode tests, and playtest step 1.
2. Commit the generated files, then tune the assets in `Assets/_Project/Configs/`.
3. Build step 2, then have Antigravity and Codex review Phase 2.
