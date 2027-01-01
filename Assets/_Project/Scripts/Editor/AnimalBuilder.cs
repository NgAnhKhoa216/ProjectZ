using ProjectZ.TownPlan;
using System;
using System.Linq;
using ProjectZ.Gameplay;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using static ProjectZ.Editor.PrototypeSetup;
using Object = UnityEngine.Object;

namespace ProjectZ.Editor
{
    /// <summary>Creates the animals, their meat, and the places where they live.</summary>
    internal static class AnimalBuilder
    {
        /// <summary>Adds what is missing and keeps what exists.</summary>
        internal static void CreateAnimals(PlayerConfig player, ItemConfig wood)
        {
            ItemConfig meat = Item("RawMeat", ("DisplayName", "Raw meat"), ("HungerRestored", 15f));
            ItemConfig cooked = Item("CookedMeat", ("DisplayName", "Cooked meat"), ("HungerRestored", 60f));
            AddRecipe(player, Recipe("CookedMeatRecipe", cooked, 2, (meat, 2), (wood, 1)));

            var prefabs = new[]
            {
                Animal(Species.Deer, false, ("Kind", (int)CreatureKind.Prey), ("MaxHealth", 60f),
                    ("MoveSpeed", 7.5f), ("DetectRange", 13f), ("ViewDegrees", 300f), ("SearchSeconds", 6f),
                    ("WanderSpeedFactor", 0.15f), ("Experience", 5), ("Meat", meat), ("MeatCount", 3), ("CorpseSeconds", 90f)),
                Animal(Species.Deer, true, ("MaxHealth", 90f), ("MoveSpeed", 3f), ("AttackDamage", 22f)),
                Animal(Species.Wolf, false, ("Kind", (int)CreatureKind.Predator), ("MaxHealth", 60f),
                    ("MoveSpeed", 5.4f), ("DetectRange", 12f), ("ViewDegrees", 280f), ("AttackDamage", 14f),
                    ("WindupSeconds", 0.35f), ("RecoverSeconds", 0.9f), ("WanderSpeedFactor", 0.25f),
                    ("Experience", 15), ("Meat", meat), ("MeatCount", 1), ("CorpseSeconds", 90f)),
                Animal(Species.Wolf, true, ("MaxHealth", 85f), ("MoveSpeed", 4f), ("DetectRange", 18f),
                    ("AttackDamage", 24f), ("WindupSeconds", 0.35f), ("Experience", 25)),
                Animal(Species.Bear, false, ("Kind", (int)CreatureKind.Predator), ("MaxHealth", 320f),
                    ("MoveSpeed", 5f), ("DetectRange", 9f), ("AttackDamage", 45f), ("AttackRange", 1.8f),
                    ("AttackReach", 2.4f), ("WindupSeconds", 0.7f), ("RecoverSeconds", 1.2f),
                    ("WanderSpeedFactor", 0.2f), ("Experience", 60), ("Meat", meat), ("MeatCount", 5), ("CorpseSeconds", 90f)),
                Animal(Species.Bear, true, ("MaxHealth", 600f), ("MoveSpeed", 2.2f), ("AttackDamage", 75f),
                    ("AttackRange", 1.8f), ("AttackReach", 2.5f), ("WindupSeconds", 0.8f), ("RecoverSeconds", 1.3f),
                    ("Experience", 90)),
                Animal(Species.Boar, false, ("Kind", (int)CreatureKind.Predator), ("MaxHealth", 140f), ("MoveSpeed", 4.2f), ("DetectRange", 9f), ("ViewDegrees", 240f),
                    ("AttackDamage", 20f), ("WindupSeconds", 0.45f), ("RecoverSeconds", 1f), ("WanderSpeedFactor", 0.2f), ("ChargeRange", 13f), ("ChargeSpeed", 9f),
                    ("Experience", 25), ("Meat", meat), ("MeatCount", 3), ("CorpseSeconds", 90f)),
                // Fast and silent, but it does not take much.
                Animal(Species.Leopard, false, ("Kind", (int)CreatureKind.Predator), ("MaxHealth", 75f), ("MoveSpeed", 8.5f), ("DetectRange", 15f), ("ViewDegrees", 300f),
                    ("AttackDamage", 24f), ("WindupSeconds", 0.3f), ("RecoverSeconds", 1.1f), ("WanderSpeedFactor", 0.16f), ("IsSilent", true),
                    ("Experience", 35), ("Meat", meat), ("MeatCount", 2), ("CorpseSeconds", 90f)),
                // Only bites whoever comes too near.
                Animal(Species.Snake, false, ("Kind", (int)CreatureKind.Predator), ("MaxHealth", 18f), ("MoveSpeed", 1.7f), ("DetectRange", 3.4f), ("ViewDegrees", 360f),
                    ("LoseTargetSeconds", 1.5f), ("SearchSeconds", 2f), ("AttackDamage", 6f), ("AttackRange", 1.2f), ("AttackReach", 1.6f), ("WindupSeconds", 0.55f), ("RecoverSeconds", 1.6f),
                    ("WanderSpeedFactor", 0.3f), ("WanderRadius", 4f), ("IsVenomous", true), ("Experience", 10), ("Meat", meat), ("MeatCount", 1), ("CorpseSeconds", 60f)),
                Animal(Species.Rabbit, false, ("Kind", (int)CreatureKind.Prey), ("MaxHealth", 12f), ("MoveSpeed", 6.5f), ("DetectRange", 9f), ("ViewDegrees", 320f), ("SearchSeconds", 4f),
                    ("WanderSpeedFactor", 0.14f), ("Experience", 2), ("Meat", meat), ("MeatCount", 1), ("CorpseSeconds", 60f))
            };

            foreach (string file in new[] { "PrototypeSpawns", "TownSpawns" })
            {
                var spawns = LoadOrCreate<SpawnConfig>($"{Root}/Configs/{file}.asset");
                // The order is the number in network messages.
                Set(spawns, "animals", Array.ConvertAll(prefabs, prefab => (Object)prefab));
            }
        }

        /// <summary>Puts the homes into the open town that are not there yet.</summary>
        internal static void AddHomesToScene()
        {
            GameObject existing = GameObject.Find("Animals");
            Transform parent = existing != null ? existing.transform : new GameObject("Animals").transform;
            var spawner = GameObject.Find("Zombie Spawner").GetComponent<ZombieSpawner>();
            var session = GameObject.Find("Game Session").GetComponent<GameSession>();
            foreach ((Species species, Spot spot, int count) in new TownLayout().AnimalHomes)
            {
                // Those of an older town stay as they are.
                if (parent.Cast<Transform>().Any(old => old.name.StartsWith(species.ToString()) && Vector3.Distance(old.position, new Vector3(spot.X, old.position.y, spot.Z)) < 1f)) continue;
                var home = new GameObject($"{species} Home").AddComponent<AnimalHome>();
                home.transform.SetParent(parent, false);
                home.transform.position = new Vector3(spot.X, TownView.Layout.GroundAt(spot.X, spot.Z), spot.Z);
                Set(home, "spawner", spawner);
                Set(home, "session", session);
                Set(home, "normal", AssetDatabase.LoadAssetAtPath<ZombieController>(PrefabPath(species, false)));
                // Null for most. Only wolves and bears get infected.
                Set(home, "infected", AssetDatabase.LoadAssetAtPath<ZombieController>(PrefabPath(species, true)));
                var serialized = new SerializedObject(home);
                Property(serialized, "count").intValue = count;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static string NameOf(Species species, bool isInfected) =>
            isInfected ? $"Infected{species}" : species.ToString();

        private static string PrefabPath(Species species, bool isInfected) =>
            $"{Root}/Prefabs/{NameOf(species, isInfected)}.prefab";

        private static ZombieController Animal(Species species, bool isInfected,
            params (string Name, object Value)[] values)
        {
            string name = NameOf(species, isInfected);
            var config = LoadOrCreate<ZombieConfig>($"{Root}/Configs/{name}Animal.asset", values);
            string path = PrefabPath(species, isInfected);
            var existing = AssetDatabase.LoadAssetAtPath<ZombieController>(path);
            if (existing != null) return existing;

            var root = new GameObject(name) { layer = CharacterLayer };
            // Higher than most animals, because shots fly at chest height.
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = Vector3.up * 0.8f;
            capsule.height = 1.6f;
            capsule.radius = species == Species.Bear ? 0.65f : 0.45f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.45f;
            agent.height = 1.6f;
            agent.angularSpeed = 540f;
            agent.acceleration = 25f;

            Transform body = Child(root.transform, "Body", Vector3.zero);

            if (!isInfected)
            {
                Transform meat = Child(root.transform, "Meat", Vector3.up * 0.5f);
                var reach = meat.gameObject.AddComponent<BoxCollider>();
                reach.isTrigger = true;
                reach.size = new Vector3(1.6f, 1f, 1.6f);
                meat.gameObject.AddComponent<Carcass>();
            }

            var controller = root.AddComponent<ZombieController>();
            Set(controller, "config", config);
            Set(controller, "eyes", Child(root.transform, "Eyes", Vector3.up * 1.1f));
            var view = root.AddComponent<ZombieView>();
            Set(view, "body", body);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ZombieController>();
        }
    }
}
