using System;
using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using ProjectZ.TownPlan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Everything that players built: checks and carries out build orders, and runs the traps. In co-op
    /// only the host does that, and guests get the result through Mirror.
    /// </summary>
    public sealed class StructureManager : MonoBehaviour
    {
        /// <summary>Directions a piece can face.</summary>
        public const int Turns = 8;

        private const float DegreesPerTurn = 360f / Turns;
        private const float GridSize = 0.5f;
        private const float MaxHeightDifference = 2.5f;

        /// <summary>Lets a barricade touch the walls beside a door without counting as overlapping.</summary>
        private const float Tolerance = 0.08f;

        /// <summary>Starts the overlap check above the ground, which would always be hit.</summary>
        private const float GroundClearance = 0.1f;

        /// <summary>Built in. All characters are on it.</summary>
        private const int IgnoreRaycastLayer = 2;

        [SerializeField] private GameSession session;
        [SerializeField] private StructureConfig[] types = Array.Empty<StructureConfig>();
        [SerializeField, Min(0.5f)] private float buildRange = 3.5f;

        [Tooltip("Part of the cost that taking down an undamaged structure gives back.")]
        [SerializeField, Range(0f, 1f)] private float refundShare = 0.5f;

        [Tooltip("Metres at which zombies hear a door, and one that is moved crouching or walking slowly.")]
        [SerializeField, Min(0f)] private float doorNoise = 9f;
        [SerializeField, Min(0f)] private float quietDoorNoise = 1.5f;

        [Tooltip("Health that a campfire loses per second, and on top of that in heavy rain without a roof.")]
        [SerializeField, Min(0f)] private float burning = 1f;
        [SerializeField, Min(0f)] private float burningInRain = 5f;

        [Tooltip("Where doors are when the game starts.")]
        [SerializeField] private Transform[] doorPoints = Array.Empty<Transform>();

        private readonly List<Structure> structures = new List<Structure>();
        private readonly Dictionary<Structure, float> untilTrapHit = new Dictionary<Structure, float>();
        private readonly Collider[] found = new Collider[32];
        private ushort lastId;
        private bool isReplica;
        private bool wasMirrored;
        private List<StructureSave> saved;
        private float savedTownSize;

        /// <summary>Raised with the place when something was built or repaired.</summary>
        public event Action<Vector3> Worked;

        /// <summary>Raised with the place when something was hit.</summary>
        public event Action<Vector3> Hit;

        /// <summary>Raised with the place when something broke. Not when it was taken down.</summary>
        public event Action<Vector3> Broke;

        /// <summary>Raised when a door moved.</summary>
        public event Action<Door> DoorMoved;

        public IReadOnlyList<StructureConfig> Types => types;
        public IReadOnlyList<Structure> Structures => structures;

        /// <summary>Goes up with every change, so that the host knows when to tell the guests.</summary>
        public int Version { get; private set; }

        // Teammates have been added by now.
        private void Start()
        {
            foreach (PlayerCharacter player in session.Players) player.Structures = this;
            if (isReplica) return;
            if (saved != null)
            {
                foreach (StructureSave save in saved) CreateSaved(save);
            }

            int type = Array.FindIndex(types, config => config.Prefab.GetComponent<Door>() != null);
            foreach (Transform point in doorPoints)
            {
                // The town has grown since then, and the new part needs its doors.
                bool isOutside = Mathf.Max(Mathf.Abs(point.position.x), Mathf.Abs(point.position.z)) > savedTownSize;
                if (saved != null && !isOutside) continue;
                byte turn = (byte)(Mathf.RoundToInt(point.eulerAngles.y / DegreesPerTurn) % Turns);
                Create(++lastId, (byte)type, point.position.x, point.position.z, turn);
            }

            // Hunters left theirs in the woods, before all this.
            int trap = Array.FindIndex(types, config => config.HoldSeconds > 0f);
            if ((saved == null || savedTownSize <= 0f) && trap >= 0 && doorPoints.Length > 0)
            {
                foreach (Spot spot in TownView.Layout.BearTraps) Create(++lastId, (byte)trap, spot.X, spot.Z, (byte)(lastId % Turns));
            }

            Version++;
        }

        private void Update()
        {
            if (isReplica || session.IsOver) return;
            for (int i = structures.Count - 1; i >= 0; i--)
            {
                // A trap can make a zombie burst, which can destroy several structures at once.
                if (i < structures.Count && structures[i].Config.IsTrap) RunTrap(structures[i]);
            }

            for (int i = structures.Count - 1; i >= 0; i--)
            {
                if (structures[i].IsFire) Burn(structures[i]);
            }
        }

        internal static Vector3 OnGround(float x, float z) => new Vector3(x, TownView.GroundAt(x, z), z);

        public static float Snap(float value) => Mathf.Round(value / GridSize) * GridSize;

        /// <summary>Whether this player could build it there. Does not look at the cost.</summary>
        public bool CanPlace(PlayerCharacter builder, byte type, float x, float z, byte turn)
        {
            if (type >= types.Length || structures.Count >= GameMessages.MaxStructures) return false;

            Vector3 place = OnGround(Snap(x), Snap(z));
            if (!IsInRange(builder, place)) return false;

            Vector3 size = types[type].Size;
            var half = new Vector3(size.x / 2f - Tolerance, (size.y - GroundClearance) / 2f, size.z / 2f - Tolerance);
            // On a hill its upper side is lower than the ground there.
            float slope = TownLayout.SteepestGround * Mathf.Max(half.x, half.z), rise = TownView.IsLevelAt(place, Mathf.Max(half.x, half.z)) ? 0f : slope;
            Vector3 center = place + Vector3.up * (GroundClearance + rise + half.y);
            Quaternion rotation = RotationOf(turn);

            // Triggers count, because traps are triggers. All layers: nobody may be walled in.
            bool isTaken = Physics.CheckBox(center, half, rotation, Physics.AllLayers, QueryTriggerInteraction.Collide);
            if (isTaken) return false;

            // Not through a wall.
            return !Physics.Linecast(builder.ShotOrigin, center, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
        }

        /// <summary>The structure at a point on the ground that this player can reach, or null.</summary>
        public Structure FindAt(PlayerCharacter builder, Vector3 point)
        {
            foreach (Structure structure in structures)
            {
                Vector3 local = structure.transform.InverseTransformPoint(point);
                Vector3 size = structure.Config.Size;
                // A thin wall is hard to point at, so its edge reaches a little further.
                if (Mathf.Abs(local.x) > size.x / 2f || Mathf.Abs(local.z) > Mathf.Max(size.z / 2f, 0.4f)) continue;
                if (IsInRange(builder, structure.transform.position)) return structure;
            }

            return null;
        }

        /// <summary>Checks an order and carries it out. Ignores one that is not allowed.</summary>
        public void Execute(PlayerCharacter builder, in BuildOrder order)
        {
            if (order.Action == BuildAction.Place)
            {
                if (!CanPlace(builder, order.Type, order.X, order.Z, order.Turn)) return;
                if (!types[order.Type].TryPay(builder.Inventory)) return;
                Structure placed = Create(++lastId, order.Type, Snap(order.X), Snap(order.Z), order.Turn);
                Worked?.Invoke(placed.transform.position);
                Version++;
                return;
            }

            ushort target = order.Target;
            Structure structure = structures.Find(other => other.Id == target);
            if (structure == null || !IsInRange(builder, structure.transform.position)) return;
            if (order.Action == BuildAction.Repair) Repair(builder, structure);
            else if (order.Action == BuildAction.TakeDown) TakeDown(builder, structure);
        }

        /// <summary>A zombie or wear damaged it.</summary>
        public void Damage(Structure structure, float amount)
        {
            if (!structure.Health.TakeDamage(amount)) return;
            Version++;
            Vector3 position = structure.transform.position;
            if (structure.Health.IsDead)
            {
                Remove(structure);
                Broke?.Invoke(position);
            }
            else
            {
                structure.Paint();
                Hit?.Invoke(position);
            }
        }

        /// <summary>From now on it only shows what the host reports. Call before its Start.</summary>
        public void BecomeReplica() => isReplica = true;

        /// <summary>Copies the host's structures.</summary>
        public void Mirror(IReadOnlyList<StructureState> states)
        {
            var kept = new HashSet<ushort>();
            foreach (StructureState state in states) kept.Add(state.Id);
            for (int i = structures.Count - 1; i >= 0; i--)
            {
                Structure structure = structures[i];
                if (kept.Contains(structure.Id)) continue;

                // The host does not say why it is gone. A damaged one most likely broke.
                Vector3 position = structure.transform.position;
                bool wasDamaged = structure.Health.Current < structure.Health.Max && !structure.IsFire;
                Remove(structure);
                if (wasDamaged) Broke?.Invoke(position);
            }

            var known = new Dictionary<ushort, Structure>();
            foreach (Structure structure in structures) known[structure.Id] = structure;
            foreach (StructureState state in states)
            {
                if (state.Type >= types.Length) continue;
                bool isNew = !known.TryGetValue(state.Id, out Structure structure);
                if (isNew) structure = Create(state.Id, state.Type, state.X, state.Z, state.Turn);

                float before = structure.Health.Current;
                structure.Health.Mirror(state.Health * structure.Health.Max, structure.Health.Max);
                structure.Paint();
                if (structure.TryGetComponent(out Door door) && door.IsOpen != state.IsOpen)
                {
                    door.SetOpen(state.IsOpen, state.IsQuiet);
                    if (!isNew) DoorMoved?.Invoke(door);
                }

                // The doors of the town are there from the start, without a sound.
                if (isNew && !wasMirrored) continue;
                if (isNew || structure.Health.Current > before) Worked?.Invoke(structure.transform.position);
                else if (structure.Health.Current < before && !structure.IsFire) Hit?.Invoke(structure.transform.position);
            }

            wasMirrored = true;
        }

        public List<StructureSave> Describe()
        {
            var saves = new List<StructureSave>();
            foreach (Structure structure in structures)
            {
                Vector3 position = structure.transform.position;
                saves.Add(new StructureSave
                {
                    type = structure.Type, x = position.x, z = position.z, turn = structure.Turn,
                    isOpen = structure.TryGetComponent(out Door door) && door.IsOpen,
                    health = structure.Health.Current / structure.Health.Max,
                    contents = structure.TryGetComponent(out Storage box) ? box.Describe(session.Catalog) : null
                });
            }

            return saves;
        }

        /// <summary>Puts these up instead of the doors of a new town. Call before its Start.</summary>
        /// <param name="structuresToCreate">From the saved game.</param>
        /// <param name="townSize">How far the town went in each direction when it was saved. 0 when all of it is new.</param>
        public void Restore(List<StructureSave> structuresToCreate, float townSize)
        {
            saved = structuresToCreate;
            savedTownSize = townSize;
        }

        /// <summary>Whether this number in the list of what can be built is a door.</summary>
        public bool IsDoor(int type) => type < types.Length && types[type].Prefab.GetComponent<Door>() != null;

        private void CreateSaved(in StructureSave save)
        {
            if (save.type >= types.Length || !(save.health > 0f)) return;
            Structure structure = Create(++lastId, save.type, save.x, save.z, save.turn);
            structure.Health.Mirror(Mathf.Min(1f, save.health) * structure.Health.Max, structure.Health.Max);
            structure.Paint();
            if (save.isOpen && structure.TryGetComponent(out Door door)) door.SetOpen(true, false);
            if (structure.TryGetComponent(out Storage box)) box.Restore(save.contents, session.Catalog);
        }

        public static Quaternion RotationOf(byte turn) => Quaternion.Euler(0f, turn * DegreesPerTurn, 0f);

        private bool IsInRange(PlayerCharacter builder, Vector3 place)
        {
            Vector3 offset = place - builder.transform.position;
            // Not from another floor.
            if (Mathf.Abs(offset.y) > MaxHeightDifference) return false;
            offset.y = 0f;
            return offset.magnitude <= buildRange;
        }

        private Structure Create(ushort id, byte type, float x, float z, byte turn)
        {
            Structure structure = Instantiate(
                types[type].Prefab, OnGround(x, z), RotationOf(turn), transform);
            structure.Initialize(id, type, types[type], turn);
            structures.Add(structure);
            if (!structure.TryGetComponent(out Door door)) return structure;
            door.Used += player => Move(structure, door, player);
            door.Struck += amount => Damage(structure, amount);
            return structure;
        }

        private void Move(Structure structure, Door door, PlayerCharacter player)
        {
            // An inner door is narrower than what its kind says.
            Vector3 size = structure.GetComponent<BoxCollider>().size;
            var half = new Vector3(size.x / 2f, size.y / 2f - GroundClearance, size.z / 2f);
            // It would close on somebody.
            if (door.IsOpen && Physics.CheckBox(structure.transform.position + Vector3.up * size.y / 2f, half,
                    structure.transform.rotation, 1 << IgnoreRaycastLayer, QueryTriggerInteraction.Ignore)) return;
            door.SetOpen(!door.IsOpen, player.IsCareful);
            player.MakeNoise(player.IsCareful ? quietDoorNoise : doorNoise);
            Version++;
            DoorMoved?.Invoke(door);
            if (door.IsOpen) Surprise(door, player);
        }

        /// <summary>Whoever stood right behind it does not have to look for the player.</summary>
        private void Surprise(Door door, PlayerCharacter player)
        {
            const float behind = 3f;
            foreach (ZombieController zombie in session.Spawner.Spawned)
            {
                if (zombie.Kind == CreatureKind.Zombie && zombie.IsUnaware && Vector3.Distance(zombie.transform.position, door.transform.position) < behind) zombie.Startle(player.transform.position);
            }
        }

        private void Remove(Structure structure)
        {
            structures.Remove(structure);
            untilTrapHit.Remove(structure);
            if (structure.TryGetComponent(out Storage box)) Spill(box);
            Destroy(structure.gameObject);
        }

        /// <summary>What was in a box lies on the ground afterwards. On a guest's computer it is always empty.</summary>
        private void Spill(Storage box)
        {
            DroppedItems drops = session.Players[0].Drops;
            foreach (ItemStack<ItemConfig> slot in box.Items.Slots)
            {
                if (slot.IsEmpty || drops == null) continue;
                Vector2 aside = UnityEngine.Random.insideUnitCircle * 0.6f;
                drops.Restore(slot.Item, slot.Count, box.transform.position + new Vector3(aside.x, 0f, aside.y));
            }
        }

        /// <summary>Uses up its wood without a sound. Guests hear of it in steps.</summary>
        private void Burn(Structure fire)
        {
            const float step = 0.05f;
            bool hasRoof = BuildingRoof.AreaAround(fire.transform.position) > 0f;
            float speed = burning + (hasRoof ? 0f : burningInRain * session.Weather.Rain);
            int before = Mathf.CeilToInt(fire.Health.Current / fire.Health.Max / step);
            fire.Health.TakeDamage(speed * Time.deltaTime * session.TimeFactor);
            if (fire.Health.IsDead) Remove(fire);
            else if (Mathf.CeilToInt(fire.Health.Current / fire.Health.Max / step) == before) return;
            else fire.Paint();
            Version++;
        }

        /// <summary>Puts more wood on a fire.</summary>
        public void Stoke(PlayerCharacter player, Structure fire)
        {
            if (player.Inventory.Count(fire.Config.RepairItem) == 0) player.Notice(PlayerNotice.NoWood);
            else Repair(player, fire);
        }

        private void Repair(PlayerCharacter builder, Structure structure)
        {
            StructureConfig config = structure.Config;
            if (structure.Health.Current >= structure.Health.Max) return;
            if (config.RepairItem == null || builder.Inventory.Take(config.RepairItem, 1) == 0) return;

            structure.Health.Heal(structure.Health.Max * config.RepairShare);
            structure.Paint();
            Version++;
            Worked?.Invoke(structure.transform.position);
        }

        private void TakeDown(PlayerCharacter builder, Structure structure)
        {
            float share = refundShare * structure.Health.Current / structure.Health.Max;
            foreach (RecipeConfig.Ingredient part in structure.Config.Cost)
            {
                // What does not fit in the bag is lost.
                builder.Inventory.Add(part.item, Mathf.FloorToInt(part.count * share));
            }

            Vector3 position = structure.transform.position;
            Remove(structure);
            Version++;
            Worked?.Invoke(position);
        }

        private void RunTrap(Structure trap)
        {
            untilTrapHit.TryGetValue(trap, out float left);
            left -= Time.deltaTime;
            if (left > 0f)
            {
                untilTrapHit[trap] = left;
                return;
            }

            untilTrapHit[trap] = trap.Config.SecondsBetweenTrapHits;
            Vector3 size = trap.Config.Size;
            int count = Physics.OverlapBoxNonAlloc(trap.transform.position + Vector3.up * 0.5f,
                new Vector3(size.x / 2f, 0.5f, size.z / 2f), found, trap.transform.rotation, Physics.AllLayers,
                QueryTriggerInteraction.Ignore);
            int hurt = 0;
            for (int i = 0; i < count; i++)
            {
                var zombie = found[i].GetComponentInParent<ZombieController>();
                // Straight to its health: a trap does not tell the zombie where the players are.
                if (zombie != null && zombie.Health.TakeDamage(trap.Config.TrapDamage))
                {
                    hurt++;
                    if (trap.Config.HoldSeconds > 0f) zombie.Stagger(Vector3.zero, trap.Config.HoldSeconds);
                }

                if (trap.Config.HoldSeconds <= 0f || !found[i].TryGetComponent(out PlayerCharacter player) || player.Health.IsDead) continue;
                if (player.StepIntoTrap(trap.transform.position, trap.Config.TrapDamage * 0.5f)) hurt++;
            }

            if (hurt > 0) Damage(trap, trap.Config.TrapWear * hurt);
        }
    }
}
