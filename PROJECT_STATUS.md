# Project Status

**Current phase:** Phase 7, Finalization. Phase 6 works. Steps 1 to 3 of Phase 7 work. Step 4,
packaging, is written and needs a test with a real release.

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
| 2. Playing together | Start for everyone, synced players, zombies, combat, loot and day, no friendly fire, disconnects during play | Works, reported by the project owner |

## Phase 5

Each combination needs two physical computers with the same build. Check joining by code and by address, movement,
combat, loot, crafting, death and restart, and leaving as guest and as host.

| Host | Guest | Result |
|---|---|---|
| Linux | Windows | Works, reported by the project owner |
| Windows | Linux | Works, reported by the project owner |
| Windows | Windows | Not run: needs a second Windows PC |
| Linux | Linux | Not run: needs a second Linux PC |

Code audit for platform differences (paths, file name case, system calls, number formats, byte order): nothing found. `TypingToolGuard` is the only Windows-only code since then.
Save compatibility comes with saves in Phase 7.

## Phase 6

| Step | Content | State |
|---|---|---|
| 1. Sound and HUD | 32 original sounds, calm and danger music, day and night ambience, new HUD with bars, slots and damage flash | Works, reported by the project owner. Recordings replace the poor generated sounds, and every item has its own. Works, reported by the project owner |
| 2. Building and defence | Barricade, wooden wall, spike trap, repair, take down, zombies break through | Works, reported by the project owner |
| 3. Content | Hunting rifle, assault rifle, machete, first aid kit, bloater, stalker, five new places on a 140 x 140 m map, windows in houses | Played by the project owner: too many and too fast zombies, changed in step 4 |
| 4. Pace and hordes | Slow but deadly zombies, danger by player level, hordes, quiet start, flashlight switch, 8 build directions | Works, reported by the project owner |
| 5. Animals | Deer, wolves and bears, normal and infected, in fitting places, with meat to take and cook | Works, reported by the project owner |
| 6. Height | Jumping, climbing on crates, cars, fences and through windows, outside stairs to 5 roofs, shooting down, gun echoes by surroundings | Works, reported by the project owner. A box on a roof showed through, fixed in step 7 |
| 7. Bags and screens | Pockets and three bags, bag and stats screen, mini map and map, pause menu, real gun and swing recordings | Works, reported by the project owner |
| 8. Doors and floors | Doors that open, break and can be built, inner stairs, upper floors in 5 buildings, an apartment block with 3 storeys | Works, reported by the project owner |
| 9. Look of the town | Isometric camera, low-poly houses, streets, cars and trees with muted textures, items can be dropped | Played by the project owner. Found: hidden on the stairs, a vent without a body, light through doors, lost behind walls. All fixed and working |
| 10. Look of the living | Low-poly people, zombies and animals that walk, aim, swing, climb and fall, 8 weapon models, sound and name on weapon change, T for crafting, faster with a blade, flashlight off at the start. Second round: 13 weapon poses with hands on the weapon, flashlight in hand or on the gun, stab, slow walk, strikes that can be dodged, search time by box size. Third round: glass that breaks, climbing through windows, quiet doors, fall damage | Works, reported by the project owner |
| 11. Look of small things | Fridges, drawers, lockers, chests and cartons to search, which stand open once empty; beds, sofas, tables, desks, counters and hay; blood; muzzle flash with light | Played by the project owner. Found: bodies on hidden floors showed, too little blood. Both fixed and working |

## Phase 7

| Step | Content | State |
|---|---|---|
| 1. Settings | Volume, sounds, music, fullscreen and VSync in the main and pause menu. With it: marks on the map, a new crouch, jumping stands up, legs step where the player walks | Played by the project owner. Found: the walk looked like a dance, and windows shone at night. Both changed. Works, reported by the project owner |
| 2. Saves | Alone and for a co-op host, each in its own file: saved every minute, on pause and on the way out. Continue in the menu and in the LAN menu, friends are found by name, the run ends when everybody is dead. With it: crouching with a gun on one knee, a jump of its own that costs 25 stamina, shots in the air spread 16 degrees more, Exit Game also ends play mode, the interact key no longer breaks windows | Works alone and in co-op, reported by the project owner |
| 3. Speed | Measure with many zombies, fix what is slow | Measured in the editor on a laptop with Intel UHD graphics, while recording the screen: 52 fps in the quiet town, 38 fps with 71 creatures. About 14 of 26 ms were the game, the rest the editor. Hidden zombies are not posed any more, and the HUD refreshes half as often. A real build stays above 60 fps on the same laptop, reported by the project owner. Done |
| 4. Packaging | Icon, version 0.9.0, Build Both, `tools/release/package.py` with a guide and the licences for players, co-op goes on in the background, 0.8 s rest between jumps | Written, not run in Unity. The packing script was tested with a made-up build |

## Wishes before 1.0

| Round | Content | State |
|---|---|---|
| 1. Feel | Gun down until it is needed, aiming with the right button, a scope for the hunting rifle, reload animations, zoom with - and =, nearer view in buildings, slower walk, more light in buildings | Works, reported by the project owner |
| 2. Wounds | Scratches, cuts, bites and fractures on 7 parts of the body, bleeding, infection, bandages that get dirty, disinfectant, splints, painkillers, a health screen (H), limping, a trail of blood, heartbeat near death | Works, reported by the project owner |
| 3. Pictures | A picture for all 24 items in the bar, the bag and the crafting list. With it: a gun rests across the knee while crouching and only comes up to aim or shoot | Written, files made in Unity by the project owner |

## Bigger plans

The release waits for these. The order is the wish of the project owner.

| Step | Content | State |
|---|---|---|
| 1. Knocked down | At 0 health a last stand with 80 health, 60 seconds and 12 bullets, helping friends up, treating friends, getting up alone with a bandage or first aid kit | Works, reported by the project owner |
| 2. Safe house | Beds of the town and built ones to sleep through the night, which heals, and built storage boxes with 16 slots that are saved | Works, reported by the project owner |
| 3. Weather | Clear, cloudy, rain, thunderstorm, fog and heat wave with temperatures. Rain and thunder cover noise, fog shortens the sight of zombies. Players get wet, cold or too hot, cough and get a fever. A campfire that burns down | Works, reported by the project owner |
| 4. Bigger town | 260 x 260 m instead of 140 x 140 m: a ring road, hospital, suburb, church, factory, garage, motel, diner, second gas station, military base, cabin and woods. 4 cars for up to 4 players each, with fuel, damage, headlights and noise | Written, not run in Unity |
| 5. Modes | Endless Survival as before, and Story mode: find 4 radio parts, repair the radio in the police station, hold out against hordes at the military base, and get everybody to the helicopter. Alone and in co-op, each with its own saved game | Works in a first look, reported by the project owner together with the second wish list |

## Second wish list

17 wishes from the project owner after the first look at the big town. One round after the other, each playable.

| Round | Content | State |
|---|---|---|
| 1. Bugs and small things | Messages when somebody cannot sleep, no sleep with 4 zombies within 20 m, crates and cabinets instead of white boxes, 12 shelf parts to search in the supermarket, a bloody explosion with camera shake, falling down at 0 health, the goals of the story at the left side, zoom and drag on the map, 14 random starts | Works in a first look, reported by the project owner |
| 1b. After the first look | Kneeling to search anything low, dead zombies with things in their pockets, police and medic zombies, slower turning, goods with real shapes, radio parts hidden in random boxes, zombies that beat the windows of a car in before they reach the people | Works in a first look, reported by the project owner |
| 2a. Fighting | Two strikes of its own for knife, bat and machete, and a strong attack that throws zombies back. 11 new zombie bodies with 15 outfits, 4 ways to walk, 3 ways to strike, flinching, staggering, falling on the back or the face. Two headlights, no flashlight while down | Seen in play by the project owner, who asked for better deaths and kneeling, see 2b |
| 2b. Windows, hordes, limbs | Zombies beat window glass in, climb through one by one, and break a barricade behind it first. Up to 120 zombies instead of 60, larger hordes that hunt for 100 seconds. Heads burst, arms and legs come off, without a leg they crawl. They die on their knees and then on their face. Kneeling instead of a wide squat. Cars knock over lamps, bins, hydrants and grave stones. Fix: the floor vanished for a frame when crouching upstairs | Seen in play by the project owner, who sent the points of 2c |
| 2c. After playing 2b | Climbing over fences in one move and a smoother climb, other crash sounds for metal, wood, stone, bins and poles, trash that flies out of bins, animals that run from cars, crawling zombies that can be hit, bandages that only slow down, visible bags, body armour and helmets, holding or dragging what hurts | Written, not run in Unity |
| 3. Vehicles | 12 instead of 4: cars, pickups, vans, trucks and motorbikes, each with its own model, speed, weight and tank. Some tanks are empty in every new game. Rain makes roads slippery, heat wears the engine, cold makes it start late, and a damaged engine is weaker. Riders of a motorbike are seen, can be hit, and fall off in a crash. Needs Rebuild Town | Written, not run in Unity |
| 4. Nature | 713 trees of 4 species in 16 shapes, denser woods and trees between the houses, thick grass, ferns, flowers, bushes, stones and fallen trunks. An axe fells a tree with 6 strikes, or 3 strong ones. It falls away from the player, crushes zombies, leaves a stump and drops wood. Crowns between the camera and the player are hidden. Needs Rebuild Town | Written, not run in Unity |
| 5. The really big map | About 3 times the land, with a lake, a sea, beaches, forests, fields and rocks as its edge instead of a square. 91 buildings, about half of them new: a village at the lake, a harbour with containers and halls, cabins, a sawmill and a campsite in the north, farms in the south. New buildings have several rooms, and all have furniture: about 2100 pieces of over 50 kinds, also rugs, papers and stains. 22 vehicles, 24 starts, 263 boxes. Radio parts are hidden in 4 kinds of places each, with vaguer hints. The town is now built from its plan when the game starts, so the scene file is small. Needs Rebuild Town and a new game | Written, not run in Unity |
| 6. New look of all screens | Nearly black panels with thin lines and orange marks, after the reference picture of the project owner, and an own font. Tabs for inventory, health, crafting and map, an item list with kinds, equipment around the figure, crafting by mouse. Slim health bars, clock above the map, labels for what is wrong, a dashboard in cars, a goal list, and a main menu with a picture of the town. Shooting is no longer possible while the crafting screen is open | Written, not run in Unity. Every screen was drawn from its real code with a stand-in for UI Toolkit |
| 7. Before the release | Every gun has its own shot and its own echo: the stronger, the deeper, longer and further. Zombies hear strong guns from further away. New: sniper rifle and chainsaw with a fuel tank. The map is drawn like a printed one, with a legend, area names and colours for what a building holds. The menu has its own music and 5 moving scenes with fog and walking zombies. Fix: no HUD in the editor, because one element was made while Unity still loaded the scene | Written, not run in Unity |
| 8. Reloading | Every gun has its own reload sound, in step with the hands. Magazines, shells and cartridges are seen in the hand, a pump or bolt moves after a shot, and a fuel can fills the chainsaw. Shots, reloads and the chainsaw are CC0 recordings, see `ASSET_LICENSES.md`. Own sounds go to `Audio/MyGuns` | Written, not run in Unity |
| 9. Arrival and winter | A new game begins with a story: a plane crash, a shipwreck or a bunker. Friends wake up apart from each other. Everybody has only a knife. Two difficulties, Baby and Nightmare, in every mode. Snow and blizzards that slow people, zombies and cars, and cars that dig themselves in. A survival book (J, and in the menu). The map is an old field map with arrows. New places: bunker, radar, palisade camp with a lookout, wrecks, and 16 bear traps in the woods. Slower walking, a day of 40 minutes, the bag opens after a search, sounds and movement in the menu. Fix: the character turned round and round when the pointer was on it | Written, not run in Unity |
| 10. Rooms | 1036 pieces of furniture can be searched: fridges, wardrobes, drawers, desks, lockers, shelves and more, each with fitting things. A home has 4 to 31 places instead of 1 to 3, and an open door or drawer shows an empty one. New furniture, pictures, shelves, clocks and posters on walls, clothes, bottles and books on floors. Light in the shade comes more from above, so things have edges there. Fix: the top of cupboards and wardrobes flickered, and a test now looks for this in all furniture | Written, not run in Unity |
| 11. Wild life and wrecks | New: boars that charge, leopards, snakes with venom, rabbits, and the lurker, a silent zombie from level 5 that only moves while nobody looks at it. What was found lies below the bag, and stacks are dragged between the bag, a box and the ground. Pouring fuel into a car and repairing it take 4 seconds and are seen. The plane and the ship have new, much more detailed models. Boxes hold what they look like. Fixes: deer never attack any more, animals always fall over when they die, and shots reach crawling zombies, also from the ground | Written, not run in Unity |
| 12. Fire and films | Thrown: molotov cocktail (liquor and cloth), grenade (only found) and gas bomb (disinfectant and scrap). Holding G shows the flight and the place, letting go throws. Fire spreads from zombie to zombie, burns players too, and rain shortens it. Permanent fires at the plane, on 6 cars and on 3 roofs. Three opening films of 27 seconds with own sound: the plane in the storm, the ship and the giant wave, and the accident in the laboratory, where the player is a lucky intern. The buttons of the pause menu have the sounds of the main menu | Written, not run in Unity |
| 13. Three beginnings, skills and roles | After the film the character crawls out of the plane, wakes up on the beach with a gull on the head, or runs from the exploding bunker. Space skips only the film. Each beginning has its own problem (wounds, half the water, smoke in the lungs) and weapon (crash axe, crowbar on the beach, fire extinguisher). The plane crashes on the ground, and a hacker opens the tank. Every level gives a point for one of 6 skills. Two weapon slots, Q changes between them. The inventory has squares, tabs and details. 6 roles in co-op with own clothes. New clothes for everybody. Fix: the edge of axes and machetes goes ahead in a swing. After a clip of the project owner: everything can be dragged both ways between bag, box, weapon slots, head and torso, and a filled place swaps. After more feedback: getting up goes over hands and knees or over sitting, the survivor wears the same clothes in the film of the bunker, things on the ground look like what they are, F closes a box that it emptied, and the lurker comes only at night and no longer stands still for somebody who walks up to it. Axes, crowbars, bats and extinguishers are carried on the shoulder and held with both hands, long blades are held low, and searching needs 1 m instead of 2. The crawl out of the plane moves elbows and knees, the crash axe lies next to the player and is held with both hands, and things are used straight out of an open box | Written, not run in Unity |
| 14. Cars, guns and flying zombies | New models for all vehicles, parked cars (three shapes, some with an open bonnet and a missing wheel) and the six guns, cut from curved outlines. Three dashboards with needles, warning lamps and a clock. A zombie that a car kills flies and rolls as a ragdoll, and one that survives is thrown back. Fix: a guest in co-op sees black with a line until the host has said where everybody is, and no longer the team in the street. After a clip: fires have flames with a shape, and their light no longer blinks on the ground (at most 8 lamps light one thing, and only the 4 nearest fires have one). A searched box stays open behind the other tabs, and the health page uses medicine out of it. Nobody climbs or jumps up a wall and through a pitched roof any more, from inside or outside | Written, not run in Unity |
| 15. Watch your back | The character sees only ahead, 62 degrees to each side and a little around the body. The rest is dark, and zombies there are not drawn, only heard. Climbing through windows and over fences takes 1.6 s (zombies 2.5 s) in one movement with hands on the edge and one leg after the other. Climbing onto something takes 1.1 to 2 s. A bear trap shuts around the leg: the character sits down and pulls it open for 5.5 s, also seen by teammates. Bare hands have poses of their own: bent arms for a run, fists for a fight, and punches with both hands. New models for knife, machete and chainsaw, and new pictures of guns and vehicles in the survival book. Fix: fire showed dark squares, because Unity freed the pictures of its particles after a scene was loaded (found in the code, not seen here) | Written, not run in Unity |
| 16. Twice the size | The land goes on 160 m in the north and in the south (600 x 800 m). Industry in the north: power plant with cooling towers, turbines and transformers, a factory with two halls of machines, a warehouse, an army base, an auto shop, a gas station and a car wash. South town: a prison with two blocks of cells, a mall, a high school with a gym, the police headquarters and a pharmacy. Every building is new: 34 floor plans drawn with letters, with halls, rooms, cells, windows and furniture that fits. 24 new large things, such as conveyor belts, racks, bunks, car lifts and fuel pumps. Yards and parking lots are paved, tall fences are of wire, flat roofs have skylights and fans. 28 ladders lead to flat roofs (E). 141 buildings, 2757 places to search, 221 doors, 28 vehicles. The plan is made in a third of the time, and boxes and doors that do nothing cost no time any more. Old saved games open in the new town: players keep their things and are put on free ground, but boxes, doors and hidden radio parts are new. Needs Rebuild Town | Written, not run in Unity. Drawn from the real plan and looked at |
| 17. Eating and medicine | Using a thing takes time and is seen, also by teammates, with the thing in the hand: three bites out of a can (3.4 s), a bottle that is opened and emptied (2.8 s), pills shaken into the palm (2.6 s), and disinfectant that is poured over the arm and wiped. A kit stands on the ground and is used kneeling. Walking is possible but slow, except with a kit. Shooting, E or a jump stops it, and then nothing is used up | Written, not run in Unity. Poses drawn and looked at |
| 18. Sight, windows, doors | Everything behind the back of the player is pitch black with a sharp edge that begins at the shoes, and the own body stays bright. Zombies dive head first through a broken window, land on the face and get up; until then every hit counts twice, and a killed one falls out of the frame. Doors and windows look different for homes, shops, schools and hospitals, army and industry, farms, and gates of halls. The bunker has no door any more: it lies blown off in front. The extinguisher lies on the ground there. The rattle of the snake is new, drier, quieter and heard only 12 m away | Written, not run in Unity. Dive and doors drawn and looked at |
| 19. First hours and guide book | After the scene of the arrival a scenario leads through 7 to 8 steps with a story of its own for plane, ship and bunker: open the guide (G), pick up the weapon, fight the one who comes along, heal, drink, make a bag, find a house (ring on the map), sleep. The guide book only shows what the player has fought, picked up or seen, with a new chapter of all things. Throwing moved from G to V. The book of the menu can be emptied | Steps tested, the rest not run in Unity |
| 20. A denser town | 285 buildings instead of 141. `TownInfill` goes along both sides of every street: narrow shops wall to wall around the crossings of the main streets, homes with a drive, a parked car and a fenced garden elsewhere, and a trailer park in the south east. 19 new side streets make blocks between the lake, the old town and the harbour, in the north and in the south. Windows 1280, loot 6144 and structures 736 fit in the messages | Plan tested, drawn and looked at, not run in Unity |
| 21. Hills | The land goes up to 12 m above the water, highest in the woods between the districts. Below every building, yard and fence it is level, and nothing is steeper than 26 %. Streets, grass, snow and everything on the ground follow it. Cars, abandoned cars and tents lean with the hill, shots follow the slope, and the lines of height on the map are real now. The land is drawn in 192 parts, so that only the near ones cost anything | Ground and draping tested, drawn and looked at, not run in Unity |
| 22. Blur, death scene, tutorial card | After the first run of points 18 to 21 by the project owner. Behind the back it is out of focus and a little paler instead of black (`Resources/SightBlur.shader`). When the character dies the view closes in on the body, and then come the cause, the time survived, the kills, a piece of advice and buttons. Every step of the first hours is a card that starts in the middle of the screen with a moving picture of the key, and an arrow hops over the thing it is about. A kill from before the lesson counts | Written, not run in Unity. The shader was never compiled |
| 23. Nobody inside of a ship | Clip of the project owner: the captain stood inside of the hull and struck through it. The insides of large solid things are no longer walkable, for any zombie or animal, and whoever comes for a lesson begins at a place with a way to the player | Written, not run in Unity |
| 24. Felled trees, last step, glass | A felled tree slips off its stump, lies along the hill instead of in the air, leans against a wall instead of through it, takes its snow along and sinks into the ground at the end. Dead bodies and dropped things lie along the hill too. The last step of the first hours is done at a bed, also by day. K skips a step, holding it skips the tutorial, and both can be clicked. Behind the back it looks like a pane of frosted glass with reflections and a bright edge | Written, not run in Unity |
| 25. Blows, guard, inner doors | A blow can make the player stumble, or throw them on the back: 3.8 s until they stand again, with 1.6 times the damage meanwhile, and another blow can throw them back down. Z or the wheel button pushes, and held it blocks what comes from ahead, for stamina and wear of the weapon. `Balance` and `BalanceTuning` in Core hold the rules. Doors can be struck and shot down: glass fast, steel hardly. 510 doors with one leaf between rooms, and somebody waits right behind some of them. The list of structures is sent in parts. The tutorial card no longer hangs after the last step (it began a step behind the end, which was the red error). No stripes behind the back, and at night the clear view is as wide as the light of the torch | Rules tested, poses drawn and looked at, not run in Unity |
| 26. Map that fills itself, more to craft | Both maps are blank paper at first, and show what the player has been near to (36 m). It is saved for the host's player. Nine new ingredients and foods, a spear, a sledgehammer and a pipe bomb, and 14 recipes, also for armour, ammunition from gunpowder and stew. Animals give leather. The list of recipes scrolls | Tested outside of Unity, pictures drawn and looked at, not run in Unity |
| 27. Houses that differ | Six shapes of sloped roofs, 13 new colours of walls and roofs, chimneys, dormers, porches with rails, awnings, false fronts of shops, shutters, flower boxes, beams and stone bases. Five new plans of homes, and a garage, a shed or a guest room beside some of them. The same place always gets the same look. `RoofModel`, `WallModel` and `TownStyles` hold it, packed into the one byte that a block has for its turn. Nobody bumps into the posts of a porch | 318 tests pass, streets drawn from the real plan and looked at, not run in Unity |
| 28. Faster into the game, see-through crowns, guard | `TownShapes` makes the plan and the land in the background while the menu is open, on all cores, and keeps them for the next game. `ArenaNavMesh` keeps the ways of the zombies for the next game, and the editor saves them in `Resources/Ways` (not in git). `LoadingView` covers the screen. The crown of a tree in front of the player becomes a sieve and the trunk stays, where the whole tree vanished before. Codex P1, a guard while down: confirmed and fixed, `Simulate` takes the guard away in every tick, and so does every fall | The land is the same as from one thread, tested. Shader and loading screen not run in Unity |
| 29. Crossings, rocks and bushes | Old roads are cut where a street of the town crosses them. Before, two kinds of asphalt lay at the same height and flickered. About 300 solid rocks in the woods and meadows, which zombies and cars go around. Small stones still are only scenery. New shapes of rocks, bushes and fallen trunks (`GroundModel`) | Tested, drawn and looked at, not run in Unity |

## Test results

| Check | Result |
|---|---|
| `ProjectZ.Core` NUnit tests, run on .NET 8 and on Mono 6.8 | 302 passed, 0 failed. Includes a walk through the town layout and discovery over real UDP |
| Discovery between isolated Linux network namespaces | Right room found in about 0.6 s, wrong code finds none, a shared code lists both rooms |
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
| Own review of `b158c00..4cc4a41` for version 1.0.0, by reading networking, saving, player, vehicles, story, zombies and structures | 4 findings fixed: the sound of a zombie beating on a window with a number above 255 came from another window for guests, a motorbike above 54 km/h was too slow for guests, one click on Restart in the pause menu threw the game away, and all 44 animals of the map were calculated all the time |
| Codex review of `3465776..bee6364` | 1 finding rejected: medicine in a searched box does work. Every box, body and storage box calls `ToggleBox`, which sets `storage`. `shownBox` only exists on a guest, whose click goes to the host, and there `storage` is set |
| Codex review of `2480871..db5fe65` | 1 finding confirmed: the committed Town scene has 19 loot tables, and 25 are needed, so the town stopped with an error before Set Up Prototype had run. The snow materials had the same problem. Fixed: the town is built without them and says what to do. The scene itself is still old until Set Up Prototype has run and its files are committed |
| Codex review of `b158c00..db359b6` | 1 finding confirmed and fixed: Build Both from a shell stopped after the Windows build |
| Codex review of `2e31baf..b158c00` | The same finding about comparing enum values as before, rejected for the same reason |
| Antigravity review of `2e31baf..b158c00` | 1 finding confirmed and fixed: a crash right after changing settings lost them. Rejected: a save path without a folder and a missing door type, which cannot happen here |
| Codex review of `25202bd..c0167d5` | 1 finding rejected: C# does compare enum values with `<`, and the code compiles and runs |
| Antigravity review of `25202bd..c0167d5` | Too many windows are now reported. The blocked landing was checked already, but it led to a real bug: climbing onto a sill through whole glass, fixed |
| Codex review of `66987ce..65c4e87` | No findings |
| Antigravity review of `66987ce..65c4e87` | 1 finding confirmed and fixed: something between two hidden floors could show for one frame |
| Codex review of `9e63a58..9c2f521` | 1 finding confirmed and fixed: a horde could contain a member without a type, which stopped the horde with an error |
| Antigravity review of `9e63a58..9c2f521` | The same finding, and Mono crash dumps in the project folder, now ignored by git |
| Codex review of `d5f50df..43b927d` | 1 finding, rejected: Netcode does ask for approval of the host itself, so its name is known |
| Antigravity review of `d5f50df..43b927d` | 2 findings confirmed and fixed: correction against a wall, and a guard for more than 64 loot boxes |
| Phase 4 step 2 in Unity | Works, reported by the project owner |
| Crouch, sneak attack and crosshair in Unity | Works, reported by the project owner |
| Performance | See Phase 7 step 3 and `docs/speed-test.txt` |

## Known limitations

- Zombies use stairs but do not climb. Broken glass does not come back. Structures can only be built on the ground.
- Animals and zombies ignore each other. Deer have no sound.
- 527 of 539 windows on the ground can be climbed by zombies. The giant and those without a leg cannot climb.
- Body armour does not wear out and cannot be taken off. There are no other clothes to find yet.
- Grass does not move in the wind, and nobody can hide in it. Felled trees do not grow again, and their place stays
  a detour for zombies.
- Knocked over lamps and bins stand again after loading a saved game.
- Whether a laptop keeps up with 120 zombies is not measured yet. Project Z > Speed Test now uses 110.
- A shop sign stays visible when the wall behind it is hidden.
- A broken town door does not come back, but players can build a new one.
- 2757 of 3072 places to search, 612 of 640 windows, 2681 of 3072 trees, 28 of 32 vehicles and 237 of 640 structures (doors and bear traps) are used by the town.
- The new buildings in the north and in the south have one floor. Zombies do not climb ladders, and wait below.
- Broken windows, empty boxes and felled trees reach a guest within four snapshots, which is a fifth of a second more.
- Animals exist only within 100 m of a player. Hurt ones are healthy again when somebody comes back.
- On a guest's computer a car follows the host about a tenth of a second late, because it is not predicted.
- The helicopter is not solid. In Story mode a guest sees the mode only once the game starts.
- Nobody can shoot out of a car. A car cannot tip over, and it does not drive on anything but the ground.
- Marks on the map are lost on a restart, but not in a saved game. Teammates do not see them.
- Only whole stacks can be moved or dropped. The oldest of more than 100 dropped
  stacks disappears.
- In co-op a dead player stays dead until the host restarts.
- On Windows a keyboard hook keeps UniKey away from letters and digits while playing. Another program with a hotkey on
  a plain letter or digit may not notice it during play. Works, reported by the project owner.
- KDE's Shake Cursor draws a huge arrow over the game when the mouse moves fast. Turning it off in System Settings works.
  Whether keeping the mouse inside the window also stops it is not known yet.
- In a saved game zombies, animals, corpses and blood are not kept, and new ones come.
- Only the host has the file of a co-op game. Friends are found by name, so two with the same name can get each
  other's things. Who was dead when it was saved starts over.
- The ground does not look wet in the rain. Animals and zombies feel no weather, and trees do not keep rain off.
- Loot, weather and need numbers are first guesses and need playtesting.
- Keyboard and mouse only. Blood stains differ a little between host and guests, and the oldest of 200 disappears.

- An old saved game opens in the new town, with new doors, boxes and hiding places. What was built inside of a new wall is gone.
- The rooms are furnished by rules, not by hand. Some large halls look empty in a corner.
- Nobody can swim. The water, the rocks and the wild forest are the end of the map.

- In co-op a guest's map is blank again in every session.
- In an old saved game there are no bear traps in the woods, the difficulty is Baby, and the arrival is not told.
- The arrival is a film. If a computer cannot play it, there is a picture with the same story. The scene after it is only seen by its own player: teammates already stand there.
- Old saved games: levels give points instead of health and damage, and weapons beyond two go into the bag or lie at the feet.
- Each computer lets its own ragdoll fly. Those of guests are pulled to where the one of the host lies. At most 12 move at a time, and animals fall as before.
- A bag cannot be taken off, because its slots are the inventory.
- A role is chosen anew in every room and is not saved. Its things are only for a new game or a new player.
- The explosion of the bunker is only seen. The bunker still stands and can be searched.
- A weapon that goes back into the bag remembers its hits and rounds only until the game is loaded again.
- The opening films were rendered outside of Unity from the models of the game. The program for that is not in the repository.
- Fires and gas of thrown bottles are not saved. Fire does not damage houses, trees or structures, and grenades do not blow up cars. Zombies walk into fire without fear, also into the permanent ones.
- Cars are as fast uphill as downhill, and what players build stands upright, also on a slope.
- Teammates see the pouring, but do not hear it. Animals never attack each other or zombies.
- Whoever clicks on something in the bag while a box is open moves it. The number keys still use it.
- What killed somebody is guessed from what is near and what they suffered from.
- Glass, smoke and rain behind the character are missing in the blur.
- The blur is only behind the character. Ahead, rooms behind a wall are seen, but not the zombies in them. In a car there is no blur.
- A zombie in a bear trap stands in open jaws. Only for people they shut.
- Snow lies on the ground, roofs and trees, but not on tents, palisades, stones and furniture outside.
- What the guide book knows belongs to the computer, not to a saved game. In co-op only the host's place in the scenario is saved.
- The survival book is written by hand in `SurvivalBook.cs`. Whoever changes a rule or a number has to change it there too.

## Next tasks

1. Run **Project Z > Rebuild Town**, which also does what Set Up Prototype does, because of the new buildings and hills, and
   playtest the hills, the new streets, the cars and both modes, alone and with two computers. New builds, because the LAN
   version is 45. Every start of the town writes two times to the console: how long the town and the ways of the zombies
   took. Look at these and at the frame rate. Start from the Menu scene, or there is no story.
2. Set Up Prototype sets the version to 1.0.0. Then Build Both, `python3 tools/release/package.py`, and a test of the
   packages on both computers, alone and together.
