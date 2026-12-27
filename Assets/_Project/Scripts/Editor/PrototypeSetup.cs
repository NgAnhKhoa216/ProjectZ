using System;
using ProjectZ.Gameplay;
using ProjectZ.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace ProjectZ.Editor
{
    /// <summary>
    /// Creates the assets only the editor can write: URP settings, configs, zombie prefab and scene.
    /// Safe to run again after an update: it adds what is missing and keeps what exists.
    /// </summary>
    public static class PrototypeSetup
    {
        public const string ScenePath = Root + "/Scenes/Prototype.unity";

        private const string Root = "Assets/_Project";
        private const int CharacterLayer = 2; // Built-in "Ignore Raycast": zombie sight checks skip it.

        [MenuItem("Project Z/Set Up Prototype")]
        public static void Run()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (string folder in new[] { "Settings", "Configs", "Materials", "Prefabs", "Scenes" })
            {
                if (!AssetDatabase.IsValidFolder($"{Root}/{folder}")) AssetDatabase.CreateFolder(Root, folder);
            }

            ConfigurePlayer();
            ConfigureUrp();
            LoadOrCreateZombiePrefab();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) CreateScene();
            LoadOrCreateLoot();
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(ScenePath);
            AddLootToScene();
            Debug.Log("Project Z: prototype is set up. If input does not respond, restart the editor once.");
        }

        private static void ConfigurePlayer()
        {
            PlayerSettings.productName = "Project Z";
            PlayerSettings.colorSpace = ColorSpace.Linear;

            // No public API for this one. 1 = Input System package only; takes effect after a restart.
            var settings = new SerializedObject(
                AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            Property(settings, "activeInputHandler").intValue = 1;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureUrp()
        {
            string path = $"{Root}/Settings/UrpAsset.asset";
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (urp == null)
            {
                var renderer = LoadOrCreate<UniversalRendererData>($"{Root}/Settings/UrpRenderer.asset");
                urp = UniversalRenderPipelineAsset.Create(renderer);
                urp.shadowDistance = 45f;
                AssetDatabase.CreateAsset(urp, path);

                // The flashlight needs this, or it shines through walls.
                var serialized = new SerializedObject(urp);
                Property(serialized, "m_AdditionalLightShadowsSupported").boolValue = true;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            GraphicsSettings.defaultRenderPipeline = urp;
        }

        private static ZombieController LoadOrCreateZombiePrefab()
        {
            string path = $"{Root}/Prefabs/Zombie.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<ZombieController>(path);
            if (existing != null) return existing;

            var root = new GameObject("Zombie") { layer = CharacterLayer };
            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.center = Vector3.up * 0.9f;
            capsule.height = 1.8f;
            capsule.radius = 0.4f;
            root.AddComponent<Rigidbody>().isKinematic = true;
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.8f;
            agent.angularSpeed = 360f;
            agent.acceleration = 20f;

            Transform body = Child(root.transform, "Body", Vector3.zero);
            Material material = CreateMaterial("Zombie", Color.white);
            GameObject torso = Shape(PrimitiveType.Capsule, body, "Torso",
                Vector3.up * 0.9f, new Vector3(0.7f, 0.9f, 0.7f), material, false);
            Shape(PrimitiveType.Cube, body, "Arms",
                new Vector3(0f, 1.25f, 0.5f), new Vector3(0.6f, 0.12f, 0.6f), material, false);

            var controller = root.AddComponent<ZombieController>();
            Set(controller, "config", LoadOrCreate<ZombieConfig>($"{Root}/Configs/StandardZombie.asset"));
            Set(controller, "eyes", Child(root.transform, "Eyes", Vector3.up * 1.6f));
            var view = root.AddComponent<ZombieView>();
            Set(view, "body", body);
            Set(view, "bodyRenderer", torso.GetComponent<Renderer>());

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ZombieController>();
        }

        private static void CreateScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLighting();
            CreateArena();
            PlayerCharacter player = CreatePlayer();

            var session = new GameObject("Game Session").AddComponent<GameSession>();
            Set(session, "players", player);

            Camera camera = CreateCamera(player.transform);
            var input = player.gameObject.AddComponent<LocalPlayerInput>();
            Set(input, "viewCamera", camera);
            Set(input, "session", session);

            var hud = new GameObject("HUD").AddComponent<PrototypeHud>();
            Set(hud, "session", session);
            Set(hud, "player", player);

            var spawner = new GameObject("Zombie Spawner").AddComponent<ZombieSpawner>();
            Set(spawner, "config", LoadOrCreate<SpawnConfig>($"{Root}/Configs/PrototypeSpawns.asset"));
            // Loaded here, not passed in: opening a new scene can unload assets nothing references yet.
            Set(spawner, "zombiePrefab", LoadOrCreateZombiePrefab());
            Set(spawner, "session", session);
            Set(spawner, "spawnPoints",
                Child(spawner.transform, "North", new Vector3(0f, 0f, 17f)),
                Child(spawner.transform, "East", new Vector3(17f, 0f, 0f)),
                Child(spawner.transform, "South", new Vector3(0f, 0f, -17f)),
                Child(spawner.transform, "West", new Vector3(-17f, 0f, 0f)));

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
            {
                throw new InvalidOperationException($"Could not save {ScenePath}");
            }
        }

        /// <summary>Creates the items, points the pistol at its ammo, and returns the loot table.</summary>
        private static LootTable LoadOrCreateLoot()
        {
            string path = $"{Root}/Configs/PrototypeLoot.asset";
            ItemConfig ammo = LoadOrCreateItem("PistolAmmo", "9mm", 48, 0f, 0f, 0f);
            ItemConfig bandage = LoadOrCreateItem("Bandage", "Bandage", 5, 35f, 0f, 0f);
            ItemConfig food = LoadOrCreateItem("CannedFood", "Canned food", 5, 0f, 45f, 0f);
            ItemConfig water = LoadOrCreateItem("WaterBottle", "Water", 5, 0f, 0f, 45f);

            var pistol = LoadOrCreate<WeaponConfig>($"{Root}/Configs/Pistol.asset");
            if (pistol.Ammo == null) Set(pistol, "<Ammo>k__BackingField", ammo);

            var table = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (table != null) return table;

            table = LoadOrCreate<LootTable>(path);
            var serialized = new SerializedObject(table);
            SerializedProperty entries = Property(serialized, "entries");
            entries.arraySize = 4;
            // Six boxes per restock roughly cover one player's food and water, but not ammo for every zombie.
            Entry(entries, 0, ammo, 0.8f, 12, 24);
            Entry(entries, 1, bandage, 0.25f, 1, 1);
            Entry(entries, 2, food, 0.25f, 1, 1);
            Entry(entries, 3, water, 0.35f, 1, 1);
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return table;
        }

        private static void Entry(SerializedProperty entries, int index, ItemConfig item, float chance,
            int min, int max)
        {
            SerializedProperty entry = entries.GetArrayElementAtIndex(index);
            entry.FindPropertyRelative("item").objectReferenceValue = item;
            entry.FindPropertyRelative("chance").floatValue = chance;
            entry.FindPropertyRelative("min").intValue = min;
            entry.FindPropertyRelative("max").intValue = max;
        }

        private static ItemConfig LoadOrCreateItem(string file, string displayName, int maxStack,
            float health, float hunger, float thirst)
        {
            string path = $"{Root}/Configs/{file}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemConfig>(path);
            if (item != null) return item;

            item = LoadOrCreate<ItemConfig>(path);
            var serialized = new SerializedObject(item);
            Property(serialized, "<DisplayName>k__BackingField").stringValue = displayName;
            Property(serialized, "<MaxStack>k__BackingField").intValue = maxStack;
            Property(serialized, "<HealthRestored>k__BackingField").floatValue = health;
            Property(serialized, "<HungerRestored>k__BackingField").floatValue = hunger;
            Property(serialized, "<ThirstRestored>k__BackingField").floatValue = thirst;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }

        /// <summary>Adds the loot boxes to the open scene, once.</summary>
        private static void AddLootToScene()
        {
            GameObject arena = GameObject.Find("Arena");
            if (arena == null) throw new InvalidOperationException($"{ScenePath} has no 'Arena' object");
            if (arena.transform.Find("Loot") != null) return;

            Transform parent = Child(arena.transform, "Loot", Vector3.zero);
            LootTable table = LoadOrCreateLoot();
            Material material = CreateMaterial("Loot", Color.white);
            var spots = new[]
            {
                new Vector3(10f, 0.4f, 10.5f), new Vector3(-10f, 0.4f, 7.2f), new Vector3(-7.2f, 0.4f, -10f),
                new Vector3(16.5f, 0.4f, -16.5f), new Vector3(-16.5f, 0.4f, 15f), new Vector3(-17f, 0.4f, -15f)
            };
            foreach (Vector3 spot in spots)
            {
                GameObject box = Shape(PrimitiveType.Cube, parent, "Loot Box", spot,
                    new Vector3(1.1f, 0.8f, 0.8f), material, true);
                var container = box.AddComponent<LootContainer>();
                Set(container, "table", table);
                Set(container, "body", box.GetComponent<Renderer>());
            }

            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
            {
                throw new InvalidOperationException($"Could not save {ScenePath}");
            }
        }

        private static void CreateLighting()
        {
            var moon = new GameObject("Moon").AddComponent<Light>();
            moon.type = LightType.Directional;
            moon.color = new Color(0.6f, 0.7f, 1f);
            moon.intensity = 0.5f;
            moon.shadows = LightShadows.Soft;
            moon.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.14f, 0.18f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f);
            RenderSettings.fogStartDistance = 18f;
            RenderSettings.fogEndDistance = 45f;
        }

        private static void CreateArena()
        {
            Transform arena = new GameObject("Arena").transform;
            Material ground = CreateMaterial("Ground", new Color(0.25f, 0.25f, 0.24f));
            Material wall = CreateMaterial("Wall", new Color(0.42f, 0.38f, 0.34f));
            Material crate = CreateMaterial("Crate", new Color(0.4f, 0.28f, 0.16f));

            void Box(string name, float x, float z, float width, float height, float depth, Material material) =>
                Shape(PrimitiveType.Cube, arena, name, new Vector3(x, height * 0.5f, z),
                    new Vector3(width, height, depth), material, true);

            Shape(PrimitiveType.Cube, arena, "Ground", Vector3.down * 0.5f, new Vector3(42f, 1f, 42f), ground, true);
            Box("Wall North", 0f, 20.5f, 42f, 2.5f, 1f, wall);
            Box("Wall South", 0f, -20.5f, 42f, 2.5f, 1f, wall);
            Box("Wall East", 20.5f, 0f, 1f, 2.5f, 42f, wall);
            Box("Wall West", -20.5f, 0f, 1f, 2.5f, 42f, wall);

            // A ruined house with two doorways, then loose cover.
            Box("House Back", 7f, 12f, 9f, 2f, 0.4f, wall);
            Box("House Side", 11.5f, 8f, 0.4f, 2f, 8f, wall);
            Box("House Front Left", 3.75f, 4f, 2.5f, 2f, 0.4f, wall);
            Box("House Front Right", 9.5f, 4f, 4f, 2f, 0.4f, wall);
            Box("Broken Wall A", -9f, 6f, 7f, 2f, 0.4f, wall);
            Box("Broken Wall B", -6f, -9f, 0.4f, 2f, 7f, wall);
            Box("Crate A", 5f, -6f, 1.5f, 1.5f, 1.5f, crate);
            Box("Crate B", 6.6f, -6.4f, 1.2f, 1.2f, 1.2f, crate);
            Box("Crate C", -12f, -2f, 1.5f, 1.5f, 1.5f, crate);
            Box("Wreck", 12f, -12f, 4.5f, 1.6f, 2f, crate);

            arena.gameObject.AddComponent<ArenaNavMesh>();
        }

        private static PlayerCharacter CreatePlayer()
        {
            var root = new GameObject("Player") { layer = CharacterLayer };
            var controller = root.AddComponent<CharacterController>();
            controller.center = Vector3.up * 0.95f;
            controller.height = 1.8f;
            controller.radius = 0.4f;

            Material body = CreateMaterial("Player", new Color(0.25f, 0.4f, 0.6f));
            Material metal = CreateMaterial("Gun", new Color(0.1f, 0.1f, 0.1f));
            Shape(PrimitiveType.Capsule, root.transform, "Body",
                Vector3.up * 0.9f, new Vector3(0.7f, 0.9f, 0.7f), body, false);
            Shape(PrimitiveType.Cube, root.transform, "Gun",
                new Vector3(0.2f, 1.2f, 0.55f), new Vector3(0.1f, 0.15f, 0.5f), metal, false);

            var flashlight = Child(root.transform, "Flashlight", new Vector3(0f, 1.5f, 0.45f)).gameObject
                .AddComponent<Light>();
            flashlight.type = LightType.Spot;
            flashlight.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            flashlight.spotAngle = 65f;
            flashlight.range = 20f;
            flashlight.intensity = 60f;
            flashlight.color = new Color(1f, 0.93f, 0.8f);
            flashlight.shadows = LightShadows.Soft;

            var player = root.AddComponent<PlayerCharacter>();
            Set(player, "config", LoadOrCreate<PlayerConfig>($"{Root}/Configs/Player.asset"));
            Set(player, "weapon", LoadOrCreate<WeaponConfig>($"{Root}/Configs/Pistol.asset"));
            Set(player, "shotOrigin", Child(root.transform, "Shot Origin", Vector3.up * 1.2f));

            var line = Child(root.transform, "Tracer", Vector3.zero).gameObject.AddComponent<LineRenderer>();
            line.sharedMaterial = CreateMaterial("Tracer", new Color(1f, 0.85f, 0.4f),
                "Universal Render Pipeline/Unlit");
            line.positionCount = 2;
            line.widthMultiplier = 0.05f;
            line.shadowCastingMode = ShadowCastingMode.Off;
            Set(line.gameObject.AddComponent<ShotTracer>(), "character", player);
            return player;
        }

        private static Camera CreateCamera(Transform target)
        {
            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.fieldOfView = 45f;
            Set(camera.gameObject.AddComponent<TopDownCamera>(), "target", target);
            return camera;
        }

        private static Transform Child(Transform parent, string name, Vector3 localPosition)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        private static GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 position,
            Vector3 scale, Material material, bool solid)
        {
            GameObject shape = GameObject.CreatePrimitive(type);
            shape.name = name;
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = position;
            shape.transform.localScale = scale;
            shape.GetComponent<Renderer>().sharedMaterial = material;
            if (!solid) Object.DestroyImmediate(shape.GetComponent<Collider>());
            return shape;
        }

        private static Material CreateMaterial(string name, Color color,
            string shaderName = "Universal Render Pipeline/Lit")
        {
            string path = $"{Root}/Materials/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;

            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"Shader not found: {shaderName}");
            material = new Material(shader);
            material.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>Fills a private serialized reference, or a list when the field is one.</summary>
        private static void Set(Object target, string field, params Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = Property(serialized, field);
            if (property.isArray)
            {
                property.arraySize = values.Length;
                for (int i = 0; i < values.Length; i++)
                {
                    property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
                }
            }
            else
            {
                property.objectReferenceValue = values[0];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static SerializedProperty Property(SerializedObject target, string name) =>
            target.FindProperty(name)
            ?? throw new InvalidOperationException($"{target.targetObject} has no serialized field '{name}'");
    }
}
