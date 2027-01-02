using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Core.Lan;
using ProjectZ.TownPlan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>Watches the player at this computer: fills the guide book, and leads through the first hours.</summary>
    public sealed class Tutor
    {
        private const float SecondsBetweenLooks = 0.25f;

        /// <summary>Metres from which a fight counts, also that of a friend.</summary>
        private const float FightRange = 18f;

        /// <summary>Places that the book tells about, with the metres around them.</summary>
        private static readonly (string Name, float X, float Z, float Radius)[] Places =
        {
            ("Plane", -67f, 138f, 45f), ("Ship", 262f, 108f, 45f), ("Bunker", -182f, 187f, 40f), ("Harbour", 215f, 0f, 55f), ("Villages", -205f, 0f, 60f), ("Villages", 0f, -178f, 60f),
            ("Industry", -20f, 322f, 100f), ("South town", -10f, -322f, 100f), ("Radar", 126f, -120f, 30f), ("Camp", -214f, -168f, 35f)
        };

        private readonly GameSession session;
        private readonly PlayerCharacter player;
        private readonly LocalPlayerInput input;
        private readonly List<string> news = new List<string>();
        private Scenario begun;
        private int shownStep = -1;
        private float thirstBefore, hungerBefore;
        private bool hasDrunk, hasEaten;
        private Vector3? house;
        private float untilLook;

        public Tutor(GameSession session, PlayerCharacter player, LocalPlayerInput input)
        {
            this.session = session;
            this.player = player;
            this.input = input;
        }

        /// <summary>Raised with the names of what was just written into the book.</summary>
        public event Action<IReadOnlyList<string>> Learned;

        /// <summary>Call often. It does not look every time.</summary>
        public void Tick(float deltaTime)
        {
            untilLook -= deltaTime;
            if (untilLook > 0f || input.ArrivalLeft > 0f || player.Health.IsDead) return;
            untilLook = SecondsBetweenLooks;
            Look();
            if (news.Count > 0) Learned?.Invoke(news);
            news.Clear();
            if (session.Scenario != null && !session.Scenario.IsOver) Lead(session.Scenario);
            (session.ScenarioGoal, session.ScenarioGoalName) = session.Scenario != null && !session.Scenario.IsOver ? FindGoal(session.Scenario.Current.Deed) : (null, "");
        }

        /// <summary>The name of a zombie, animal, weapon or item in the book: "AssaultRifleItem" is "Assault".</summary>
        public static string NameOf(string asset)
        {
            foreach (string extra in new[] { "Infected", "Zombie", "Animal", "Item", "Rifle" }) if (asset.Length > extra.Length) asset = asset.Replace(extra, "");
            return asset == "Standard" ? "Walker" : asset;
        }

        private void Learn(string thing, string title = null)
        {
            if (Knowledge.Learn(thing) && title != null) news.Add(title);
        }

        private void Look()
        {
            if (session.Spawner != null)
            {
                foreach (ZombieController one in session.Spawner.Spawned)
                {
                    string name = NameOf(one.Species);
                    if (Knowledge.Has(name) || (one.transform.position - player.transform.position).sqrMagnitude > FightRange * FightRange) continue;
                    bool isFought = one.Health.Current < one.Health.Max || one.Brain.State == ZombieState.Windup;
                    if (isFought && Sight.Sees(one.transform.position)) Learn(name, name);
                }
            }

            foreach (OwnedWeapon weapon in player.Weapons.Owned) if (weapon.Config != player.Weapons.Owned[0].Config) LearnThing(weapon.Config.name, weapon.Config.DisplayName, weapon.Config.Kind == WeaponKind.Melee && !weapon.Config.IsMotor);
            foreach (ItemStack<ItemConfig> slot in player.Inventory.Slots) if (slot.Item != null) LearnThing(slot.Item.name, slot.Item.DisplayName, slot.Item.Weapon != null && slot.Item.Weapon.Kind == WeaponKind.Melee && !slot.Item.Weapon.IsMotor);
            if (player.Car != null)
            {
                Learn(player.Car.Kind.ToString(), player.Car.Kind.ToString());
                Learn("Car");
            }

            for (int i = 0; i < Wounds.PartCount; i++)
            {
                Wound wound = player.Wounds[(BodyPart)i];
                if (wound.kind == WoundKind.Fracture) Learn("Fracture", "Broken bones");
                if (wound.infection > 0f || wound.kind == WoundKind.Bite) Learn("Infection", "Dirty wounds");
            }

            if (player.IsBleeding) Learn("Bleeding", "Bleeding");
            if (player.IsDown) Learn("Down", "On the ground");
            if (player.IsBurning) Learn("Fire", "Fire");
            if (player.Work == PlayerWork.Freeing) Learn("BearTrap", "Bear trap");
            if (session.Hordes > 0) Learn("Horde", "Hordes");
            if (session.Clock.IsNight) Learn("Night", "The night");
            if (session.Weather.Kind > WeatherKind.Cloudy) Learn(session.Weather.Kind.ToString(), $"Weather: {session.Weather.Kind}");
            if (!TownView.IsOpen) return;
            foreach ((string name, float x, float z, float radius) in Places)
            {
                if (Vector2.Distance(new Vector2(x, z), new Vector2(player.transform.position.x, player.transform.position.z)) < radius) Learn(name, name);
            }
        }

        private void LearnThing(string asset, string title, bool isBlade)
        {
            string name = NameOf(asset);
            Learn(name, title);
            if (isBlade) Learn("Blade");
            if (name == "Molotov" || name == "Liquor") Learn("Fire", "Fire");
        }

        private void Lead(Scenario scenario)
        {
            if (begun != scenario || shownStep != scenario.Index) Begin(scenario);
            // Something in the bag only counts when it is swallowed.
            hasDrunk |= player.Thirst.Current > thirstBefore + 2f;
            hasEaten |= player.Hunger.Current > hungerBefore + 2f;
            thirstBefore = player.Thirst.Current;
            hungerBefore = player.Hunger.Current;
            scenario.Advance(IsDone);
        }

        private void Begin(Scenario scenario)
        {
            begun = scenario;
            shownStep = scenario.Index;
            // Chosen once, or it would move along with the player.
            house ??= FindHouse();
            // Whoever comes along for the lesson. Guests fight the one of the host.
            if (scenario.Current.Deed != Deed.Kills || session.Kills > 0 || session.IsReplica || session.Spawner == null) return;
            const float distance = 13f;
            Vector3 way = OriginOf(scenario.Kind) - player.transform.position;
            way.y = 0f;
            session.Spawner.SendOne(player.transform.position + (way.sqrMagnitude > 1f ? way.normalized : Vector3.forward) * distance, player.transform.position);
        }

        private bool IsDone(Deed deed)
        {
            switch (deed)
            {
                case Deed.OpensGuide: return input.Panel == GamePanel.Book;
                case Deed.OpensMap: return input.Panel == GamePanel.Map;
                case Deed.TakesWeapon: return player.Weapons.Owned.Count > 1 || player.Inventory.Slots.Any(slot => slot.Item != null && slot.Item.Weapon != null);
                case Deed.FindsBetterWeapon:
                    return player.Weapons.Owned.Skip(1).Any(weapon => !IsFirst(weapon.Config)) || player.Inventory.Slots.Any(slot => slot.Item != null && slot.Item.Weapon != null && !IsFirst(slot.Item.Weapon));
                case Deed.TreatsWound:
                    return !player.Wounds.HasAny || Enumerable.Range(0, Wounds.PartCount).Select(i => player.Wounds[(BodyPart)i]).Any(wound => wound.isBandaged || wound.isSplinted || wound.isDisinfected);
                case Deed.Kills: return session.Kills > 0;
                case Deed.MakesBag: return player.BagName != "Pockets";
                case Deed.Drinks: return hasDrunk;
                case Deed.Eats: return hasEaten;
                case Deed.Dries: return !player.Heat.IsWet;
                case Deed.Leaves: return Vector3.Distance(player.transform.position, OriginOf(ArrivalKind.Bunker)) > 50f;
                case Deed.ReachesHouse: return house == null || Vector3.Distance(player.transform.position, house.Value) < 14f;
                // By day nobody can sleep, so it only has to be found.
                default: return player.IsSleeping || player.ReachableLoot is Bed;
            }
        }

        /// <summary>Where the arrow points, and what stands below it. Null when there is only a key to press.</summary>
        private (Vector3?, string) FindGoal(Deed deed)
        {
            switch (deed)
            {
                case Deed.TakesWeapon: return NearestDrop(item => item.Weapon != null);
                case Deed.TreatsWound: return Has(item => item.Treats != Treatment.None) ? (null, "") : NearestDrop(item => item.Treats != Treatment.None);
                case Deed.Kills: return NearestZombie();
                case Deed.MakesBag: return player.Inventory.Slots.Where(slot => slot.Item != null && slot.Item.name == "Cloth").Sum(slot => slot.Count) >= ClothForBag ? (null, "") : NearestBox();
                case Deed.Drinks: return Has(item => item.ThirstRestored > 0f) ? (null, "") : NearestBox();
                case Deed.Eats: return Has(item => item.HungerRestored > 0f) ? (null, "") : NearestBox();
                case Deed.ReachesHouse: return (house, "House");
                case Deed.FindsBed: return NearestBed();
                default: return (null, "");
            }
        }

        private const int ClothForBag = 3;

        private bool Has(Func<ItemConfig, bool> isWanted) => player.Inventory.Slots.Any(slot => slot.Item != null && isWanted(slot.Item));

        private (Vector3?, string) NearestDrop(Func<ItemConfig, bool> isWanted)
        {
            const float far = 40f;
            DroppedItem best = player.Drops == null ? null : Nearest(player.Drops.Items.Where(drop => drop != null && isWanted(drop.Item)), far);
            return best == null ? (null, "") : (best.transform.position, best.Item.DisplayName);
        }

        private (Vector3?, string) NearestZombie()
        {
            const float far = 60f;
            ZombieController best = session.Spawner == null ? null : Nearest(session.Spawner.Spawned.Where(one => !one.Health.IsDead && !one.IsAnimal), far);
            return best == null ? (null, "") : (best.transform.position, "Strike!");
        }

        // There are thousands, so they are only looked up once, and the chosen one stays until it is empty.
        private LootContainer[] boxes;
        private LootContainer box;
        private Bed[] beds;

        private (Vector3?, string) NearestBox()
        {
            boxes ??= ArenaNavMesh.World.GetComponentsInChildren<LootContainer>();
            if (box == null || box.IsEmpty) box = Nearest(boxes.Where(one => !one.IsEmpty && Mathf.Abs(one.transform.position.y - player.transform.position.y) < 2f), float.PositiveInfinity);
            return box == null ? (null, "") : (box.transform.position, "Search");
        }

        private (Vector3?, string) NearestBed()
        {
            beds ??= ArenaNavMesh.World.GetComponentsInChildren<Bed>();
            Bed best = Nearest(beds, float.PositiveInfinity);
            return best == null ? (null, "") : (best.transform.position, "Bed");
        }

        private T Nearest<T>(IEnumerable<T> all, float range) where T : Component
        {
            T best = null;
            float nearest = range * range;
            foreach (T one in all)
            {
                float distance = (one.transform.position - player.transform.position).sqrMagnitude;
                if (distance >= nearest) continue;
                nearest = distance;
                best = one;
            }

            return best;
        }

        private static bool IsFirst(WeaponConfig weapon) => weapon.name == "Extinguisher";

        private static Vector3 OriginOf(ArrivalKind kind)
        {
            Spot origin = TownView.Layout.Arrivals.First(one => one.Kind == kind).Origin;
            return new Vector3(origin.X, TownView.GroundAt(origin.X, origin.Z), origin.Z);
        }

        /// <summary>The nearest one to where the player stands, but not one at the doorstep.</summary>
        private Vector3? FindHouse()
        {
            const float nearest = 25f;
            Vector3? best = null;
            foreach ((Place place, Spot spot) in TownView.Layout.Loot)
            {
                var there = new Vector3(spot.X, TownView.GroundAt(spot.X, spot.Z), spot.Z);
                float distance = Vector3.Distance(there, player.transform.position);
                if (place == Place.Home && spot.Y < 2f && distance > nearest && (best == null || distance < Vector3.Distance(best.Value, player.transform.position))) best = there;
            }

            return best;
        }
    }
}
