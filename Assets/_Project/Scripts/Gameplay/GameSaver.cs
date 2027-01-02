using System;
using System.Collections.Generic;
using System.IO;
using ProjectZ.Core;
using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Saves a game that is played alone or hosted, each in its own file: every minute, when the pause menu
    /// opens, and on the way out. When everybody is dead the run is over and the file is removed. Zombies and
    /// animals are not saved, new ones come. Runs before everything else, so that others already start with
    /// the loaded state.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class GameSaver : MonoBehaviour
    {
        private const float SecondsBetweenSaves = 60f;

        /// <summary>Metres that a box or window may have moved in a newer version of the town.</summary>
        private const float SamePlace = 0.1f;

        // Both are set by the menu and outlive the change of scenes.
        private static SaveData toLoad;
        private static bool isFromMenu;

        /// <summary>What was chosen in the menu. Endless Survival otherwise.</summary>
        private static bool isStory;
        private static Difficulty difficulty;

        /// <summary>Seconds in which guests that load slower than the host still see how everybody came here.</summary>
        private const float ArrivalSeconds = 80f;


        [SerializeField] private GameSession session;
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private ZombieSpawner spawner;
        [SerializeField] private StructureManager structures;
        [SerializeField] private DroppedItems drops;

        private readonly List<PlayerSave> absent = new List<PlayerSave>();
        private SaveFile file;
        private LootContainer[] containers;
        private float untilSave = SecondsBetweenSaves;
        private bool wasPaused;
        private bool wasDeleted;

        /// <summary>What happened to the last save, for the pause menu.</summary>
        public static string Status { get; private set; } = "";

        /// <summary>Loads a scene for a new game, or to go on with a saved one.</summary>
        /// <param name="scene">For a new game.</param>
        /// <param name="saved">Null for a new game.</param>
        /// <param name="withStory">Whether it is Story mode.</param>
        /// <param name="wanted">For a new game.</param>
        public static void Play(string scene, SaveData saved, bool withStory, Difficulty wanted)
        {
            isFromMenu = true;
            isStory = withStory;
            difficulty = wanted;
            toLoad = saved;
            SceneManager.LoadScene(saved == null ? scene : saved.scene);
        }

        /// <summary>Call right before a room starts its game.</summary>
        /// <param name="saved">Null for a new game.</param>
        /// <param name="withStory">Whether it is Story mode.</param>
        /// <param name="wanted">For a new game.</param>
        public static void PrepareRoom(SaveData saved, bool withStory, Difficulty wanted)
        {
            toLoad = saved;
            difficulty = wanted;
            isStory = withStory;
        }

        /// <summary>The saved game, or null. The problem is empty when there simply is none.</summary>
        public static SaveData Read(bool isCoop, bool withStory, out string problem)
        {
            problem = "";
            try
            {
                foreach (string text in OpenFile(isCoop, withStory).Read())
                {
                    SaveData data = Parse(text);
                    if (data != null) return data;
                    problem = "The saved game is damaged or from a newer version.";
                }
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogException(error);
                problem = $"The saved game cannot be read: {error.Message}";
            }

            return null;
        }

        /// <summary>Each mode has its own. Those of Endless Survival have the names from before there was a story.</summary>
        private static SaveFile OpenFile(bool isCoop, bool withStory) => new SaveFile(
            Path.Combine(Application.persistentDataPath, NameOf(isCoop, withStory)));

        private static string NameOf(bool isCoop, bool withStory) =>
            withStory ? isCoop ? "coop-story.json" : "story.json" : isCoop ? "coop.json" : "save.json";

        private static SaveData Parse(string text)
        {
            try
            {
                var data = JsonUtility.FromJson<SaveData>(text);
                bool isUsable = data != null && data.version >= 1 && data.version <= SaveData.CurrentVersion
                    && (data.player.health > 0f || data.team.Count > 0) && Application.CanStreamedLevelBeLoaded(data.scene);
                return isUsable ? data : null;
            }
            catch (ArgumentException error)
            {
                // Not JSON. The backup may still be good.
                Debug.LogException(error);
                return null;
            }
        }

        // The network game has marked its session by now.
        private void Start()
        {
            // The scene only knows the plan, and that is flat.
            foreach (PlayerCharacter one in session.Players) one.Teleport(OnGround(one.transform.position));
            SaveData data = toLoad;
            toLoad = null;
            Status = "";
            // A restart after a saved game keeps its difficulty.
            if (data != null) difficulty = data.difficulty <= Difficulty.Nightmare ? data.difficulty : Difficulty.Nightmare;
            session.Difficulty = difficulty;
            if (data == null && !session.IsReplica) StartSomewhere();
            // Only the host knows everything.
            if (session.IsReplica || (session.IsSolo && !isFromMenu))
            {
                // Pressing Play in the scene itself must not replace a real saved game.
                if (session.IsSolo) Status = "Not saved, because this game was not started from the menu.";
                enabled = false;
                return;
            }

            file = OpenFile(!session.IsSolo, isStory);
            if (isStory && session.Story != null && data == null) session.Story.Begin();
            session.Leaving += SaveIfAlive;
            session.PlayerLeft += Remember;
            containers = ArenaNavMesh.World.GetComponentsInChildren<LootContainer>();
            if (data != null) Load(data);
        }

        /// <summary>Everybody came here in the same way, but woke up at another place.</summary>
        private void StartSomewhere()
        {
            // The small arena has none.
            if (ArenaNavMesh.World.GetComponent<TownView>() == null) return;
            IReadOnlyList<Arrival> arrivals = TownView.Layout.Arrivals;
            Arrival arrival = arrivals[UnityEngine.Random.Range(0, arrivals.Count)];
            for (int i = 0; i < session.Players.Count; i++)
            {
                Spot spot = arrival.Spots[i % arrival.Spots.Length];
                PlayerCharacter one = session.Players[i];
                one.Teleport(OnGround(new Vector3(spot.X, 0f, spot.Z)));
                PlayerConfig.Kit kit = KitOf(one.Config.ArrivalKits, (int)arrival.Kind);
                one.Give(kit);
                // Last, because it is in the hand then.
                one.Give(KitOf(one.Config.RoleKits, (int)one.Role));
                one.Suffer(arrival.Kind);
                if (kit != null) LeaveNearby(kit, one.transform.position, i == 0 && arrival.Kind == ArrivalKind.PlaneCrash);
            }

            session.Arrival = (byte)(arrival.Kind + 1);
            StartCoroutine(EndArrival());
            spawner.KeepsAwayAtStart = true;
        }

        private static Vector3 OnGround(Vector3 place) => new Vector3(place.x, TownView.GroundAt(place.x, place.z) + 0.05f, place.z);

        private static PlayerConfig.Kit KitOf(IReadOnlyList<PlayerConfig.Kit> kits, int number) => number < kits.Count ? kits[number] : null;

        /// <summary>Into the nearest box, such as one in the plane, or on the ground.</summary>
        private void LeaveNearby(PlayerConfig.Kit kit, Vector3 place, bool isInBox)
        {
            if (kit.nearby.Length == 0) return;
            LootContainer nearest = null;
            foreach (LootContainer box in ArenaNavMesh.World.GetComponentsInChildren<LootContainer>())
            {
                if (nearest == null || (box.transform.position - place).sqrMagnitude < (nearest.transform.position - place).sqrMagnitude) nearest = box;
            }

            var save = new LootSave();
            for (int i = 0; i < kit.nearby.Length; i++)
            {
                RecipeConfig.Ingredient part = kit.nearby[i];
                if (part.item == null) continue;
                // A weapon is seen better on the ground.
                if (isInBox && nearest != null && part.item.Weapon == null) save.contents.Add(new StackSave { item = session.Catalog.IdOf(part.item), count = part.count });
                // Around the feet, a step away.
                else drops.Restore(part.item, part.count, place + Quaternion.Euler(0f, 40f + i * 47f, 0f) * Vector3.right * 1.3f);
            }

            if (save.contents.Count > 0) nearest.Restore(save, session.Catalog);
        }

        private System.Collections.IEnumerator EndArrival()
        {
            yield return new WaitForSeconds(ArrivalSeconds);
            session.Arrival = 0;
        }

        private void Update()
        {
            if (session.IsOver)
            {
                if (!wasDeleted) Try(file.Delete, "");
                wasDeleted = true;
                return;
            }

            untilSave -= Time.unscaledDeltaTime;
            bool isJustPaused = session.IsPaused && !wasPaused;
            wasPaused = session.IsPaused;
            // Alone nothing happens during a pause.
            bool isStanding = session.IsPaused && session.IsSolo;
            if (isJustPaused || (untilSave <= 0f && !isStanding)) Save();
        }

        private void OnApplicationQuit()
        {
            if (enabled) SaveIfAlive();
        }

        private void SaveIfAlive()
        {
            if (!session.IsOver) Save();
        }

        /// <summary>Somebody who leaves can go on another time.</summary>
        private void Remember(PlayerCharacter left)
        {
            if (!left.Health.IsDead) absent.Add(left.Describe(session.Catalog));
        }

        private void Save()
        {
            untilSave = SecondsBetweenSaves;
            Try(() => file.Write(JsonUtility.ToJson(Describe())), "Game saved.");
        }

        private static void Try(Action work, string success)
        {
            try
            {
                work();
                Status = success;
            }
            catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
            {
                Debug.LogException(error);
                Status = $"The game could not be saved: {error.Message}";
            }
        }

        private SaveData Describe()
        {
            ContentCatalog catalog = session.Catalog;
            var data = new SaveData
            {
                version = SaveData.CurrentVersion,
                scene = gameObject.scene.name,
                townSize = TownLand.HalfWidth,
                townPlan = SaveData.CurrentTownPlan,
                day = session.Clock.Day,
                hour = session.Clock.Hour,
                kills = session.Kills,
                weather = session.Weather.Kind,
                weatherLeft = session.Weather.SecondsLeft,
                snow = session.Weather.SnowCover,
                difficulty = session.Difficulty,
                explored = session.Explored.Write(),
                scenario = session.Scenario == null ? (byte)0 : (byte)(session.Scenario.Kind + 1),
                scenarioStep = session.Scenario == null ? 0 : session.Scenario.Index,
                storyStage = session.Story == null ? StoryStage.None : session.Story.Progress.Stage,
                storyParts = session.Story == null ? (byte)0 : session.Story.Progress.Parts,
                storyLeft = session.Story == null ? 0f : session.Story.Progress.SecondsLeft,
                player = player.Describe(catalog),
                structures = structures.Describe()
            };
            data.team.AddRange(absent);
            foreach (PlayerCharacter teammate in session.Players)
            {
                if (teammate != player && !teammate.Health.IsDead) data.team.Add(teammate.Describe(catalog));
            }

            foreach (LootContainer container in containers) data.loot.Add(container.Describe(catalog));
            if (session.Story != null) foreach (Vector3 place in session.Story.HidingPlaces) data.storyHiding.Add(ToSave(place));
            foreach (Vehicle car in Vehicle.All) data.cars.Add(car.Describe());
            foreach (Vector3 mark in session.MapMarks) data.marks.Add(ToSave(mark));
            foreach (WindowPane window in WindowPane.All)
            {
                if (window.IsBroken) data.brokenWindows.Add(ToSave(window.transform.position));
            }

            foreach (ChopTree tree in ChopTree.All)
            {
                if (tree.IsDown) data.felledTrees.Add(ToSave(tree.Foot));
            }

            foreach (DroppedItem drop in drops.Items)
            {
                data.drops.Add(new StackSave
                {
                    item = catalog.IdOf(drop.Item), count = drop.Count, place = ToSave(drop.transform.position)
                });
            }

            return data;
        }

        private void Load(SaveData data)
        {
            ContentCatalog catalog = session.Catalog;
            // The small arena is always the same.
            bool isOldTown = data.townPlan != SaveData.CurrentTownPlan && TownView.IsOpen;
            session.Mirror(data.day, data.hour, data.kills);
            if (session.Story != null && data.storyStage < StoryStage.Rescued)
            {
                session.Story.Restore(data.storyStage, data.storyParts, data.storyLeft, isOldTown ? new List<Vector3>() : data.storyHiding.ConvertAll(ToVector));
            }

            if (data.weather <= WeatherKind.Blizzard) session.Weather.Restore(data.weather, data.weatherLeft, data.snow);
            if (data.scenario > 0 && data.scenario <= 3) session.Scenario = new Scenario((ArrivalKind)(data.scenario - 1), data.scenarioStep);
            session.Explored.Read(data.explored);
            LoadPlayers(data, catalog);
            if (isOldTown) foreach (PlayerCharacter one in session.Players) Settle(one);
            for (int i = 0; i < Mathf.Min(data.cars.Count, Vehicle.All.Count); i++)
            {
                if (!isOldTown || IsFree(ToVector(data.cars[i].place), 1.3f)) Vehicle.All[i].Restore(data.cars[i]);
            }

            // A file without a size is from before the map grew. Without cars it is even older.
            const float firstSize = 70f, secondSize = 130f;
            if (isOldTown) structures.Restore(data.structures.FindAll(one => !structures.IsDoor(one.type) && IsFree(new Vector3(one.x, 0f, one.z), 0.5f)), 0f);
            else structures.Restore(data.structures, data.townSize > 0f ? data.townSize : data.cars.Count == 0 ? firstSize : secondSize);
            spawner.KeepsAwayAtStart = true;
            foreach (PlaceSave mark in data.marks) session.MapMarks.Add(ToVector(mark));
            foreach (StackSave drop in data.drops)
            {
                ItemConfig item = catalog.ItemAt(drop.item);
                if (item != null && drop.count > 0) drops.Restore(item, drop.count, isOldTown ? OnGround(ToVector(drop.place)) : ToVector(drop.place));
            }

            // Boxes, windows and trees of the old town are gone.
            if (isOldTown) return;
            foreach (LootSave loot in data.loot)
            {
                LootContainer container = FindAt(containers, loot.place);
                if (container != null) container.Restore(loot, catalog);
            }

            foreach (PlaceSave place in data.brokenWindows)
            {
                WindowPane window = FindAt(WindowPane.All, place);
                if (window != null) window.Mirror(true, true);
            }

            foreach (ChopTree tree in ChopTree.All)
            {
                if (data.felledTrees.Exists(place => Vector3.Distance(ToVector(place), tree.Foot) < SamePlace)) tree.MirrorDown(true);
            }
        }

        /// <summary>Whoever is new, or died, starts over next to somebody who was there.</summary>
        private void LoadPlayers(SaveData data, ContentCatalog catalog)
        {
            var fresh = new List<PlayerCharacter>();
            PlayerCharacter known = null;
            foreach (PlayerCharacter one in session.Players)
            {
                PlayerSave save = one == player ? data.player : data.TakeTeammate(one.DisplayName);
                if (save == null || !(save.health > 0f))
                {
                    fresh.Add(one);
                    continue;
                }

                one.Restore(save, catalog);
                foreach (ItemConfig item in one.Leftover) drops.Restore(item, 1, one.transform.position);
                if (known == null || one == player) known = one;
            }

            absent.AddRange(data.team);
            foreach (PlayerCharacter one in fresh)
            {
                // Without a role somebody new still gets the weapon of the first arrival.
                one.Give(one.Role == Role.None ? KitOf(one.Config.ArrivalKits, 0) : KitOf(one.Config.RoleKits, (int)one.Role));
            }

            if (known == null) return;
            for (int i = 0; i < fresh.Count; i++)
            {
                fresh[i].Teleport(known.transform.position);
                // Not through a wall.
                fresh[i].Nudge(Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward);
            }
        }

        /// <summary>Out of whatever stands there now.</summary>
        private static void Settle(PlayerCharacter one)
        {
            const float reach = 20f;
            if (NavMesh.SamplePosition(OnGround(one.transform.position), out NavMeshHit hit, reach, NavMesh.AllAreas)) one.Teleport(hit.position);
        }

        private static bool IsFree(Vector3 place, float radius) =>
            !Physics.CheckSphere(new Vector3(place.x, TownView.GroundAt(place.x, place.z) + radius + 0.35f, place.z), radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

        private static T FindAt<T>(IReadOnlyList<T> all, PlaceSave place) where T : Component
        {
            foreach (T one in all)
            {
                if (Vector3.Distance(one.transform.position, ToVector(place)) < SamePlace) return one;
            }

            return null;
        }

        internal static PlaceSave ToSave(Vector3 place) => new PlaceSave { x = place.x, y = place.y, z = place.z };

        internal static Vector3 ToVector(PlaceSave place) => new Vector3(place.x, place.y, place.z);
    }
}
