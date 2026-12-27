using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ProjectZ.Gameplay
{
    /// <summary>State of one run: who is playing, the time, the kill count, and whether everyone is dead.</summary>
    public sealed class GameSession : MonoBehaviour
    {
        [SerializeField] private List<PlayerCharacter> players = new List<PlayerCharacter>();
        [SerializeField] private DayConfig dayConfig;

        public IReadOnlyList<PlayerCharacter> Players => players;
        public int Kills { get; private set; }
        public DayConfig DayConfig => dayConfig;
        public DayClock Clock { get; private set; }

        public bool IsOver
        {
            get
            {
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
        }

        private void Update()
        {
            if (!IsOver) Clock.Tick(Time.deltaTime);
        }

        /// <summary>Counts a kill. Every living player gets the full experience, so nobody races for kills.</summary>
        public void AddKill(int experience)
        {
            Kills++;
            foreach (PlayerCharacter player in players)
            {
                if (!player.Health.IsDead) player.Experience.Add(experience);
            }
        }

        /// <summary>The menu is always the first scene of the build.</summary>
        public void ReturnToMenu() => SceneManager.LoadScene(0);

        public void Restart() => SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);

        /// <summary>Closest living player on the ground plane, or null when none is alive.</summary>
        public PlayerCharacter FindNearestLivingPlayer(Vector3 position, out float distance)
        {
            PlayerCharacter nearest = null;
            distance = float.PositiveInfinity;
            foreach (PlayerCharacter player in players)
            {
                if (player.Health.IsDead) continue;

                Vector3 offset = player.transform.position - position;
                offset.y = 0f;
                if (offset.magnitude >= distance) continue;

                distance = offset.magnitude;
                nearest = player;
            }

            return nearest;
        }
    }
}
