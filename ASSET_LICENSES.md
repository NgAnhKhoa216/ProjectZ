# Asset Licences

Everything in the game that was not made for it. Check the licence and add a row before importing anything.

The font of the menus is Barlow, in `Assets/_Project/Fonts`: Barlow Medium and Barlow Condensed SemiBold, by The Barlow
Project Authors, SIL Open Font License 1.1, https://github.com/jpt/barlow, taken on 2026-12-30 from the npm packages
`@expo-google-fonts/barlow` and `@expo-google-fonts/barlow-condensed`. The licence allows to sell the game, and has to come
with the font: `OFL.txt` lies next to it and in each package.

All folders of the table are in `Assets/_Project/Audio`. `tools/audio/fetch_recordings.py` fills them. All checked on 2026-12-27.

| Asset | Folders | Author | Licence | Source |
|---|---|---|---|---|
| Zombies Sound Pack | Zombies | artisticdude | CC0 1.0 | https://opengameart.org/content/zombies-sound-pack |
| grunts of male death and pain | Hurt, Death | thebardofblasphemy | CC0 1.0 | https://opengameart.org/content/grunts-male-death-and-pain |
| 7 Eating Crunches | Eat | starninjas | CC0 1.0 | https://opengameart.org/content/7-eating-crunches |
| Liquid Bottle Drink Set | Drink, Bottle | qubodup | CC0 1.0 | https://opengameart.org/content/liquid-bottle-drink-set |
| Shotgun Reload Sound effects | ReloadShotgun, RackShotgun | zer0sol | CC0 1.0 | https://opengameart.org/content/shotgun-reload-sound-effects |
| Handgun Reload Sound Effect | ReloadPistol | zer0sol | CC0 1.0 | https://opengameart.org/content/handgun-reload-sound-effect |
| Gun Reload Sound Effects | Ammo, Magazine | bmaczero | CC0 1.0 | https://opengameart.org/content/gun-reload-sound-effects |
| Fast Hammer SFX | Craft | themightyglider | CC0 1.0 | https://opengameart.org/content/fast-hammer-sfx |
| Dog Snarl Grunt Grumble | Wolf | qubodup | CC0 1.0 | https://opengameart.org/content/dog-snarl-grunt-grumble |
| Bear Growls, from the U.S. Fish & Wildlife Service | Bear | antumdeluge | CC0 1.0 | https://opengameart.org/content/bear-growls |
| The Free Firearm Sound Library | ShotPistol, ShotSmg, ShotShotgun, ShotRifle, ShotAssault | Ben Jaszczak, Brian Nelson, Kevin Heras, Matthew Nanney | CC0 1.0 | https://opengameart.org/content/the-free-firearm-sound-library |
| Horror scream1 | Scream | vinrax | CC0 1.0 | https://opengameart.org/content/horror-scream1 |
| Door Open, Door Close Set | DoorOpen, DoorClose | qubodup | CC0 1.0 | https://opengameart.org/content/door-open-door-close-set |
| Glass Break | GlassSmash | Till Behrend | CC0 1.0 | https://opengameart.org/content/glass-break |
| Swishes Sound Pack | Swish | artisticdude | CC0 1.0 | https://opengameart.org/content/swishes-sound-pack |
| 20 Sword Sound Effects | Blade | starninjas | CC0 1.0 | https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes |
| Impact Sounds | Footsteps, Punch, Can, Wood, Metal | Kenney | CC0 1.0 | https://kenney.nl/assets/impact-sounds |
| RPG Audio | Cloth, Bandage, Gun | Kenney | CC0 1.0 | https://kenney.nl/assets/rpg-audio |

CC0 allows commercial use and needs no credit.

The pain grunts were first published under the GPL. The author changed the page to CC0 in 2023 and wrote there that
anyone may use them, also to earn money.

The textures in `Assets/_Project/Textures` are our own, made by `tools/art/generate_textures.py`. The font on the signs
is the one inside Pillow, Aileron, which is CC0.

The pictures of the items are our own, made by `tools/art/generate_items.py`. The icon is our own, a picture of the zombie
model.

The scenes and zombies behind the menu and the pictures of the arrival (`Assets/_Project/Textures/Menu`) are our own town and
models. So are the pictures in the survival book (`Assets/_Project/Textures/Book`). Its paper, the arrows of the map and the bear
trap are drawn by `tools/art/generate_book.py`. The wind and the sounds of the menu (`Wind.wav`, `UiHover.wav`, `UiClick.wav`), the pouring fuel,
the boar and the snake (`Pour.wav`, `Grunt*.wav`, `Hiss*.wav`) are our own, made by `tools/audio/generate_sounds.py`. So are the sounds of
thrown things (`Explosion.wav`, `BottleFire.wav`, `GasLeak.wav`, `Clank.wav`, `Throw.wav`) and of the opening scenes (`Gull.wav`, `Ringing.wav`, `Drag.wav`).
The pictures of the roles (`Assets/_Project/Textures/Roles`) are drawn by `tools/art/generate_roles.py`, and the
dashboards (`Assets/_Project/Textures/Dashboard`) by `tools/art/generate_dashboards.py`.

The three opening films (`Assets/_Project/Video`) are our own: scenes, models, camera and sound. They contain no picture and no
sound of any other film.

The guns and the chainsaw (`Audio/Gun*`, `Audio/Load*`, `Audio/ChainsawIdle` and `Audio/ChainsawRun`) are put together by
`tools/audio/mix_reloads.py` from pieces of these recordings, which are in `tools/audio/parts`:

| Recording | Author | Licence | Page |
|---|---|---|---|
| Pistol shot, 9mm_gunshot | mnslugger20 | CC0 1.0 | https://freesound.org/people/mnslugger20/sounds/244138 |
| SMG shot, Shot Beretta M12 9mm | BigSoundBank | CC0 1.0 | https://bigsoundbank.com/shot-beretta-m12-9-mm-s0437.html |
| Assault rifle shot, AR15 - Single Shot | GeneralSigma | CC0 1.0 | https://freesound.org/people/GeneralSigma/sounds/515322 |
| Shotgun shot, Mossberg 500A - 1 shot | AnthonyChan0 | CC0 1.0 | https://freesound.org/people/AnthonyChan0/sounds/159709 |
| Shotgun shot, Rifle: Shot #2 | BigSoundBank | CC0 1.0 | https://bigsoundbank.com/s2854.html |
| Shotgun shot, Powerful Shot 02 | Clueless79 | CC0 1.0 | https://freesound.org/people/Clueless79/sounds/558194 |
| Hunting rifle shot, Shot of Winchester Magnum XTR | BigSoundBank | CC0 1.0 | https://bigsoundbank.com/s0397.html |
| Sniper rifle shot, Sniper Rifle | SuperPhat | CC0 1.0 | https://freesound.org/people/SuperPhat/sounds/514228 |
| Pistol and SMG slide, Pistol cocking #2 and #3 | BigSoundBank | CC0 1.0 | https://bigsoundbank.com/s1985.html and s1986.html |
| Pistol magazine, Gun loading #2 and #4 | BigSoundBank | CC0 1.0 | https://bigsoundbank.com/s1989.html and s1991.html |
| SMG magazine out, SMG magazine out | RoozyDB | CC0 1.0 | https://freesound.org/people/RoozyDB/sounds/478002 |
| SMG magazine in, mag slide in | nettimato | CC0 1.0 | https://freesound.org/people/nettimato/sounds/372887 |
| Assault rifle reload, AR15 M4 Gun Hardware Magazine Movement Sounds | jackthemurray | CC0 1.0 | https://freesound.org/people/jackthemurray/sounds/393732 |
| Shotgun pump, SXP_SHOTGUN_RACK_01 | dasBUTCHER84 | CC0 1.0 | https://freesound.org/people/dasBUTCHER84/sounds/449614 |
| Shotgun shells, Pump Action Shotgun Reload | AugustSandberg | CC0 1.0 | https://freesound.org/people/AugustSandberg/sounds/508746 |
| Rifle cartridges, Bolt Action Rifle Reload | AugustSandberg | CC0 1.0 | https://freesound.org/people/AugustSandberg/sounds/508747 |
| Rifle bolt, Bolt Sliding Back (5) and Forward (4) | FilmmakersManual | CC0 1.0 | https://freesound.org/people/FilmmakersManual/sounds/522252 and 522248 |
| Chainsaw idling, chainsaw idle close rattle2 | kyles | CC0 1.0 | https://freesound.org/people/kyles/sounds/453241 |
| Chainsaw cutting, Chainsaw (Starting) | BigSoundBank | CC0 1.0 | https://bigsoundbank.com/s0982.html |

`Audio/MyGuns` is not in git. It is for sounds that may be in the game but not shared as files, for example from
ElevenLabs (https://elevenlabs.io/creative-terms, Exhibit 4). On its free plan a game with them must name elevenlabs.io
and may not be sold.

The other sounds are our own, made by `tools/audio/generate_sounds.py`.
