using System.Collections;
using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Plays all sounds of a game. It only watches what can be seen on this computer, so it works the
    /// same for the host and for guests. This object is also the ear: it follows the local player,
    /// because the camera hangs far above.
    /// </summary>
    [RequireComponent(typeof(AudioListener))]
    public sealed class GameAudio : MonoBehaviour
    {
        private const int VoiceCount = 32;
        private const float EarHeight = 1.6f;
        private const float QuietVolume = 0.35f;
        private const float SecondsBetweenRummages = 0.7f;
        private const float SecondsBetweenHeartbeats = 0.85f;
        private const float SecondsBetweenScreams = 1.1f;
        private const float SecondsBetweenTails = 0.25f;
        private const float SecondsSawing = 0.3f;

        /// <summary>How far the quietest and the loudest gun are heard by zombies.</summary>
        private const float QuietGun = 20f, LoudGun = 75f;
        private const int HordeVoices = 9;
        private const float HordeDistance = 9f;
        private const float EngineRange = 60f;
        private const float HelicopterRange = 190f;

        /// <summary>Smaller losses, such as hunger, hurt all the time and make no sound.</summary>
        private const float AudibleDamage = 1f;

        [SerializeField] private SoundBank bank;
        [SerializeField] private GameSession session;
        [SerializeField] private PlayerCharacter localPlayer;
        [SerializeField] private ZombieSpawner spawner;
        [SerializeField] private StructureManager structures;
        [SerializeField] private Camera viewCamera;

        private readonly AudioSource[] voices = new AudioSource[VoiceCount];
        private readonly List<Walker> walkers = new List<Walker>();
        private int nextVoice;
        private int lastLesson = -1;
        private const float StartlingRange = 3.2f;
        private AudioSource musicCalm;
        private AudioSource musicDanger;
        private AudioSource ambienceDay;
        private AudioSource ambienceNight;
        private AudioSource rain;
        private AudioSource wind;
        private bool hasArrived;
        private readonly Dictionary<PlayerCharacter, ItemConfig> lastUsed = new Dictionary<PlayerCharacter, ItemConfig>();
        private PlayerWork lastWork;
        private AudioSource fire;
        private readonly List<(Vehicle Car, AudioSource Engine)> engines = new List<(Vehicle, AudioSource)>();
        private float muffled;
        private byte lastStrikes;
        private AudioSource rotors;
        private StoryStage lastStage;
        private int lastParts;
        private float danger;
        private float untilGroan;

        // The local player a moment ago, to notice what changed.
        private bool wasReloading;
        private float untilRummage;
        private float untilHeartbeat;
        private float untilScream;
        private WeaponConfig lastWeapon;
        private int lastLevel;
        private readonly Dictionary<ItemConfig, int> lastItems = new Dictionary<ItemConfig, int>();
        private readonly Dictionary<ItemConfig, int> items = new Dictionary<ItemConfig, int>();

        private sealed class Walker
        {
            public PlayerCharacter Character;
            public Vector3 Position;
            public float Walked;
            public int ShotFrame = -1;
            public float NextTail;
            public bool WasVaulting;
            public AudioSource SawIdle;
            public AudioSource SawRun;
            public float SawsUntil;
        }

        private void Awake()
        {
            for (int i = 0; i < voices.Length; i++) voices[i] = CreateSource($"Voice {i}", 1f);
            musicCalm = CreateLoop("Music Calm", bank.musicCalm);
            musicDanger = CreateLoop("Music Danger", bank.musicDanger);
            ambienceDay = CreateLoop("Ambience Day", bank.ambienceDay);
            ambienceNight = CreateLoop("Ambience Night", bank.ambienceNight);
            rain = CreateLoop("Rain", bank.rain);
            wind = CreateLoop("Wind", bank.wind);
            fire = CreateLoop("Fire", bank.fire);
            rotors = CreateLoop("Helicopter", bank.helicopter);
            rotors.spatialBlend = 0.7f;
            rotors.maxDistance = HelicopterRange;

            // Before the spawner's Start, which creates the first zombies.
            spawner.ZombieCreated += OnZombieCreated;
        }

        // Teammates have been added by now.
        private void Start()
        {
            foreach (PlayerCharacter player in session.Players) Watch(player);
            Hazards hazards = Hazards.Current;
            if (hazards != null)
            {
                hazards.Exploded += place =>
                {
                    Play(bank.explosion, place);
                    if (BuildingRoof.AreaAround(place) <= 0f) Play(bank.tailFar, place, null, 1f, 0.7f);
                };
                hazards.Broke += (place, kind) => Play(kind == ThrowKind.Grenade ? bank.grenadeLands : kind == ThrowKind.Gas ? bank.gas : bank.bottle, place);
            }

            session.HordeComing += direction => StartCoroutine(PlayHorde(direction));
            structures.Worked += position => Play(bank.structureWork, position);
            structures.Hit += position => Play(bank.structureHit, position);
            structures.DoorMoved += door => Play(door.IsOpen ? bank.doorOpen : bank.doorClose,
                door.transform.position, null, door.IsQuiet ? QuietVolume : 1f);
            foreach (WindowPane window in WindowPane.All)
            {
                window.Smashed += place => Play(bank.glass.Or(bank.structureBreak), place);
                window.Beaten += place => Play(bank.structureHit, place, null, 1.35f);
            }

            structures.Broke += position => Play(bank.structureBreak, position);
            LooseProp.Knocked += OnKnocked;
            ChopTree.Chopped += OnChopped;
            lastLevel = localPlayer.Experience.Level;
            lastWeapon = localPlayer.Weapons.Current.Config;
            CountItems(lastItems);
            lastStrikes = session.Weather.Strikes;
            if (session.Story != null)
            {
                lastStage = session.Story.Progress.Stage;
                lastParts = session.Story.Progress.FoundCount;
            }

            foreach (Vehicle car in Vehicle.All)
            {
                AudioSource engine = CreateLoop("Engine", bank.engine);
                engine.spatialBlend = 1f;
                engine.maxDistance = EngineRange;
                engines.Add((car, engine));
                car.Crashed += (place, kind) => Play((kind == CrashKind.Wood ? bank.crashWood : kind == CrashKind.Stone ? bank.crashStone : bank.crash).Or(bank.crash), place);
                car.Beaten += place => Play(bank.structureHit, place);
                car.GlassBroke += place => Play(bank.glass.Or(bank.structureBreak), place);
                car.DoorUsed += () => Play(bank.doorClose, car.transform.position);
            }
        }

        private void OnDestroy()
        {
            LooseProp.Knocked -= OnKnocked;
            ChopTree.Chopped -= OnChopped;
        }

        private void OnChopped(ChopTree tree, Vector3 way, bool falls)
        {
            Play(bank.chop, tree.Foot + Vector3.up);
            // It cracks, comes down and lands, all in one sound.
            if (falls) Play(bank.treeFall, tree.Foot + way * 2f);
        }

        private void OnKnocked(LooseProp prop, Vector3 velocity) => 
            Play((prop.name == "Bin" ? bank.knockBin : prop.name == "Grave" ? bank.crashStone : bank.knockPole).Or(bank.crash), prop.transform.position);

        private AudioSource CreateSource(string sourceName, float spatialBlend)
        {
            var source = new GameObject(sourceName).AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatialBlend;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 2f;
            source.dopplerLevel = 0f;
            return source;
        }

        private AudioSource CreateLoop(string sourceName, AudioClip clip)
        {
            AudioSource source = CreateSource(sourceName, 0f);
            source.clip = clip;
            source.loop = true;
            source.volume = 0f;
            source.Play();
            return source;
        }

        private void Play(SoundSet set, Vector3 position, AudioClip clip = null, float volumeFactor = 1f, float pitch = 1f, float rangeFactor = 1f)
        {
            clip = clip == null ? set.Pick() : clip;
            float range = set.range * rangeFactor;
            if (clip == null || (position - transform.position).sqrMagnitude > range * range) return;

            // The oldest voice is reused, even when it is still playing.
            AudioSource voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            voice.transform.position = position;
            voice.clip = clip;
            voice.volume = set.volume * volumeFactor * GameSettings.Effects;
            voice.maxDistance = range;
            voice.pitch = pitch * (1f + Random.Range(-set.pitchVariation, set.pitchVariation));
            voice.Play();
        }

        private void Watch(PlayerCharacter player)
        {
            var walker = new Walker { Character = player, Position = player.transform.position };
            walkers.Add(walker);
            player.Weapons.Fired += (from, to) =>
            {
                // A shotgun fires many pellets in one frame, but makes one sound.
                if (walker.ShotFrame == Time.frameCount) return;
                walker.ShotFrame = Time.frameCount;
                PlayAttack(player);
                PlayTail(walker);
            };
            player.Weapons.Swung += move =>
            {
                if (move == MeleeMove.Shove) Play(bank.throwing, player.transform.position);
                else if (move == MeleeMove.Block) Play(bank.structureHit, player.transform.position);
                else if (player.Weapons.Current.Config.IsMotor) walker.SawsUntil = Time.time + SecondsSawing;
                else if (move == MeleeMove.Strong) StartCoroutine(PlayStrong(player));
                else PlayAttack(player);
            };
            player.Health.Damaged += amount =>
            {
                if (amount >= AudibleDamage) Play(bank.playerHurt, player.transform.position);
            };
            // What is eaten or drunk is heard from the beginning, see below.
            player.ItemUsed += item =>
            {
                if (!item.IsConsumed) Play(item.UseSound.Or(bank.use), player.transform.position);
            };
            player.Thrown += (item, from, to) => Play(bank.throwing, player.transform.position);
            player.Coughed += () => Play(bank.cough, player.transform.position);
            player.Crafted += recipe => Play(recipe.CraftSound, player.transform.position);
            player.Health.Died += () => Play(bank.playerDeath, player.transform.position);
        }

        private IEnumerator PlayStrong(PlayerCharacter player)
        {
            yield return new WaitForSeconds(player.Weapons.Current.Config.StrongSeconds * 0.85f);
            // The player can have left in the meantime.
            if (player != null) PlayAttack(player);
        }

        private void PlayAttack(PlayerCharacter player)
        {
            WeaponConfig weapon = player.Weapons.Current.Config;
            if (weapon.AttackSounds.clips.Length > 0) Play(weapon.AttackSounds, player.transform.position);
            else if (weapon.AttackSound != null) Play(bank.weapon, player.transform.position, weapon.AttackSound);
        }

        /// <summary>The echo of a shot, which depends on where it was fired.</summary>
        private void PlayTail(Walker walker)
        {
            // Fast weapons share echoes, or they would use up all voices.
            if (Time.time < walker.NextTail) return;
            walker.NextTail = Time.time + SecondsBetweenTails;
            Vector3 position = walker.Character.transform.position;
            float area = BuildingRoof.AreaAround(position);
            SoundSet tail = area > bank.hallArea ? bank.tailHall
                : area > 0f ? bank.tailRoom
                : IsBetweenHouses(position) ? bank.tailStreet
                : bank.tailField;
            // A small gun has a short and high echo. A big one is deep, long and heard from far away.
            float power = Mathf.Clamp01((walker.Character.Weapons.Current.Config.NoiseRange - QuietGun) / (LoudGun - QuietGun));
            Play(tail, position, null, Mathf.Lerp(0.6f, 1.4f, power), Mathf.Lerp(1.3f, 0.72f, power), Mathf.Lerp(0.8f, 2f, power));
            if (power > 0.25f && area <= 0f) Play(bank.tailFar, position, null, Mathf.Lerp(0.35f, 1f, power), Mathf.Lerp(1.15f, 0.85f, power));
        }

        /// <summary>Whoever holds a chainsaw is heard all the time, and much louder while it cuts.</summary>
        private void PlaySaw(Walker walker)
        {
            PlayerCharacter player = walker.Character;
            bool isOn = player != null && !player.Health.IsDead && player.Car == null && !player.IsDown && player.Weapons.Current.Config.IsMotor;
            if (walker.SawIdle == null)
            {
                if (!isOn) return;
                walker.SawIdle = CreateLoop("Chainsaw Idle", bank.chainsawIdle);
                walker.SawRun = CreateLoop("Chainsaw", bank.chainsawRun);
                walker.SawIdle.spatialBlend = walker.SawRun.spatialBlend = 1f;
                walker.SawIdle.maxDistance = 22f;
                walker.SawRun.maxDistance = 80f;
            }

            if (player != null) walker.SawIdle.transform.position = walker.SawRun.transform.position = player.transform.position;
            bool isCutting = isOn && Time.time < walker.SawsUntil;
            float step = Time.deltaTime * 6f;
            walker.SawIdle.volume = Mathf.MoveTowards(walker.SawIdle.volume, isOn && !isCutting ? 0.4f * GameSettings.Effects : 0f, step);
            walker.SawRun.volume = Mathf.MoveTowards(walker.SawRun.volume, isCutting ? 0.95f * GameSettings.Effects : 0f, step);
            walker.SawRun.pitch = Mathf.Lerp(walker.SawRun.pitch, isCutting ? 1.08f : 0.7f, Time.deltaTime * 7f);
        }

        /// <summary>Whether house walls stand on at least half of all sides.</summary>
        private static bool IsBetweenHouses(Vector3 position)
        {
            const int directions = 8;
            const float range = 28f;
            // Above cars and fences around fields.
            Vector3 from = position + Vector3.up * 2f;
            int walls = 0;
            for (int i = 0; i < directions; i++)
            {
                Vector3 direction = Quaternion.Euler(0f, i * 360f / directions, 0f) * Vector3.forward;
                if (!Physics.Raycast(from, direction, out RaycastHit hit, range, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore)) continue;
                Vector3 size = hit.collider.bounds.size;
                float width = Mathf.Max(size.x, size.z);
                // Neither a tree nor the fence around the town.
                if (width > 1.5f && width < 60f) walls++;
            }

            return walls >= directions / 2;
        }

        private void OnZombieCreated(ZombieController zombie)
        {
            int hitFrame = -1;
            zombie.Health.Damaged += amount =>
            {
                // Fire hurts a little all the time, and many pellets can hit in one frame.
                if (amount < AudibleDamage || hitFrame == Time.frameCount) return;
                hitFrame = Time.frameCount;
                Play(bank.zombieHit, zombie.transform.position);
            };
            zombie.LostPart += lost =>
            {
                bool isHead = (lost & LostParts.Head) != 0;
                Play(isHead ? bank.zombieBurst : bank.zombieHit, zombie.transform.position, null, isHead ? 0.55f : 1f);
            };
            zombie.Brain.StateChanged += (from, to) =>
            {
                Vector3 position = zombie.transform.position;
                bool wasUnaware = from == ZombieState.Idle || from == ZombieState.Search;
                SoundSet end = zombie.BurstRange > 0f ? bank.zombieBurst : bank.zombieDeath;
                if (to == ZombieState.Dead) PlayVoice(zombie, end);
                else if (to == ZombieState.Windup) PlayVoice(zombie, bank.zombieAttack);
                else if (to == ZombieState.Chase && wasUnaware && zombie.IsScreamer) Play(bank.zombieScream, position);
                // Right behind a door, for example.
                else if (to == ZombieState.Chase && wasUnaware && (position - localPlayer.transform.position).sqrMagnitude < StartlingRange * StartlingRange) PlayVoice(zombie, bank.zombieAttack);
            };
        }

        private void LateUpdate()
        {
            transform.SetPositionAndRotation(localPlayer.transform.position + Vector3.up * EarHeight,
                Quaternion.Euler(0f, viewCamera.transform.eulerAngles.y, 0f));
            PlayFootsteps();
            PlayGroans();
            NoticeLocalChanges();
            MixLoops();
        }

        /// <summary>Many voices from where the horde comes, close enough to be heard at once.</summary>
        private IEnumerator PlayHorde(int direction)
        {
            Vector3 offset = Quaternion.Euler(0f, direction * 45f, 0f) * Vector3.forward * HordeDistance;
            for (int i = 0; i < HordeVoices; i++)
            {
                Vector3 spread = Random.insideUnitSphere * 5f;
                Play(bank.zombieGroan, transform.position + offset + spread, null, 1.6f);
                yield return new WaitForSeconds(Random.Range(0.15f, 0.45f));
            }
        }

        private void PlayFootsteps()
        {
            foreach (Walker walker in walkers)
            {
                // A teammate who left.
                if (walker.Character == null) continue;
                if (walker.Character.Car != null)
                {
                    walker.Position = walker.Character.transform.position;
                    continue;
                }

                if (walker.Character.IsVaulting && !walker.WasVaulting) Play(bank.vault, walker.Position);
                walker.WasVaulting = walker.Character.IsVaulting;

                Vector3 step = walker.Character.transform.position - walker.Position;
                step.y = 0f;
                walker.Position = walker.Character.transform.position;
                // Crouching is silent, and being put somewhere else is not walking.
                if (walker.Character.IsCrouching || step.magnitude > bank.metresPerStep) continue;

                walker.Walked += step.magnitude;
                if (walker.Walked < bank.metresPerStep) continue;
                walker.Walked = 0f;
                Play(bank.footstep, walker.Position, null, walker.Character.IsWalkingSlowly ? QuietVolume : 1f);
            }
        }

        private void PlayGroans()
        {
            untilGroan -= Time.deltaTime;
            if (untilGroan > 0f) return;
            untilGroan = Random.Range(bank.minSecondsBetweenGroans, bank.maxSecondsBetweenGroans);

            // Any living zombie in earshot, each with the same chance.
            ZombieController picked = null;
            int seen = 0;
            foreach (ZombieController zombie in spawner.Spawned)
            {
                float distance = Vector3.Distance(zombie.transform.position, transform.position);
                if (zombie.IsSilent || zombie.Health.IsDead || distance > bank.zombieGroan.range) continue;
                if (Random.Range(0, ++seen) == 0) picked = zombie;
            }

            if (picked != null) PlayVoice(picked, bank.zombieGroan);
        }

        private void PlayVoice(ZombieController creature, SoundSet zombieSound)
        {
            bool hasOwn = creature.Voice.clips.Length > 0;
            if (hasOwn || creature.Kind == CreatureKind.Zombie)
            {
                Play(hasOwn ? creature.Voice : zombieSound, creature.transform.position);
            }
        }

        private void NoticeLocalChanges()
        {
            Vector3 position = localPlayer.transform.position;

            if (!hasArrived && session.Arrival != 0)
            {
                hasArrived = true;
                // A crash, or a heart in the bunker.
                Play(session.Arrival < 3 ? bank.crash : bank.heartbeat, position);
            }

            bool isReloading = localPlayer.Weapons.Current.Gun?.IsReloading ?? false;
            if (isReloading && !wasReloading)
            {
                Play(localPlayer.Weapons.Current.Config.ReloadSound.Or(bank.reload), position);
            }

            wasReloading = isReloading;

            untilRummage -= Time.deltaTime;
            if (localPlayer.Work == PlayerWork.Refueling && lastWork != PlayerWork.Refueling) Play(bank.pour, position);
            lastWork = localPlayer.Work;
            bool isRepairing = localPlayer.Work == PlayerWork.Repairing || localPlayer.Work == PlayerWork.Freeing;
            foreach (PlayerCharacter eater in session.Players)
            {
                lastUsed.TryGetValue(eater, out ItemConfig before);
                ItemConfig now = eater.UsedItem;
                if (now == before) continue;
                lastUsed[eater] = now;
                if (now != null && now.IsConsumed) Play(now.UseSound.Or(bank.use), eater.transform.position);
            }

            bool isConsuming = localPlayer.UsedItem != null && localPlayer.UsedItem.IsConsumed;
            if (localPlayer.IsSearching && !isConsuming && localPlayer.Work != PlayerWork.Refueling && untilRummage <= 0f)
            {
                const float betweenKnocks = 0.45f;
                untilRummage = localPlayer.Work == PlayerWork.Freeing ? 2f * betweenKnocks : isRepairing ? betweenKnocks : SecondsBetweenRummages;
                Play(isRepairing ? bank.structureWork : bank.search, position);
            }

            untilScream -= Time.deltaTime;
            if (localPlayer.IsBurning && untilScream <= 0f)
            {
                untilScream = SecondsBetweenScreams;
                Play(bank.playerHurt, position);
            }

            untilHeartbeat -= Time.deltaTime;
            if (localPlayer.IsNearDeath && untilHeartbeat <= 0f)
            {
                untilHeartbeat = SecondsBetweenHeartbeats;
                Play(bank.heartbeat, position);
            }

            WeaponConfig weapon = localPlayer.Weapons.Current.Config;
            if (weapon != lastWeapon)
            {
                Play(weapon.DrawSound.Or(weapon.Kind == WeaponKind.Gun ? bank.reload : bank.use), position);
            }

            lastWeapon = weapon;

            if (session.Scenario != null && session.Scenario.Index > lastLesson && lastLesson >= 0) Play(bank.pickup, position);
            lastLesson = session.Scenario == null ? -1 : session.Scenario.Index;
            if (localPlayer.Experience.Level > lastLevel) Play(bank.levelUp, position);
            lastLevel = localPlayer.Experience.Level;

            CountItems(items);
            foreach (KeyValuePair<ItemConfig, int> item in items)
            {
                lastItems.TryGetValue(item.Key, out int before);
                if (item.Value > before) Play(item.Key.PickupSound.Or(bank.pickup), position);
            }

            lastItems.Clear();
            foreach (KeyValuePair<ItemConfig, int> item in items) lastItems.Add(item.Key, item.Value);
        }

        private void CountItems(Dictionary<ItemConfig, int> counts)
        {
            counts.Clear();
            foreach (ItemStack<ItemConfig> slot in localPlayer.Inventory.Slots)
            {
                if (slot.IsEmpty) continue;
                counts.TryGetValue(slot.Item, out int count);
                counts[slot.Item] = count + slot.Count;
            }
        }

        private IEnumerator PlayThunder()
        {
            yield return new WaitForSeconds(Weather.ThunderDelay);
            Vector2 aside = Random.insideUnitCircle.normalized * 40f;
            Play(bank.thunder, transform.position + new Vector3(aside.x, 20f, aside.y));
        }

        private void FollowStory(StoryManager story)
        {
            Transform helicopter = story.Helicopter;
            float near = 0f;
            if (helicopter != null)
            {
                rotors.transform.position = helicopter.position;
                near = 1f - Mathf.Clamp01(Vector3.Distance(helicopter.position, transform.position) / HelicopterRange);
            }

            // The part that has no direction also gets quieter with the distance.
            rotors.volume = bank.helicopterVolume * GameSettings.Effects * near * near;

            // The voice on the radio is heard everywhere.
            if (story.Progress.Stage != lastStage && lastStage != StoryStage.None) Play(bank.radio, transform.position);
            if (story.Progress.FoundCount > lastParts) Play(bank.levelUp, transform.position);
            lastStage = story.Progress.Stage;
            lastParts = story.Progress.FoundCount;
        }

        private void MixLoops()
        {
            if (session.Weather.Strikes != lastStrikes) StartCoroutine(PlayThunder());
            lastStrikes = session.Weather.Strikes;
            bool isInside = BuildingRoof.AreaAround(localPlayer.transform.position) > 0f;
            muffled = Mathf.MoveTowards(muffled, isInside ? 1f : 0f, Time.deltaTime * 2f);
            rain.volume = bank.rainVolume * GameSettings.Effects * session.Weather.Rain * Mathf.Lerp(1f, bank.indoorRain, muffled);
            // A quiet snowfall also has a breath of it.
            wind.volume = bank.rainVolume * GameSettings.Effects * Mathf.Max(session.Weather.Wind, session.Weather.Snowfall * 0.25f) * Mathf.Lerp(1f, bank.indoorRain, muffled);
            fire.volume = bank.fireVolume * GameSettings.Effects * Mathf.Max(Campfire.WarmthAt(localPlayer.transform.position), Hazards.LoudnessAt(localPlayer.transform.position));

            if (session.Story != null) FollowStory(session.Story);
            foreach ((Vehicle car, AudioSource engine) in engines)
            {
                engine.transform.position = car.transform.position;
                float wantedVolume = car.IsRunning ? bank.engineVolume * GameSettings.Effects * Mathf.Lerp(0.55f, 1f, car.SpeedShare) : 0f;
                engine.volume = Mathf.MoveTowards(engine.volume, wantedVolume, Time.deltaTime * 2f);
                engine.pitch = Mathf.Lerp(engine.pitch, (0.75f + car.SpeedShare * 1.1f) * car.EnginePitch, Time.deltaTime * 5f);
            }

            foreach (Walker walker in walkers) PlaySaw(walker);
            int chasing = 0;
            foreach (ZombieController zombie in spawner.Spawned)
            {
                if (zombie.IsUnaware || zombie.Health.IsDead || zombie.Kind == CreatureKind.Prey) continue;
                if (Vector3.Distance(zombie.transform.position, transform.position) <= bank.dangerRange) chasing++;
            }

            float wanted = Mathf.Clamp01(chasing / (float)bank.zombiesForFullDanger);
            danger = Mathf.MoveTowards(danger, wanted, Time.deltaTime / bank.musicFadeSeconds);
            musicCalm.volume = bank.musicVolume * GameSettings.Music * (1f - danger);
            musicDanger.volume = bank.musicVolume * GameSettings.Music * danger;

            float daylight = session.Clock.Daylight;
            ambienceDay.volume = bank.ambienceVolume * GameSettings.Effects * daylight;
            ambienceNight.volume = bank.ambienceVolume * GameSettings.Effects * (1f - daylight);
        }
    }
}
