# Project Status

**Current phase:** Phase 1, Playable Prototype. Code is written but has **never been opened in Unity**.

## Implemented, not yet verified in the editor

- Player movement relative to the camera, mouse aim, 3/4 follow camera
- Pistol: fire rate, spread, magazine, reload (unlimited spare ammunition until Phase 2)
- One zombie type: sight, chase, readable wind-up attack that can be dodged, death
- Spawner, health, death, restart, prototype HUD
- Test arena, URP setup, Windows and Linux build menus

## Test results

| Check | Result |
|---|---|
| `ProjectZ.Core` NUnit tests, run on .NET 8 | 19 passed, 0 failed |
| Type check of all scripts against Unity 2021.1 assemblies, with hand-written stubs for Input System and URP | Compiles |
| Compile in Unity 6000.3 | Not run: Unity unavailable in the development container |
| Setup menu, Play mode, performance | Not run |
| Windows and Linux builds | Not run |

## Known limitations

- No `.meta` files yet. Commit the ones Unity creates on first open, before anyone else opens the project.
- Graphics are primitives. There is no audio or animation.
- Keyboard and mouse only.

## Next tasks

1. Open the project in Unity 6000.3.26f1 and follow README "Open and play". Fix whatever breaks.
2. Run the EditMode tests in Unity. Play the prototype and tune the config assets.
3. Build for Windows and Linux.
4. Milestone reviews by Antigravity and Codex, then close Phase 1.
5. Phase 2: inventory, looting, ammunition, stamina and sprint, hunger and thirst, crafting.
