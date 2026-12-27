# Project Status

**Current phase:** Phase 1, Playable Prototype. The prototype runs in the Unity editor. Both milestone
reviews are done. Unity tests and builds are still open.

## Implemented

- Player movement relative to the camera, mouse aim, 3/4 follow camera
- Pistol: fire rate, spread, magazine, reload (unlimited spare ammunition until Phase 2)
- One zombie type: sight, chase, readable wind-up attack that can be dodged, death
- Spawner, health, death, restart, prototype HUD
- Test arena, URP setup, Windows and Linux build menus

## Test results

| Check | Result |
|---|---|
| `ProjectZ.Core` NUnit tests, run on .NET 8 | 19 passed, 0 failed |
| Compile and setup menu in Unity 6000.3.26f1 on Linux | Works, reported by the project owner |
| Play mode: move, aim, shoot, reload, zombies chase and hit, restart | Works, reported by the project owner |
| EditMode tests inside Unity | Not run |
| Codex review of `4af5811` | No actionable defects |
| Antigravity review of `4af5811` | 1 bug confirmed and fixed: R restarted right after death, now Enter. Camera code tidied |
| Restart with Enter, in Unity | Not run |
| Performance | Not measured |
| Windows and Linux builds | Not run |

## Known limitations

- Company name is still Unity's `DefaultCompany`. It is part of the save path, so set it before Phase 7 adds saves.
- Graphics are primitives. There is no audio or animation.
- Keyboard and mouse only.

## Next tasks

1. Run the EditMode tests in Unity. Tune the config assets.
2. Build for Windows and Linux.
3. Close Phase 1 when both pass.
4. Phase 2: inventory, looting, ammunition, stamina and sprint, hunger and thirst, crafting.
