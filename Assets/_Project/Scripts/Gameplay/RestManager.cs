using ProjectZ.Core.Lan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Lets the night pass quickly while everybody who can sleeps, and wakes them in the morning or when
    /// a zombie comes. In co-op only the host runs this.
    /// </summary>
    public sealed class RestManager : MonoBehaviour
    {
        [SerializeField] private GameSession session;
        [SerializeField] private ZombieSpawner spawner;

        [Tooltip("How much faster time goes while everybody sleeps.")]
        [SerializeField, Min(1f)] private float sleepSpeed = 70f;

        [Tooltip("Metres within which a zombie that has noticed somebody keeps them awake.")]
        [SerializeField, Min(0f)] private float dangerRange = 14f;

        [Tooltip("This many living zombies within so many metres, whether they noticed somebody or not, let nobody fall asleep.")]
        [SerializeField, Min(1)] private int crowdSize = 4;
        [SerializeField, Min(0f)] private float crowdRange = 20f;

        public bool IsNight => session.Clock.IsNight;

        public bool IsCrowdNear(Vector3 position)
        {
            int count = 0;
            foreach (ZombieController zombie in spawner.Spawned)
            {
                bool counts = zombie.Kind == CreatureKind.Zombie && !zombie.Health.IsDead;
                if (counts && Vector3.Distance(zombie.transform.position, position) <= crowdRange) count++;
            }

            return count >= crowdSize;
        }

        // Teammates have been added by now.
        private void Start()
        {
            foreach (PlayerCharacter player in session.Players) player.Rest = this;
            if (session.IsReplica) enabled = false;
        }

        private void Update()
        {
            bool isMorning = !IsNight;
            foreach (PlayerCharacter player in session.Players)
            {
                if (!player.IsSleeping) continue;
                if (isMorning) player.WakeUp(true);
                else if (IsDangerNear(player.transform.position))
                {
                    player.WakeUp(false);
                    player.Notice(PlayerNotice.Danger);
                }
            }

            float speed = session.IsEverybodyAsleep ? sleepSpeed : 1f;
            session.TimeFactor = speed;
            foreach (PlayerCharacter player in session.Players) player.TimeFactor = speed;
        }

        public bool IsDangerNear(Vector3 position)
        {
            foreach (ZombieController zombie in spawner.Spawned)
            {
                if (zombie.Kind == CreatureKind.Prey || zombie.Health.IsDead || zombie.IsUnaware) continue;
                if (Vector3.Distance(zombie.transform.position, position) <= dangerRange) return true;
            }

            return false;
        }
    }
}
