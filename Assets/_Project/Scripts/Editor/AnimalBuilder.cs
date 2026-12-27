using System;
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
        private static readonly Color Infected = new Color(0.36f, 0.42f, 0.3f);

        /// <summary>Adds what is missing and keeps what exists.</summary>
        internal static void CreateAnimals(PlayerConfig player, ItemConfig wood)
        {
            ItemConfig meat = Item("RawMeat", ("DisplayName", "Raw meat"), ("HungerRestored", 15f));
            ItemConfig cooked = Item("CookedMeat", ("DisplayName", "Cooked meat"), ("HungerRestored", 60f));
            AddRecipe(player, Recipe("CookedMeatRecipe", cooked, 2, (meat, 2), (wood, 1)));

            var brown = new Color(0.45f, 0.32f, 0.2f);
            var grey = new Color(0.36f, 0.36f, 0.38f);
            var dark = new Color(0.2f, 0.14f, 0.1f);
            var prefabs = new[]
            {
                Animal(Species.Deer, false, brown, ("Kind", (int)CreatureKind.Prey), ("MaxHealth", 60f),
                    ("MoveSpeed", 7.5f), ("DetectRange", 13f), ("ViewDegrees", 300f), ("SearchSeconds", 6f),
                    ("WanderSpeedFactor", 0.15f), ("Experience", 5), ("Meat", meat), ("MeatCount", 3), ("CorpseSeconds", 90f)),
                Animal(Species.Deer, true, Infected, ("MaxHealth", 90f), ("MoveSpeed", 3f), ("AttackDamage", 22f)),
                Animal(Species.Wolf, false, grey, ("Kind", (int)CreatureKind.Predator), ("MaxHealth", 60f),
                    ("MoveSpeed", 5.4f), ("DetectRange", 12f), ("ViewDegrees", 280f), ("AttackDamage", 14f),
                    ("WindupSeconds", 0.35f), ("RecoverSeconds", 0.9f), ("WanderSpeedFactor", 0.25f),
                    ("Experience", 15), ("Meat", meat), ("MeatCount", 1), ("CorpseSeconds", 90f)),
                Animal(Species.Wolf, true, Infected, ("MaxHealth", 85f), ("MoveSpeed", 4f), ("DetectRange", 18f),
                    ("AttackDamage", 24f), ("WindupSeconds", 0.35f), ("Experience", 25)),
                Animal(Species.Bear, false, dark, ("Kind", (int)CreatureKind.Predator), ("MaxHealth", 320f),
                    ("MoveSpeed", 5f), ("DetectRange", 9f), ("AttackDamage", 45f), ("AttackRange", 1.8f),
                    ("AttackReach", 2.4f), ("WindupSeconds", 0.7f), ("RecoverSeconds", 1.2f),
                    ("WanderSpeedFactor", 0.2f), ("Experience", 60), ("Meat", meat), ("MeatCount", 5), ("CorpseSeconds", 90f)),
                Animal(Species.Bear, true, Infected, ("MaxHealth", 600f), ("MoveSpeed", 2.2f), ("AttackDamage", 75f),
                    ("AttackRange", 1.8f), ("AttackReach", 2.5f), ("WindupSeconds", 0.8f), ("RecoverSeconds", 1.3f),
                    ("Experience", 90))
            };

            foreach (string file in new[] { "PrototypeSpawns", "TownSpawns" })
            {
                var spawns = LoadOrCreate<SpawnConfig>($"{Root}/Configs/{file}.asset");
                // The order is the number in network messages.
                Set(spawns, "animals", Array.ConvertAll(prefabs, prefab => (Object)prefab));
            }
        }

        /// <summary>Puts the homes into the open town, once.</summary>
        internal static void AddHomesToScene()
        {
            if (GameObject.Find("Animals") != null) return;

            Transform parent = new GameObject("Animals").transform;
            var spawner = GameObject.Find("Zombie Spawner").GetComponent<ZombieSpawner>();
            var session = GameObject.Find("Game Session").GetComponent<GameSession>();
            foreach ((Species species, Spot spot, int count) in new TownLayout().AnimalHomes)
            {
                var home = new GameObject($"{species} Home").AddComponent<AnimalHome>();
                home.transform.SetParent(parent, false);
                home.transform.position = new Vector3(spot.X, 0f, spot.Z);
                Set(home, "spawner", spawner);
                Set(home, "session", session);
                Set(home, "normal", AssetDatabase.LoadAssetAtPath<ZombieController>(PrefabPath(species, false)));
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

        private static ZombieController Animal(Species species, bool isInfected, Color color,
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
            Renderer trunk = CreateBody(species, body, CreateMaterial("Zombie", Color.white));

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
            Set(view, "bodyRenderer", trunk);
            var serialized = new SerializedObject(view);
            Property(serialized, "normal").colorValue = color;
            Property(serialized, "deadAngles").vector3Value = new Vector3(0f, 0f, 90f);
            // Only the infected turn red when they hunt.
            if (!isInfected) Property(serialized, "chasing").colorValue = color;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ZombieController>();
        }

        /// <summary>A body on four legs from simple shapes. Returns the part that shows the state.</summary>
        private static Renderer CreateBody(Species species, Transform body, Material coat)
        {
            // Length, height of the back, and thickness.
            Vector3 size = species == Species.Deer ? new Vector3(1.2f, 1.05f, 0.42f)
                : species == Species.Wolf ? new Vector3(1.05f, 0.72f, 0.34f)
                : new Vector3(1.6f, 1.15f, 0.8f);
            float thick = size.z;
            // Up into the body, so that no gap shows.
            float legs = size.y - thick * 0.6f;

            GameObject trunk = Shape(PrimitiveType.Capsule, body, "Trunk", new Vector3(0f, size.y - thick / 2f, 0f),
                new Vector3(thick, size.x / 2f, thick), coat, false);
            trunk.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            Material dark = CreateMaterial("AnimalDark", new Color(0.13f, 0.1f, 0.08f));
            foreach (float side in new[] { -1f, 1f })
            {
                foreach (float end in new[] { -1f, 1f })
                {
                    Shape(PrimitiveType.Cube, body, "Leg",
                        new Vector3(side * thick * 0.32f, legs / 2f, end * size.x * 0.33f),
                        new Vector3(thick * 0.24f, legs, thick * 0.26f), dark, false);
                }
            }

            float headHeight = species == Species.Deer ? size.y + 0.38f : size.y - thick * 0.15f;
            float headFront = size.x / 2f + (species == Species.Deer ? 0.12f : thick * 0.2f);
            float headSize = thick * (species == Species.Bear ? 0.55f : 0.7f);
            Shape(PrimitiveType.Sphere, body, "Head", new Vector3(0f, headHeight, headFront),
                new Vector3(headSize, headSize, headSize * 1.5f), dark, false);
            if (species != Species.Deer) return trunk.GetComponent<Renderer>();

            GameObject neck = Shape(PrimitiveType.Cube, body, "Neck", new Vector3(0f, size.y + 0.12f, size.x / 2f),
                new Vector3(0.15f, 0.6f, 0.17f), dark, false);
            neck.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                GameObject antler = Shape(PrimitiveType.Cube, body, "Antler",
                    new Vector3(side * 0.16f, headHeight + 0.28f, headFront - 0.06f),
                    new Vector3(0.04f, 0.45f, 0.04f), dark, false);
                antler.transform.localRotation = Quaternion.Euler(-12f, 0f, side * -28f);
            }

            return trunk.GetComponent<Renderer>();
        }
    }
}
