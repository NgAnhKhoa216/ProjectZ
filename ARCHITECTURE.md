# Architecture

Unity 6.3 LTS, URP, Input System. The repository root is the Unity project root.

## Assemblies

| Assembly | Responsibility | Depends on |
|---|---|---|
| `ProjectZ.Core` | Rules without Unity: health, stamina, needs, inventory and crafting trades, gun and melee timing, experience, day clock, zombie decisions | nothing (`noEngineReferences`) |
| `ProjectZ.Gameplay` | Scene components and ScriptableObject configs | Core, Input System |
| `ProjectZ.Network` | LAN room, lobby and co-op game | Core, Gameplay, Netcode |
| `ProjectZ.UI` | HUD, menu and lobby. Reads gameplay; gameplay never references it | Core, Gameplay, Network |
| `ProjectZ.Editor` | Prototype setup and builds | all of the above, URP |
| `ProjectZ.Tests.EditMode` | NUnit tests of Core | Core |

## Data flow

`LocalPlayerInput` reads devices and makes a `PlayerIntent`. `PlayerCharacter.Simulate` applies it to movement,
aim and the gun. A shot calls `IDamageable.TakeDamage`. `ZombieController` senses the world, `ZombieBrain`
decides, and the controller moves and attacks. `GameSession` owns the player list, the clock, kills and game over.

Noise: players raise `NoiseMade` for shots and sprinting, and a screamer raises `Screamed`. `ZombieSpawner` passes
each one to the living zombies in range. A noise makes a zombie search a place; only sight or a hit makes it chase.

The town is plain data in `Core/Town`. `TownLand` is a map of letters with the shape of the land, `TownLayout` has the
buildings, `TownOutskirts` those outside of the old town, `TownBuildings` all floor plans and the two districts in the far north and south, and `TownRooms` divides and furnishes them by rules. The same plan
comes out on every computer. `TownView` builds it when the scene starts, before anything looks for it, so the scene
file only holds the materials, loot tables, doors and spawn points. `TownLayoutTests` proves that every loot box and
spawn point can be reached. To change the map, edit the plan. **Project Z > Rebuild Town** is needed when doors, spawn
points or animals move. Positions in messages are centimetres in 16 bits, so nothing may be further than 327 m from the middle.

`TownPlans` turns a floor plan into a building. A plan is a few rows of letters, one letter for 2 x 2 m: equal letters are
one room, a dot is a hall. It can be turned to any side and mirrored. Inner walls, ways between the rooms, windows, cell bars,
loot and zombies follow from it, so a new building is one plan and one line that says where it stands. Large things are
drawn by `PlantModel`. Ladders are `Climb` in the plan, `Ladder` in the scene and `LadderPath` for the movement.
A world snapshot carries only a quarter of the bits for boxes, windows and trees, in turns (`GameMessages.PartOf`), and
positions have steps of 2 cm, which reach 655 m. Raise `SaveData.CurrentTownPlan` when buildings change.

`GameAudio` plays every sound by watching players and zombies, never by being called. A guest's copies raise the same
events: most from snapshots, and shots, swings, used items and crafting from `ActionMessage`. Items, recipes and
weapons carry their own sounds, and the `SoundBank` holds the rest. `GameHud` only reads the game too.

Animals are the same component with another `CreatureKind`: a predator attacks who comes near, prey runs away, and an
infected animal is a zombie in an animal's body. Each lives at an `AnimalHome` that refills when no player is near.
Their numbers in network messages start at 128. `IInteractable` is what the interact key works on: loot boxes and meat.

The screens are built in code. `UiStyle` has the colours and building blocks, and `UI/RuntimeTheme.tss` the fonts and what
changes under the mouse. `GameHud` shows what is visible while playing, and `ScreenFrame` puts tabs and keys around the
open screen. Never create an element in a field of a
`MonoBehaviour`: Unity runs that while it loads the scene. Lists keep their rows and only change their content, because a row that is made again misses its click.

Look: `TownModel` turns the plan of the town into low-poly shapes, and `TownLooks` gives each surface a muted colour and a
nearly grey texture. Both are plain data without Unity types, so the town can be drawn and tested without the editor.
What is solid comes only from the plan. `WallCutaway` hides the walls between the camera and the player. The camera is orthographic, so nothing gets smaller with distance.

Figures: `BodyModel` is the shape of a person, animal or weapon, `BodyMotion` in Core calculates the turn of every joint,
and `Figure` applies it. A figure measures its own movement, so it needs no extra network messages and feet do not slide.
`BodyMotion.PutHand` bends the arm to a given place, so hands meet the weapon in every pose. All outfits share one palette texture with a row for each.

Loot and furniture: `FurnitureModel` holds their shapes, `TownLayout.AddFurniture` says where furniture stands. A
`LootContainer` switches between a closed and an opened shape. `Blood` watches damage like `GameAudio` does, so it needs
no network message.

Wounds: `Wounds` in Core holds one `Wound` for each part of the body, with all rules and no Unity types. The numbers are in
`PlayerConfig`. Only the host lets time pass in it, and a guest gets the result with the owner state. `BodyShape` is the
body of the health screen, for drawing and for clicks.

Knocked down: `Health.Rescue` is asked before anybody dies, and `Knockdown` in Core counts the time. A player on the ground
is alive for everything else, with a last gun in front of the owned weapons. A `PlayerCharacter` is also an
`IInteractable`, which is how a friend helps. `PlayerCondition` is all that teammates know about each other's wounds.

Safe house: `RestManager` lets the clock, needs and wounds run faster while everybody sleeps, but not zombies. A sleeper's
character stays upright, and only the figure lies down. `Storage` keeps its items on the host, and `OwnerState.Box` shows
them to the player who has it open.

Weather: `Weather` in Core belongs to the session. The host picks the kind, and guests get the kind and the number of
lightnings, and blend rain, clouds and fog themselves. It also gives the factors for how far zombies hear and see.
`BodyHeat` in Core turns temperature, rain, roofs and fire into wetness, body temperature and illness. `WeatherView`
draws rain and fog around the local player. A `Campfire` has no fuel of its own: its fuel is the health of the structure.

A new game: `GameSaver` picks one of `TownLayout.Arrivals`, gives everybody the `Kit` of the arrival and of the role
(`PlayerConfig`), and calls `PlayerCharacter.Suffer`. `LocalPlayerInput` counts through film and scene. `ArrivalScene` in Core
is the whole choreography as a function of time, `ArrivalStage` adds bird, blast and camera, and `PlayerFigure` moves only the
body: the character itself stands at its place all the time, so the network knows nothing of it.

`Skills` and `RoleTraits` in Core only hold factors. `PlayerCharacter.ApplyTraits` puts them into health, stamina and weapons.
Free points are calculated from the level, never stored. `PlayerWeapons.Owned` is the bare hands and then up to two slots.

`Hazards` owns everything thrown, burning or poisonous. The host finds the landing place once (`Hazards.Aim`) and sends one
`Throw` action with hand and place. Every computer computes the same flight from it (`Throwing` in Core) and shows the same
fire, so nothing else is sent. Only the host lets it hurt. Whether somebody burns is one bit of the zombie or player state.
Permanent fires come from `TownLayout.Fires`. The opening films are `Video/Arrival*.webm` (VP8, which Unity plays on Linux
and Windows), played by `ArrivalFilm`, which silences the game meanwhile.

Snow: `Weather.SnowCover` grows while it snows and melts afterwards. The host sends it, and `WalkFactor` and `RoadState` make
it slow. `TownView` lays a white copy of the ground, roofs and trees a little above them and grows it with the cover.

Difficulty: `DifficultyRules` in Core has the factors for zombies, hordes and needs, and `GameSession.Rules` the ones of this
game. Nobody else asks which difficulty it is. It is part of the saved game and of `WorldSnapshot`.

Arrival: `TownLandmarks` in Core places the wrecks and the bunker, each with four places to wake up. `GameSaver` picks one for a
new game, and `GameSession.Arrival` is set for its first 40 seconds, so that guests hear of it as well. Every computer tells the
story by itself (`LocalPlayerInput.ArrivalLeft`, `ArrivalView`), and nobody is hurt before the first step.

First hours: `Scenario` in Core holds the steps of every arrival, and each step waits for one `Deed`. `Tutor` looks four
times a second whether the player at this computer has done it, and `LessonView` shows the step as a card, and an arrow over `GameSession.ScenarioGoal`. Only the way of the host's
player is saved. The same `Tutor` tells `Knowledge` what was fought, found and seen. That belongs to the computer
(PlayerPrefs), and `SurvivalBook` asks it before it writes an entry.

Boxes: `IContainer` is anything with an `Inventory` that a player can open: `Storage`, `LootContainer` and `Carcass`. Searching
opens it, and nothing is taken by itself. The host sends its slots as `OwnerState.Box`, and guests answer with slots to take or to
store. `SurvivorScreen` shows it below the bag and turns drags into these requests.

Work on cars: `PlayerCharacter.Work` says what somebody does, with its flag in `PlayerCondition` for teammates. The character faces
the car meanwhile, on the host and in the prediction.

Animals: everything from `SpawnConfig.FirstAnimalType` on is one, also when it is infected. They lose no limbs. `ZombieConfig` has
`ChargeRange` for a boar, `IsVenomous` for a snake and `IsAmbusher` for the lurker, which asks `PlayerCharacter.Watches` and hides as long as `Core/Ambush` allows.

Wrecks: `WreckModel` builds the plane from rings of plates with holes, and the ship from cuts through its hull.

Furniture to search: `TownLayout.Searches` names blocks and what they hold. The last values of `Place` are such kinds of
contents and no buildings. `TownView` puts a `LootContainer` on the furniture itself, with an open door or drawer as its empty
look. `TownLayout.WallThings` hang on a wall block and are its children, so they hide with it. `Furnish` only keeps a piece of
furniture when everybody can still walk to every door and to the front of every piece.

Light: `DayNightLighting` makes its own ambient probe, stronger from above. `RenderSettings.ambientLight` still has the plain
colour, and others read it there.

Turning: `Turning` in Core turns a character towards the pointer, but not when the pointer is almost on the character.

Cars: `CarMotion` in Core has speed, fuel and health, and `Vehicle` moves the car and finds out what it hits. The host
drives with the keys of whoever sits in front. For players in a car `PlayerIntent.Move` means steering and power, and
`Crouch` the handbrake. `CarSnapshot` also says who sits where, and the car carries its riders on every computer. Zombies
measure the distance to the outside of a car, and it absorbs their damage until its engine is broken.

Town size: the zombies of a building only exist while a player is within 55 m, and wait again when everybody is far away.
Grass and bushes are cut into 16 parts, and all trees share 8 shapes.

Modes: `Story` in Core is the state of the radio rescue, and `StoryManager` in the scene shows it. Its stage is None in
Endless Survival, which hides everything of it. The menu tells `GameSaver` the mode, which begins a story or loads one. The
parts of the radio are hidden in random `LootContainer`s, which only the host and the saved game know. The
flight of the helicopter only depends on the seconds that are left. `GameSession.IsOver` is also true after a rescue.

Saves: `GameSaver` runs before everything else in the Town scene and gives the loaded `SaveData` to the player, loot
boxes, structures and drops before their own `Start`. `SaveFile` writes to a second file first, and keeps a backup. The
files are `save.json` and, for a co-op host, `coop.json` (`story.json` and `coop-story.json` in Story mode) in Unity's folder for persistent data. Guests save nothing: the
host restores their characters by name before the first message goes out. Items and weapons are catalog numbers, so only add to the end
of the catalog and of the structure types.

Windows: `WindowPane` breaks for good on any hit. Its solid glass is on the layer of the characters, so shots hit it and
zombies look through. The host sends one bit per window. Climbing through is a movement, which guests predict.

Falling: `VerticalMotion.Moved` returns how far somebody fell, and only the host turns that into damage.

Searching: `IInteractable.Seconds` says how long the interact key takes. The host counts it in `PlayerCharacter`, and guests
get the progress with their own state.

Dropped items: `DroppedItems` keeps up to 100 stacks on the ground, and the host sends the list to the guests.

Floors: `TownLayout` gives every block a height. An upper floor is made of pieces around the hole for its stairs, and
`BuildingRoof` hides each floor above the viewer with everything on it. The tests walk every storey.

Doors: a `Door` is a structure, so zombies break it, players repair it, and guests get it like any other. The town's
doors are placed by `StructureManager` when the game starts, and count towards its limit of 128.

Bags: a player starts with pockets. Crafting an item with `BagSlots` makes the inventory grow at once, and only the next
larger bag can be crafted. A guest's inventory grows to the number of slots that the host reports.

Map: `MapPainter` paints it from the boxes of the open scene when the game starts, so it always fits the town.

Pause: `GameSession.SetPaused` stops the time only for a player who is alone.

Height: `VerticalMotion` holds the jump and the fall, and `Ledge` finds what can be climbed. Buildings with a `Flight` of
stairs in `TownLayout` have a solid roof that is part of the NavMesh. Other roofs are not solid. Shots travel level and
only leave that plane for a target on another level. `Reach` says how far someone standing higher is for an attacker.
Guests predict jumps and climbs, and take over the host's height only when a difference lasts.

Hills: the plan of the town is flat, and every height in it counts from the ground below. `TownLayout.GroundAt` knows how high
that is, from a grid of 2.5 m that `TownGround` shapes: level below buildings, gentle in between. `TownView` adds it when it
places something, and everybody else asks `TownView.GroundAt`, which is 0 in the small arena. `Draping` lays streets and grass
over it, cut along the same triangles that the `MeshCollider` has, so that nothing flickers. Whatever is saved or sent with only
x and z gets its height from there, and a zombie is sent with its height above the ground.

Sight: `ViewCone` says how much is seen in a direction, and `Sight` blurs the other part with one flat mesh in front of the
camera and answers for `ZombieView` whether a zombie is drawn. It is only for the eyes of the local player and changes no rule.
`TrapJaws` and the pose `Free` follow `PlayerWork.Freeing`, which the host sets in `PlayerCharacter.StepIntoTrap`.

Echoes: `GameAudio` adds a tail to every shot: room, hall, street or field, from the roof above and the walls around.

Building: `BuildMode` turns the cursor into a `BuildOrder`, which travels in the `PlayerIntent`. `StructureManager` checks
and carries it out on the host. The walkable area knows nothing of structures on purpose: zombies keep the shortest way
and have to break through, instead of walking to the nearest spot behind a solid wall. A new piece needs a
`StructureConfig`, a prefab, and a place in the manager's list.

Danger follows the highest player level: `SpawnConfig` turns it into how many zombies come, which types, and how large
the hordes are. Changed numbers reach existing assets once through `Rebalance` in the setup menu, guarded by a version.

A zombie type is a `ZombieConfig` plus a prefab, listed in `SpawnConfig` with a weight and a first level. A new type
that only differs in numbers and looks needs no code.

`PlayerWeapons` owns a player's weapons and does all hits. Weapons do not sit in the inventory: using a weapon item
equips it, or repairs the one already owned.

Items are `ItemConfig` assets, and an inventory slot refers to one directly. `ContentCatalog` gives each a number.

All tuning lives in assets under `Assets/_Project/Configs/`.

Vehicles are built by `VehicleModel` and guns by `BodyModel.Weapon` from `MeshShape.AddProfile`, which cuts an outline
seen from the side and gives it a width. `DashboardView` turns needles over a picture; the places of its dials are also in
`tools/art/generate_dashboards.py`. `Vehicle.RunOver` tells the zombie how fast it is thrown (`ZombieController.Ram`), and
`Ragdoll` lets go of its bones when it dies. Guests work the speed out from the car next to it, so no message changed.

## Networking

Netcode for GameObjects 2.14 over Unity Transport, with the host authoritative.

`ProjectZ.Core.Lan` is plain C#. `RoomBeacon` lets the host answer UDP searches for its code, `RoomSearch` asks every
network adapter, and `LanMessages` reads and writes all messages. It never throws on bad bytes and refuses other
versions: raise `LanProtocol.Version` whenever a message changes. Discovery only finds an address.

`RoomSession` in `ProjectZ.Network` owns the Netcode session: approval (version, 4 players), the lobby, and leaving. The
host keeps the lobby and sends all of it on every change. A client can only ask to change its own ready state.
Gameplay does not reference this assembly.

`NetworkGame` runs a co-op game. Every computer loads the town itself. The scene's player is the local one, and
teammates are copies of it.

- **Host:** simulates everything. Guests' inputs go through the same `PlayerCharacter.Simulate` as its own. It sends a
  `WorldSnapshot` 20 times a second, unreliable and within one packet, and each guest's own bag, weapons and needs as
  `OwnerState` 10 times a second.
- **Guest:** sends its input 30 times a second. `InputBuffer` makes sure that a quick tap is neither lost nor counted
  twice. It moves its own character at once, and `PredictionHistory` compares that with the host's answer for the same
  input. Zombies, loot and teammates only show what the host reports, through the `Mirror` methods.
- Items and weapons travel as their place in `ContentCatalog`. Only add at its end.
- Players cannot hurt each other. Nobody can join a running game.

These are our own messages over Netcode, not network objects. That keeps the format and the prediction testable without
Unity, at the cost of writing the smoothing ourselves. Zombies and animals travel in `CrowdSnapshot`s of up to
`GameMessages.ZombiesPerPacket` each, so a large horde takes several packets.

`ArenaNavMesh` adds a link through every window with a floor on both sides, in an area of its own. `ZombieController`
allows itself that area only while it is after something. `VehicleSpec` holds what each kind of vehicle is like, and
`RoadState` what the weather does to it, so `CarMotion` stays free of Unity. `ZombieLimbs` decides on the host what a zombie loses, and
`Gib` and `LooseProp` are loose pieces that every computer lets fly by itself. `ChopTree` works the same way, but which
trees are down is also a part of `WorldSnapshot` and of saved games.

The scene stores only one bit for each square metre where something may grow. `GrassField` works out the plants from
that and draws those near the camera with instancing, so grass costs no space in the scene file.

## Save data (planned, Phase 7)

Versioned, with player progress separate from world state, stored under `Application.persistentDataPath`.

## Decisions

| Decision | Why | Cost |
|---|---|---|
| Lobby uses named messages, not network objects | Few messages, and the reading code is testable without Unity | Sends the whole lobby each time |
| Core has no Unity references | Rules can be tested without the editor | A thin component wraps each rule class |
| NavMesh is built when the scene loads | Barricades can rebuild it later; no extra package | Small load cost |
| Scene and prefab come from an editor menu | They could not be authored without the editor | Delete an asset to regenerate it |
| Characters use the built-in Ignore Raycast layer | Zombies do not block each other's sight | Replace with own layers when more are needed |
| Sounds come from `tools/audio/generate_sounds.py` | Original, so no licence to check | Poor for voices and footsteps. **Project Z > Use Recorded Sounds** uses CC0 recordings for those, listed in `ASSET_LICENSES.md` |
| No Audio Mixer yet | Unity has no public way to create one from a script | Volumes sit in the `SoundBank` until Phase 7 adds audio options |

## Risks

- **Windows and Linux co-op** needs separate physical machines to prove. A build on one OS proves nothing about the other.
- **LAN discovery** can fail on firewalls, VPN adapters and Wi-Fi client isolation. Manual IP is therefore required, not optional.
- **Zombie count** costs NavMesh, sight checks and network traffic together. Profile at the end of Phase 3 and again in Phase 4.
- **Asset licences** must be checked and recorded per asset before anything is imported.

## Looks of buildings, the map and balance

- `TownStyles` chooses how a building looks from its place alone, so host and guests get the same town. `RoofStyle` and `WallStyle` pack that into `Block.Turn`. `RoofModel` and `WallModel` draw it.
- `Explored` holds the squares of 10 m that the player at this computer has seen. `MapFog` paints the rest as blank paper. It is never sent.
- `Balance` decides whether a blow makes a player stumble or fall. The host runs it, and guests are told `Footing` and the time that is left.
- `TownShapes` is the only place that makes the plan and the land for the game. It runs in the background from the menu on. `SceneGate.Load` is the way into every game scene, and lets the interface cover the screen first.
