using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// A place where animals of one kind live. When all are dead, new ones come after a while, and the
    /// higher the players' level, the more often they are infected. In co-op only the host runs this.
    /// </summary>
    public sealed class AnimalHome : MonoBehaviour
    {
        [SerializeField] private ZombieSpawner spawner;
        [SerializeField] private GameSession session;
        [SerializeField] private ZombieController normal;
        [SerializeField] private ZombieController infected;
        [SerializeField, Min(1)] private int count = 3;
        [SerializeField, Min(0f)] private float radius = 6f;

        [Tooltip("Seconds without animals before new ones come, and only while no player is this near.")]
        [SerializeField, Min(0f)] private float refillSeconds = 240f;
        [SerializeField, Min(0f)] private float minPlayerDistance = 35f;

        [SerializeField, Range(0f, 1f)] private float infectedPerLevel = 0.1f;
        [SerializeField, Range(0f, 1f)] private float maxInfected = 0.6f;

        private readonly List<ZombieController> members = new List<ZombieController>();
        private float untilRefill;

        /// <summary>They only exist while a player is this near, because the map is large. Further than anybody sees.</summary>
        private const float AwakeDistance = 100f;

        /// <summary>So that they do not come and go when somebody stands at the edge.</summary>
        private const float Margin = 10f;

        // Alive, but nobody is near.
        private int sleeping;
        private bool hasStarted;

        private void Start()
        {
            if (spawner.IsReplica)
            {
                enabled = false;
                return;
            }

            // Those near a saved game wait until the players are far enough away.
            sleeping = count;
        }

        private void Update()
        {
            if (session.IsOver) return;
            session.FindNearestLivingPlayer(transform.position, out float distance);
            members.RemoveAll(animal => animal == null || animal.Health.IsDead);
            for (int i = members.Count - 1; i >= 0; i--)
            {
                session.FindNearestLivingPlayer(members[i].transform.position, out float away);
                if (away <= AwakeDistance || distance <= AwakeDistance) continue;
                spawner.RemoveAnimal(members[i]);
                members.RemoveAt(i);
                sleeping++;
            }

            if (members.Count == 0 && sleeping == 0)
            {
                untilRefill -= Time.deltaTime;
                if (untilRefill <= 0f) sleeping = count;
            }

            // At the start of a new game they may be close. Later nobody may see them appear.
            bool isFarEnough = distance >= minPlayerDistance || !hasStarted && !spawner.KeepsAwayAtStart;
            hasStarted = true;
            if (sleeping > 0 && isFarEnough && distance < AwakeDistance - Margin) Fill();
        }

        private void Fill()
        {
            untilRefill = refillSeconds;
            // Those that eat grass only run away. Something that hunts them down as a zombie would feel wrong.
            float infectedShare = normal.Kind == CreatureKind.Prey || infected == null ? 0f : Mathf.Min(maxInfected, infectedPerLevel * (session.TeamLevel - 1));
            for (; sleeping > 0; sleeping--)
            {
                Vector2 offset = Random.insideUnitCircle * radius;
                Vector3 wanted = transform.position + new Vector3(offset.x, 0f, offset.y);
                Vector3 place = NavMesh.SamplePosition(wanted, out NavMeshHit hit, 3f, NavMesh.AllAreas)
                    ? hit.position
                    : transform.position;
                members.Add(spawner.CreateAnimal(Random.value < infectedShare ? infected : normal, place));
            }
        }
    }
}
