using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectZ.Gameplay
{
    /// <summary>State of one run: who is playing, the time, the kill count, and whether everyone is dead.</summary>
    public sealed class GameSession : MonoBehaviour
    {
        private const float DownWeight = 2.5f;
        private static readonly Func<float> Roll = () => UnityEngine.Random.value;

        [SerializeField] private List<PlayerCharacter> players = new List<PlayerCharacter>();
        [SerializeField] private DayConfig dayConfig;
        [SerializeField] private ContentCatalog catalog;

        public IReadOnlyList<PlayerCharacter> Players => players;
        public int Kills { get; private set; }

        /// <summary>Places that the player at this computer marked on the map.</summary>
        public List<Vector3> MapMarks { get; } = new List<Vector3>();

        public DayConfig DayConfig => dayConfig;
        public DayClock Clock { get; private set; }
        public Weather Weather { get; private set; }
        public ContentCatalog Catalog => catalog;

        /// <summary>Set by whoever starts the game.</summary>
        public Difficulty Difficulty { get; set; }
        public DifficultyRules Rules => DifficultyRules.Of(Difficulty);

        /// <summary>How the players came here, plus 1, in the first moments of a new game. Otherwise 0.</summary>
        public byte Arrival { get; set; }

        /// <summary>What the player at this computer has seen of the land.</summary>
        public Explored Explored { get; } = new Explored();

        /// <summary>Set by itself.</summary>
        public ZombieSpawner Spawner { get; set; }

        /// <summary>The first hours of the player at this computer. Null in a game that began without one.</summary>
        public Scenario Scenario { get; set; }

        /// <summary>Where it leads to right now, for the map.</summary>
        public Vector3? ScenarioGoal { get; set; }

        /// <summary>What is there, in a word.</summary>
        public string ScenarioGoalName { get; set; } = "";

        /// <summary>True on a guest's computer, where the host's game is only shown.</summary>
        public bool IsReplica { get; private set; }

        /// <summary>A guest does not know yet where everybody is, and must not show anything.</summary>
        public bool IsWaitingForHost { get; private set; }

        /// <summary>Set in co-op, where only the host can restart. Null restarts this scene.</summary>
        public Action RestartHandler { get; set; }

        /// <summary>Set in co-op, where leaving also closes the connection. Null loads the menu.</summary>
        public Action ReturnToMenuHandler { get; set; }

        /// <summary>The story of the town. Set by its manager. Null in a scene without one.</summary>
        public StoryManager Story { get; set; }

        /// <summary>The good end of Story mode.</summary>
        public bool IsRescued => Story != null && Story.Progress.Stage == StoryStage.Rescued;

        /// <summary>Everybody is dead, or rescued.</summary>
        public bool IsOver
        {
            get
            {
                if (IsRescued) return true;
                foreach (PlayerCharacter player in players)
                {
                    if (!player.Health.IsDead) return false;
                }

                return true;
            }
        }

        private void Awake()
        {
            if (dayConfig == null) dayConfig = ScriptableObject.CreateInstance<DayConfig>();
            Clock = dayConfig.CreateClock();
            Weather = new Weather(dayConfig.Weather);
            foreach (PlayerCharacter player in players) Join(player);
            if (ArenaNavMesh.World == null) return;
            LooseProp.FindAll(ArenaNavMesh.World);
            ChopTree.FindAll(ArenaNavMesh.World);
        }

        private void Update()
        {
            if (IsOver) return;
            if (!IsReplica) Clock.Tick(Time.deltaTime * TimeFactor);
            Weather.Tick(Time.deltaTime, TimeFactor, Clock.Hour, IsReplica ? null : Roll);
        }

        private void Join(PlayerCharacter player)
        {
            player.Team = players;
            player.Session = this;
        }

        /// <summary>How much faster the clock goes. 1 unless everybody sleeps.</summary>
        public float TimeFactor { get; set; } = 1f;

        /// <summary>Whether everybody who is able to sleeps. Not while a friend is on the ground.</summary>
        public bool IsEverybodyAsleep
        {
            get
            {
                bool isAnybody = false;
                foreach (PlayerCharacter player in players)
                {
                    if (player.Health.IsDead) continue;
                    if (!player.IsSleeping) return false;
                    isAnybody = true;
                }

                return isAnybody;
            }
        }

        /// <summary>Whether nobody else plays, so that the game can stand still.</summary>
        public bool IsSolo => ReturnToMenuHandler == null;

        /// <summary>Whether the pause menu is open. In co-op the game goes on behind it.</summary>
        public bool IsPaused { get; private set; }

        public void SetPaused(bool isPaused)
        {
            IsPaused = isPaused;
            if (!IsSolo) return;
            Time.timeScale = isPaused ? 0f : 1f;
            AudioListener.pause = isPaused;
        }

        private void OnDestroy()
        {
            // Both outlive the scene.
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        /// <summary>The highest level in the team, which sets how dangerous the town is.</summary>
        public int TeamLevel
        {
            get
            {
                int level = 1;
                foreach (PlayerCharacter player in players) level = Mathf.Max(level, player.Experience.Level);
                return level;
            }
        }

        /// <summary>Raised when a horde sets out, with the direction it comes from in steps of 45 degrees.</summary>
        public event Action<int> HordeComing;

        /// <summary>Hordes so far, and where the last one came from.</summary>
        public byte Hordes { get; private set; }

        public byte HordeDirection { get; private set; }

        public void AnnounceHorde(byte direction)
        {
            Hordes++;
            HordeDirection = direction;
            HordeComing?.Invoke(direction);
        }

        /// <summary>Repeats the host's announcement, once per horde.</summary>
        public void MirrorHorde(byte count, byte direction)
        {
            if (count == Hordes) return;
            Hordes = count;
            HordeDirection = direction;
            HordeComing?.Invoke(direction);
        }

        public void AddPlayer(PlayerCharacter player)
        {
            players.Add(player);
            Join(player);
        }

        /// <summary>Raised while the character still exists.</summary>
        public event Action<PlayerCharacter> PlayerLeft;

        /// <summary>Raised before the way back to the menu begins.</summary>
        public event Action Leaving;

        public void RemovePlayer(PlayerCharacter player)
        {
            players.Remove(player);
            PlayerLeft?.Invoke(player);
        }

        /// <summary>From now on time and kills only change through Mirror.</summary>
        public void BecomeReplica() => IsReplica = IsWaitingForHost = true;

        /// <summary>Copies the host's values.</summary>
        public void Mirror(int day, float hour, int kills)
        {
            IsWaitingForHost = false;
            Clock.Mirror(day, hour);
            Kills = kills;
        }

        /// <summary>Counts a kill. Every living player gets the full experience, so nobody races for kills.</summary>
        /// <param name="experience">Points for each living player.</param>
        /// <param name="counts">Whether it is shown as a kill. Animals are not.</param>
        public void AddKill(int experience, bool counts)
        {
            if (counts) Kills++;
            foreach (PlayerCharacter player in players)
            {
                if (!player.Health.IsDead) player.Experience.Add(experience);
            }
        }

        public void ReturnToMenu()
        {
            Leaving?.Invoke();
            if (ReturnToMenuHandler != null) ReturnToMenuHandler();
            // The menu is always the first scene of the build.
            else SceneManager.LoadScene(0);
        }

        public void Restart()
        {
            if (RestartHandler != null) RestartHandler();
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Closest living player on the ground plane, or null when none is alive.</summary>
        public PlayerCharacter FindNearestLivingPlayer(Vector3 position, out float distance)
        {
            PlayerCharacter nearest = null;
            distance = float.PositiveInfinity;
            float best = float.PositiveInfinity;
            // They sit in the helicopter.
            if (IsRescued) return null;
            foreach (PlayerCharacter player in players)
            {
                if (player.Health.IsDead) continue;

                Vector3 offset = player.transform.position - position;
                float height = offset.y;
                offset.y = 0f;
                float reach = player.Car != null ? player.Car.DistanceTo(position) : Reach.Distance(offset.magnitude, height);
                // Whoever stands draws zombies away from a friend on the ground.
                float weight = player.IsDown ? reach * DownWeight : reach;
                if (weight >= best) continue;

                best = weight;
                distance = reach;
                nearest = player;
            }

            return nearest;
        }
    }
}
