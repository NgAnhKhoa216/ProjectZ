# Project Status

**Current phase:** Phase 4, LAN Multiplayer. Step 1 works. Step 2 is written and needs a test on two
computers.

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
| 1. Zombies and time | Runner, tank and screamer, wandering, hearing, searching, day/night cycle, spawns that grow by night and by day | Works, reported by the project owner |
| 2. World | 100 x 100 m town with homes, market, clinic, warehouse and checkpoint, loot by place, dim interiors under roofs, spawns near the player | Works, reported by the project owner |

## Phase 4

| Step | Content | State |
|---|---|---|
| 1. Room and lobby | Main menu, 6-digit room codes, LAN discovery, joining by address, lobby with names and ready, clear error messages | Works, reported by the project owner |
| 2. Playing together | Start for everyone, synced players, zombies, combat, loot and day, no friendly fire, disconnects during play | Written, not run in Unity |

## Test results

| Check | Result |
|---|---|
| `ProjectZ.Core` NUnit tests, run on .NET 8 and on Mono 6.8 | 107 passed, 0 failed. Includes a walk through the town layout and discovery over real UDP |
| Discovery between isolated Linux network namespaces | Right room found in about 0.6 s, wrong code finds none, a shared code lists both rooms |
| Two physical computers, Windows and Linux in all four combinations | Not run |
| Type check per assembly against Unity 2021.1, with stubs for Input System, URP, UI documents and Netcode | Compiles |
| Phase 1 play, EditMode tests, Windows and Linux builds | Works, reported by the project owner |
| Phase 2 step 1 in Unity | Works, reported by the project owner |
| Phase 2 step 2 in Unity | 2 bugs found: number keys crafted instead of using slots while the panel was open; the item of an owned weapon did not equip it. Fixed, and works in a retest |
| Codex review of `4af5811..d70f2ff` | No actionable defects |
| Antigravity review of `4af5811..d70f2ff` | 1 finding confirmed and fixed: a breakable first weapon would crash the game, now refused at start |
| Phase 3 step 1 in Unity | Works, reported by the project owner |
| Codex review of `fd0832c..cfd862e` | No actionable defects |
| Antigravity review of `fd0832c..cfd862e` | 2 findings confirmed and fixed: starting zombies failed when no type appears on day 1; no zombies spawned for a player in some map corners |
| Phase 3 step 2 in Unity | Works, reported by the project owner |
| Phase 4 step 1 in Unity | Works, reported by the project owner |
| Codex review of `d5f50df..43b927d` | 1 finding, rejected: Netcode does ask for approval of the host itself, so its name is known |
| Antigravity review of `d5f50df..43b927d` | 2 findings confirmed and fixed: correction against a wall, and a guard for more than 64 loot boxes |
| Phase 4 step 2 in Unity | Setup menu ran. Playing together not reported yet |
| Crouch, sneak attack and crosshair in Unity | Works, reported by the project owner |
| Performance | Not measured |

## Known limitations

- Company name is still Unity's `DefaultCompany`. It is part of the save path, so set it before Phase 7 adds saves.
- Items cannot be moved between slots, and throwing a stack away destroys it.
- No rifle yet. More weapons are Phase 6.
- In co-op a dead player stays dead until the host restarts. There is no way to leave mid-game except by dying.
- The menu has no Continue or Settings yet. They come with Phase 7.
- Loot and need numbers are first guesses and need playtesting.
- Graphics are primitives. There is no audio or animation. Keyboard and mouse only.

## Next tasks

1. In Unity, run **Project Z > Set Up Prototype** again, run the EditMode tests, and play together on two computers.
2. Have Antigravity and Codex review Phase 4.
3. Phase 5: all four Windows and Linux combinations.
