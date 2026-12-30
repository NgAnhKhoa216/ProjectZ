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

The scenes and zombies behind the menu (`Assets/_Project/Textures/Menu`) are our own town and models. The shots in
`Audio/Gun*` are mixed by `tools/audio/mix_shots.py` from The Free Firearm Sound Library above and sounds of our own.
The reloads in `Audio/Load*` are put together by `tools/audio/mix_reloads.py` from the reload sounds and RPG Audio above.

`Audio/MyGuns` is not in git. It is for sounds that may be in the game but not shared as files, for example from
ElevenLabs (https://elevenlabs.io/creative-terms, Exhibit 4). On its free plan a game with them must name elevenlabs.io
and may not be sold.

The other sounds are our own, made by `tools/audio/generate_sounds.py`.
