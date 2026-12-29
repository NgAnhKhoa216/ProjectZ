using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// The radio rescue of Story mode. In Endless Survival it hides everything that belongs to it. The
    /// helicopter only depends on the time that is left, so it flies the same way on every computer.
    /// </summary>
    public sealed class StoryManager : MonoBehaviour
    {
        private const float ApproachSeconds = 22f;
        private const float CruiseHeight = 32f;
        private const float RotorSpeed = 1400f;
        private const float SecondsToFirstHorde = 8f;

        private static readonly Vector3 ComesFrom = new Vector3(-90f, 0f, 150f);

        [SerializeField] private GameSession session;
        [SerializeField] private ZombieSpawner spawner;
        [SerializeField] private StoryTuning tuning = new StoryTuning();

        /// <summary>A part of the radio. It is in one of the boxes of one of these places.</summary>
        [Serializable]
        public sealed class Part
        {
            public string name;
            public string hint;

            [Tooltip("How the names of the boxes begin.")]
            public string[] places;
        }

        [Tooltip("In the order of their numbers.")]
        [SerializeField] private Part[] parts =
        {
            new Part { name = "Car battery", hint = "where engines are repaired or stored", places = new[] { "Garage", "Warehouse", "Farm", "GasStation" } },
            new Part { name = "Antenna", hint = "with people who used radios at work", places = new[] { "Factory", "School", "Police", "Camp" } },
            new Part { name = "Circuit board", hint = "inside of a modern machine", places = new[] { "Hospital", "Clinic", "Factory", "Diner" } },
            new Part { name = "Radio tubes", hint = "in an old set that somebody kept", places = new[] { "Church", "Motel", "Home", "Apartment" } }
        };

        [SerializeField] private StoryItem radio;
        [SerializeField] private Transform landing;
        [SerializeField] private Transform helicopter;
        [SerializeField] private Transform rotor;
        [SerializeField] private Transform tailRotor;

        private float untilHorde = SecondsToFirstHorde;
        private float sinceRescue;
        private readonly LootContainer[] hiding = new LootContainer[Story.PartCount];

        public Story Progress { get; private set; }
        public IReadOnlyList<Part> Parts => parts;
        public Vector3 Landing => landing.position;
        public float RepairSeconds => Progress.HasAllParts ? tuning.repairSeconds : 0f;

        /// <summary>Null while it is not in the air or on the ground.</summary>
        public Transform Helicopter => helicopter.gameObject.activeSelf ? helicopter : null;

        // Before a saved game is loaded, and before the network game looks for it.
        private void Awake()
        {
            Progress = new Story(tuning);
            session.Story = this;
        }

        private void Start() => Show();

        /// <summary>A new story. The parts are somewhere else every time.</summary>
        public void Begin()
        {
            Progress.Begin();
            HideParts(Array.Empty<Vector3>());
        }

        /// <summary>Goes on with a saved one.</summary>
        /// <param name="hidingPlaces">Of all parts, also of those that were found.</param>
        public void Restore(StoryStage stage, byte found, float secondsLeft, IReadOnlyList<Vector3> hidingPlaces)
        {
            Progress.Mirror(stage, found, secondsLeft);
            if (stage == StoryStage.FindParts) HideParts(hidingPlaces);
        }

        /// <summary>Where the parts are, for the saved game.</summary>
        public IEnumerable<Vector3> HidingPlaces
        {
            get
            {
                foreach (LootContainer box in hiding) yield return box == null ? Vector3.zero : box.transform.position;
            }
        }

        private void HideParts(IReadOnlyList<Vector3> known)
        {
            LootContainer[] boxes = ArenaNavMesh.World.GetComponentsInChildren<LootContainer>();
            for (int i = 0; i < hiding.Length; i++)
            {
                int part = i;
                // One that was saved, or any in the right places that is still free.
                hiding[i] = i < known.Count ? Array.Find(boxes, box => Vector3.Distance(box.transform.position, known[part]) < 0.1f) : null;
                LootContainer[] possible = Array.FindAll(boxes, box => Array.IndexOf(hiding, box) < 0
                    && Array.Exists(parts[part].places, place => box.name.StartsWith(place + " ")));
                if (hiding[i] == null && possible.Length > 0) hiding[i] = possible[UnityEngine.Random.Range(0, possible.Length)];
                // Without such a box, for example in another town, nobody could ever finish.
                if (hiding[i] == null) Progress.Take(part);
                else if (!Progress.HasPart(part)) hiding[i].Hide(() => Progress.Take(part));
            }
        }

        private void Update()
        {
            if (Progress.Stage == StoryStage.None) return;
            // A guest only lets the time run between two messages.
            if (session.IsReplica) Progress.Tick(Progress.Stage == StoryStage.HoldOut ? Time.deltaTime : 0f, false);
            else if (!session.IsOver) Advance();
            Show();
        }

        private void Advance()
        {
            Progress.Tick(Time.deltaTime, IsEverybodyThere());
            if (Progress.Stage != StoryStage.HoldOut && Progress.Stage != StoryStage.Landed) return;
            untilHorde -= Time.deltaTime;
            if (untilHorde > 0f) return;
            untilHorde = tuning.secondsBetweenHordes;
            spawner.SendHorde(session.TeamLevel + tuning.extraHordeLevels);
        }

        /// <summary>Nobody is left behind, and somebody on the ground has to be helped up first.</summary>
        private bool IsEverybodyThere()
        {
            foreach (PlayerCharacter player in session.Players)
            {
                if (player.Health.IsDead) continue;
                if (player.IsDown || Vector3.Distance(player.transform.position, Landing) > tuning.boardRange) return false;
            }

            return true;
        }

        public string DescribeRadio()
        {
            int missing = Story.PartCount - Progress.FoundCount;
            return missing > 0 ? $"The radio is broken. {missing} parts are missing" : "Repair the radio and call for help";
        }

        /// <summary>A player was long enough at the radio.</summary>
        public void Call(PlayerCharacter player)
        {
            if (Progress.Call()) player.MakeNoise(tuning.radioNoise);
        }

        /// <summary>Where to go now, for the map. Nobody knows where the parts are.</summary>
        public IEnumerable<Vector3> Goals
        {
            get
            {
                if (Progress.Stage == StoryStage.HoldOut || Progress.Stage == StoryStage.Landed) yield return Landing;
                if (Progress.Stage == StoryStage.FindParts && Progress.HasAllParts) yield return radio.transform.position;
            }
        }

        private void Show()
        {
            StoryStage stage = Progress.Stage;
            // The radio is of no more use after the call.
            SetActive(radio.gameObject, stage != StoryStage.None);
            radio.GetComponent<Collider>().enabled = stage == StoryStage.FindParts;
            SetActive(landing.gameObject, stage >= StoryStage.HoldOut);
            bool isNear = stage > StoryStage.HoldOut || (stage == StoryStage.HoldOut && Progress.SecondsLeft < ApproachSeconds);
            SetActive(helicopter.gameObject, isNear);
            if (isNear) Fly(stage);
        }

        private static void SetActive(GameObject target, bool isActive)
        {
            if (target.activeSelf != isActive) target.SetActive(isActive);
        }

        private void Fly(StoryStage stage)
        {
            if (stage == StoryStage.Rescued) sinceRescue += Time.deltaTime;
            // From 1 far away to 0 on the ground. Afterwards it goes back the same way, only faster.
            float away = stage == StoryStage.HoldOut ? Progress.SecondsLeft / ApproachSeconds
                : stage == StoryStage.Rescued ? Mathf.Clamp01(sinceRescue / ApproachSeconds * 2f) : 0f;
            // First down to the place, and only then to the ground.
            float distance = Mathf.SmoothStep(0f, 1f, (away - 0.25f) / 0.75f);
            float height = Mathf.SmoothStep(0f, 1f, away / 0.4f);
            helicopter.position = Landing + ComesFrom * distance + Vector3.up * (CruiseHeight * height);
            float pitch = 14f * Mathf.Sin(distance * Mathf.PI) * (stage == StoryStage.Rescued ? 1f : -0.6f);
            // Turns around while it goes up.
            float turned = stage == StoryStage.Rescued ? 180f * Mathf.SmoothStep(0f, 1f, away / 0.45f) : 0f;
            Quaternion turn = Quaternion.LookRotation(-ComesFrom) * Quaternion.Euler(0f, turned, 0f);
            helicopter.rotation = turn * Quaternion.Euler(pitch, 0f, 0f);
            rotor.localRotation = Quaternion.Euler(0f, Time.time * RotorSpeed % 360f, 0f);
            tailRotor.localRotation = Quaternion.Euler(Time.time * RotorSpeed * 1.4f % 360f, 0f, 0f);
        }
    }
}
