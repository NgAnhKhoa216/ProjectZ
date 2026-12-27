using System;
using ProjectZ.Gameplay;
using ProjectZ.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;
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

        internal const string Root = "Assets/_Project";
        internal const string SoundBankPath = Root + "/Configs/Sounds.asset";
        private const string CatalogPath = Root + "/Configs/Catalog.asset";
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
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) CreateScene();
            CreateContent();
            UpdateCatalog();
            CreateSounds();
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(ScenePath);
            AddLootToScene();
            CompleteOpenScene();
            SaveOpenScene(ScenePath);
            TownBuilder.CreateIfMissing();
            MenuBuilder.CreateIfMissing();
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuBuilder.ScenePath, true),
                new EditorBuildSettingsScene(TownBuilder.ScenePath, true),
                new EditorBuildSettingsScene(ScenePath, true)
            };
            Debug.Log("Project Z: setup is done. Press Play in the Menu scene. " +
                "If input does not respond, restart the editor once.");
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

        /// <summary>Creates the zombie types and lists them in each spawn config that is still empty.</summary>
        private static void CreateZombies()
        {
            // Materials and prefabs that exist are kept, so the standard zombie stays as it was tuned.
            ZombieController standard = ZombiePrefab("Zombie", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/StandardZombie.asset"), 1f, new Color(0.35f, 0.45f, 0.3f));
            ZombieController runner = ZombiePrefab("Runner", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/RunnerZombie.asset", ("MaxHealth", 55f), ("MoveSpeed", 5.2f), ("DetectRange", 16f),
                ("AttackDamage", 9f), ("WindupSeconds", 0.35f), ("RecoverSeconds", 0.6f), ("Experience", 15)),
                0.85f, new Color(0.65f, 0.6f, 0.25f));
            ZombieController screamer = ZombiePrefab("Screamer", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/ScreamerZombie.asset", ("MaxHealth", 70f), ("MoveSpeed", 2.4f), ("DetectRange", 18f),
                ("ScreamRange", 30f), ("AttackDamage", 8f), ("Experience", 20)),
                0.95f, new Color(0.6f, 0.65f, 0.75f));
            ZombieController tank = ZombiePrefab("Tank", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/TankZombie.asset", ("MaxHealth", 450f), ("MoveSpeed", 1.9f), ("AttackDamage", 40f),
                ("AttackRange", 1.9f), ("AttackReach", 2.6f), ("WindupSeconds", 0.9f), ("RecoverSeconds", 1.4f),
                ("Experience", 50)), 1.45f, new Color(0.3f, 0.25f, 0.35f));

            FillSpawns(LoadOrCreate<SpawnConfig>($"{Root}/Configs/PrototypeSpawns.asset"));
            FillSpawns(LoadOrCreate<SpawnConfig>(TownBuilder.SpawnConfigPath,
                ("MaxAlive", 22), ("MinPlayerDistance", 22f)));

            void FillSpawns(SpawnConfig config)
            {
                var spawns = new SerializedObject(config);
                SerializedProperty entries = Property(spawns, "entries");
                if (entries.arraySize > 0) return;

                AddSpawn(entries, standard, 10f, 1);
                AddSpawn(entries, runner, 4f, 1);
                AddSpawn(entries, screamer, 2f, 2);
                AddSpawn(entries, tank, 1f, 2);
                spawns.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddSpawn(SerializedProperty entries, ZombieController prefab, float weight, int firstDay)
        {
            SerializedProperty entry = Append(entries);
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("weight").floatValue = weight;
            entry.FindPropertyRelative("firstDay").intValue = firstDay;
        }

        private static ZombieController ZombiePrefab(string name, ZombieConfig config, float scale, Color color)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<ZombieController>(path);
            if (existing != null) return existing;

            var root = new GameObject(name) { layer = CharacterLayer };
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
            Set(controller, "config", config);
            Set(controller, "eyes", Child(root.transform, "Eyes", Vector3.up * 1.6f));
            var view = root.AddComponent<ZombieView>();
            Set(view, "body", body);
            Set(view, "bodyRenderer", torso.GetComponent<Renderer>());
            var serialized = new SerializedObject(view);
            Property(serialized, "normal").colorValue = color;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            root.transform.localScale = Vector3.one * scale;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<ZombieController>();
        }

        private static void CreateScene()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            CreateLighting();
            CreateArena();
            CreateGame($"{Root}/Configs/PrototypeSpawns.asset", new[]
            {
                new Vector3(0f, 0f, 17f), new Vector3(17f, 0f, 0f), new Vector3(0f, 0f, -17f), new Vector3(-17f, 0f, 0f)
            }, new Vector3[0]);

            SaveOpenScene(ScenePath);
        }

        /// <summary>Creates items, weapons, recipes and loot, and links them to the player and the pistol.</summary>
        private static void CreateContent()
        {
            ItemConfig ammo = Item("PistolAmmo", ("DisplayName", "9mm"), ("MaxStack", 48));
            ItemConfig shells = Item("ShotgunShells", ("DisplayName", "Shells"), ("MaxStack", 24));
            ItemConfig bandage = Item("Bandage", ("DisplayName", "Bandage"), ("HealthRestored", 35f));
            ItemConfig food = Item("CannedFood", ("DisplayName", "Canned food"), ("HungerRestored", 45f));
            ItemConfig water = Item("WaterBottle", ("DisplayName", "Water"), ("ThirstRestored", 45f));
            ItemConfig cloth = Item("Cloth", ("DisplayName", "Cloth"), ("MaxStack", 10));
            ItemConfig wood = Item("Wood", ("DisplayName", "Wood"), ("MaxStack", 10));
            ItemConfig scrap = Item("Scrap", ("DisplayName", "Scrap"), ("MaxStack", 10));

            var pistol = LoadOrCreate<WeaponConfig>($"{Root}/Configs/Pistol.asset");
            if (pistol.Ammo == null) Set(pistol, "<Ammo>k__BackingField", ammo);

            WeaponConfig knife = Weapon("Knife", ("DisplayName", "Knife"), ("Kind", (int)WeaponKind.Melee),
                ("Damage", 25f), ("Range", 1.5f), ("SecondsBetweenShots", 0.45f), ("ArcDegrees", 60f),
                ("ModelSize", new Vector3(0.04f, 0.08f, 0.35f)));
            WeaponConfig bat = Weapon("SpikedBat", ("DisplayName", "Spiked bat"), ("Kind", (int)WeaponKind.Melee),
                ("Damage", 55f), ("Range", 1.9f), ("SecondsBetweenShots", 0.75f), ("ArcDegrees", 120f),
                ("MaxHits", 25), ("ModelSize", new Vector3(0.1f, 0.1f, 0.9f)));
            WeaponConfig shotgun = Weapon("Shotgun", ("DisplayName", "Shotgun"), ("Damage", 16f), ("Range", 12f),
                ("SecondsBetweenShots", 0.85f), ("SpreadDegrees", 9f), ("Pellets", 7), ("MagazineSize", 5),
                ("ReloadSeconds", 2.2f), ("Ammo", shells), ("ModelSize", new Vector3(0.1f, 0.14f, 0.9f)));
            WeaponConfig smg = Weapon("Smg", ("DisplayName", "SMG"), ("Damage", 18f), ("Range", 18f),
                ("SecondsBetweenShots", 0.09f), ("SpreadDegrees", 5f), ("MagazineSize", 30),
                ("ReloadSeconds", 1.8f), ("Ammo", ammo), ("ModelSize", new Vector3(0.1f, 0.2f, 0.6f)));

            ItemConfig batItem = Item("SpikedBatItem", ("DisplayName", "Spiked bat"), ("MaxStack", 1), ("Weapon", bat));
            ItemConfig shotgunItem = Item("ShotgunItem",
                ("DisplayName", "Shotgun"), ("MaxStack", 1), ("Weapon", shotgun));
            ItemConfig smgItem = Item("SmgItem", ("DisplayName", "SMG"), ("MaxStack", 1), ("Weapon", smg));

            var player = LoadOrCreate<PlayerConfig>($"{Root}/Configs/Player.asset");
            if (player.StartingMelee == null) Set(player, "<StartingMelee>k__BackingField", knife);
            if (player.Recipes.Count == 0)
            {
                Set(player, "recipes",
                    Recipe("BandageRecipe", bandage, 1, (cloth, 2)),
                    Recipe("SpikedBatRecipe", batItem, 1, (wood, 2), (scrap, 1)),
                    Recipe("PistolAmmoRecipe", ammo, 10, (scrap, 2)),
                    Recipe("ShellsRecipe", shells, 4, (scrap, 2)));
            }

            CreateZombies();

            // Loot: six boxes per restock roughly cover one player's food and water, but not ammo for every zombie.
            TownBuilder.CreateLootTables(ammo, shells, bandage, food, water, cloth, wood, scrap, shotgunItem, smgItem);

            LootTable table = LoadLootTable();
            AddLoot(table, ammo, 0.8f, 12, 24);
            AddLoot(table, bandage, 0.25f, 1, 1);
            AddLoot(table, food, 0.25f, 1, 1);
            AddLoot(table, water, 0.35f, 1, 1);
            AddLoot(table, shells, 0.25f, 4, 8);
            AddLoot(table, cloth, 0.4f, 1, 2);
            AddLoot(table, wood, 0.35f, 1, 2);
            AddLoot(table, scrap, 0.4f, 1, 2);
            AddLoot(table, shotgunItem, 0.08f, 1, 1);
            AddLoot(table, smgItem, 0.05f, 1, 1);
        }

        private static LootTable LoadLootTable() => LoadOrCreate<LootTable>($"{Root}/Configs/PrototypeLoot.asset");

        /// <summary>Adds an entry unless the table already lists the item.</summary>
        internal static void AddLoot(LootTable table, ItemConfig item, float chance, int min, int max)
        {
            foreach (LootTable.Entry existing in table.Entries)
            {
                if (existing.item == item) return;
            }

            var serialized = new SerializedObject(table);
            SerializedProperty entry = Append(Property(serialized, "entries"));
            entry.FindPropertyRelative("item").objectReferenceValue = item;
            entry.FindPropertyRelative("chance").floatValue = chance;
            entry.FindPropertyRelative("min").intValue = min;
            entry.FindPropertyRelative("max").intValue = max;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static ItemConfig Item(string file, params (string Name, object Value)[] values) =>
            LoadOrCreate<ItemConfig>($"{Root}/Configs/{file}.asset", values);

        private static WeaponConfig Weapon(string file, params (string Name, object Value)[] values) =>
            LoadOrCreate<WeaponConfig>($"{Root}/Configs/{file}.asset", values);

        private static RecipeConfig Recipe(string file, ItemConfig result, int count,
            params (ItemConfig Item, int Count)[] cost)
        {
            string path = $"{Root}/Configs/{file}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<RecipeConfig>(path);
            if (existing != null) return existing;

            var recipe = LoadOrCreate<RecipeConfig>(path, ("Result", result), ("ResultCount", count));
            var serialized = new SerializedObject(recipe);
            foreach ((ItemConfig item, int needed) in cost)
            {
                SerializedProperty part = Append(Property(serialized, "ingredients"));
                part.FindPropertyRelative("item").objectReferenceValue = item;
                part.FindPropertyRelative("count").intValue = needed;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return recipe;
        }

        internal static SerializedProperty Append(SerializedProperty array)
        {
            array.arraySize++;
            return array.GetArrayElementAtIndex(array.arraySize - 1);
        }

        /// <summary>Adds the loot boxes to the open scene, once.</summary>
        private static void AddLootToScene()
        {
            GameObject arena = GameObject.Find("Arena");
            if (arena == null) throw new InvalidOperationException($"{ScenePath} has no 'Arena' object");
            if (arena.transform.Find("Loot") != null) return;

            Transform parent = Child(arena.transform, "Loot", Vector3.zero);
            LootTable table = LoadLootTable();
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
        }

        /// <summary>Adds the parts that every playable scene needs and that it does not have yet.</summary>
        internal static void CompleteOpenScene()
        {
            AddWeaponViewToScene();
            AddDayNightToScene();
            AddCatalogToScene();
            AddHudToScene();
            AddAudioToScene();
        }

        private static T FindInScene<T>(string objectName) where T : Component
        {
            GameObject found = GameObject.Find(objectName);
            T component = found == null ? null : found.GetComponent<T>();
            if (component == null)
            {
                throw new InvalidOperationException($"The scene has no '{objectName}' with a {typeof(T).Name}");
            }

            return component;
        }

        private static void AddHudToScene()
        {
            GameObject hud = FindInScene<Transform>("HUD").gameObject;
            // The prototype HUD, whose script no longer exists.
            GameObjectUtility.RemoveMonoBehavioursWithMissingScript(hud);
            if (hud.GetComponent<GameHud>() != null) return;

            hud.AddComponent<UIDocument>().panelSettings = MenuBuilder.LoadOrCreatePanel();
            var view = hud.AddComponent<GameHud>();
            Set(view, "session", FindInScene<GameSession>("Game Session"));
            Set(view, "player", FindInScene<PlayerCharacter>("Player"));
        }

        private static void AddAudioToScene()
        {
            if (GameObject.Find("Audio") != null) return;

            // The ear moves from the camera to the player.
            var camera = FindInScene<Camera>("Main Camera");
            Object.DestroyImmediate(camera.GetComponent<AudioListener>());
            var audio = new GameObject("Audio").AddComponent<GameAudio>();
            Set(audio, "bank", LoadOrCreate<SoundBank>(SoundBankPath));
            Set(audio, "session", FindInScene<GameSession>("Game Session"));
            Set(audio, "localPlayer", FindInScene<PlayerCharacter>("Player"));
            Set(audio, "spawner", FindInScene<ZombieSpawner>("Zombie Spawner"));
            Set(audio, "viewCamera", camera);
        }

        internal static AudioClip LoadSound(string name)
        {
            string path = $"{Root}/Audio/{name}.wav";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new InvalidOperationException($"Sound not found: {path}");
            return clip;
        }

        /// <summary>Fills in the sounds that are not chosen yet.</summary>
        private static void CreateSounds()
        {
            var bank = new SerializedObject(LoadOrCreate<SoundBank>(SoundBankPath));
            FillSet("zombieHit", "Hit1", "Hit2", "Hit3");
            FillSet("reload", "Reload");
            FillSet("footstep", "Footstep1", "Footstep2", "Footstep3", "Footstep4");
            FillSet("playerHurt", "PlayerHurt1", "PlayerHurt2");
            FillSet("playerDeath", "PlayerDeath");
            FillSet("pickup", "Pickup");
            FillSet("use", "Use");
            FillSet("levelUp", "LevelUp");
            FillSet("zombieGroan", "ZombieGroan1", "ZombieGroan2", "ZombieGroan3", "ZombieGroan4");
            FillSet("zombieAttack", "ZombieAttack1", "ZombieAttack2", "ZombieAttack3");
            FillSet("zombieDeath", "ZombieDeath1", "ZombieDeath2");
            FillSet("zombieScream", "ZombieScream");
            FillLoop("musicCalm", "MusicCalm");
            FillLoop("musicDanger", "MusicDanger");
            FillLoop("ambienceDay", "AmbienceDay");
            FillLoop("ambienceNight", "AmbienceNight");
            bank.ApplyModifiedPropertiesWithoutUndo();

            FillWeapon("Pistol", "Pistol");
            FillWeapon("Shotgun", "Shotgun");
            FillWeapon("Smg", "Smg");
            FillWeapon("Knife", "Swing");
            FillWeapon("SpikedBat", "Swing");

            void FillSet(string field, params string[] sounds)
            {
                SerializedProperty clips = Property(bank, field).FindPropertyRelative("clips");
                if (clips.arraySize > 0) return;
                foreach (string sound in sounds) Append(clips).objectReferenceValue = LoadSound(sound);
            }

            void FillLoop(string field, string sound)
            {
                SerializedProperty clip = Property(bank, field);
                if (clip.objectReferenceValue == null) clip.objectReferenceValue = LoadSound(sound);
            }

            void FillWeapon(string file, string sound)
            {
                var weapon = LoadOrCreate<WeaponConfig>($"{Root}/Configs/{file}.asset");
                if (weapon.AttackSound == null) Set(weapon, "<AttackSound>k__BackingField", LoadSound(sound));
            }
        }

        /// <summary>Makes the gun box in the player's hand follow the current weapon, once.</summary>
        private static void AddWeaponViewToScene()
        {
            GameObject player = GameObject.Find("Player");
            Transform model = player == null ? null : player.transform.Find("Gun");
            if (model == null) throw new InvalidOperationException($"{ScenePath} has no 'Player/Gun' object");
            if (model.GetComponent<WeaponView>() == null)
            {
                Set(model.gameObject.AddComponent<WeaponView>(), "character", player.GetComponent<PlayerCharacter>());
            }
        }

        /// <summary>Starts the day/night cycle on the scene's directional light, once.</summary>
        private static void AddDayNightToScene()
        {
            GameObject light = GameObject.Find("Moon");
            GameObject owner = GameObject.Find("Game Session");
            GameObject camera = GameObject.Find("Main Camera");
            if (light == null || owner == null || camera == null)
            {
                throw new InvalidOperationException(
                    $"{ScenePath} needs objects named 'Moon', 'Game Session' and 'Main Camera'");
            }

            if (light.GetComponent<DayNightLighting>() != null) return;

            var session = owner.GetComponent<GameSession>();
            Set(session, "dayConfig", LoadOrCreate<DayConfig>($"{Root}/Configs/PrototypeDay.asset"));
            var lighting = light.AddComponent<DayNightLighting>();
            Set(lighting, "session", session);
            Set(lighting, "viewCamera", camera.GetComponent<Camera>());
        }

        /// <summary>Lists every item and weapon. New ones go to the end, because the order is the network id.</summary>
        private static void UpdateCatalog()
        {
            var catalog = new SerializedObject(LoadOrCreate<ContentCatalog>(CatalogPath));
            AppendMissing<ItemConfig>(Property(catalog, "items"));
            AppendMissing<WeaponConfig>(Property(catalog, "weapons"));
            catalog.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AppendMissing<T>(SerializedProperty list) where T : ScriptableObject
        {
            string[] guids = AssetDatabase.FindAssets($"t:{typeof(T).Name}", new[] { $"{Root}/Configs" });
            string[] paths = Array.ConvertAll(guids, AssetDatabase.GUIDToAssetPath);
            Array.Sort(paths, StringComparer.Ordinal);
            foreach (string path in paths)
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(path);
                bool isListed = false;
                for (int i = 0; i < list.arraySize; i++)
                {
                    isListed |= list.GetArrayElementAtIndex(i).objectReferenceValue == asset;
                }

                if (!isListed) Append(list).objectReferenceValue = asset;
            }
        }

        private static void AddCatalogToScene()
        {
            GameObject owner = GameObject.Find("Game Session");
            if (owner == null) throw new InvalidOperationException("The scene has no 'Game Session' object");
            Set(owner.GetComponent<GameSession>(), "catalog", LoadOrCreate<ContentCatalog>(CatalogPath));
        }

        internal static void SaveOpenScene(string path)
        {
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, path))
            {
                throw new InvalidOperationException($"Could not save {path}");
            }
        }

        /// <summary>Adds everything a playable scene needs besides its world. Returns the player.</summary>
        internal static PlayerCharacter CreateGame(string spawnConfigPath, Vector3[] spawnPoints, Vector3[] startPoints)
        {
            PlayerCharacter player = CreatePlayer();

            var session = new GameObject("Game Session").AddComponent<GameSession>();
            Set(session, "players", player);

            Camera camera = CreateCamera(player.transform);
            var input = player.gameObject.AddComponent<LocalPlayerInput>();
            Set(input, "viewCamera", camera);
            Set(input, "session", session);

            new GameObject("HUD");

            var spawner = new GameObject("Zombie Spawner").AddComponent<ZombieSpawner>();
            Set(spawner, "config", LoadOrCreate<SpawnConfig>(spawnConfigPath));
            Set(spawner, "session", session);
            Set(spawner, "spawnPoints", Points(spawner.transform, "Spawn Point", spawnPoints));
            Set(spawner, "startPoints", Points(spawner.transform, "Start Point", startPoints));
            return player;
        }

        private static Object[] Points(Transform parent, string name, Vector3[] positions) =>
            Array.ConvertAll(positions, position => (Object)Child(parent, name, position));

        internal static void CreateLighting()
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
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.fieldOfView = 45f;
            Set(camera.gameObject.AddComponent<TopDownCamera>(), "target", target);
            return camera;
        }

        internal static Transform Child(Transform parent, string name, Vector3 localPosition)
        {
            Transform child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.localPosition = localPosition;
            return child;
        }

        internal static GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 position,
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

        internal static Material CreateMaterial(string name, Color color,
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

        /// <summary>Loads the asset, or creates it with the given auto-property values.</summary>
        internal static T LoadOrCreate<T>(string path, params (string Name, object Value)[] values)
            where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);

            var serialized = new SerializedObject(asset);
            foreach ((string name, object value) in values)
            {
                SerializedProperty property = Property(serialized, $"<{name}>k__BackingField");
                switch (value)
                {
                    case int number: property.intValue = number; break;
                    case float number: property.floatValue = number; break;
                    case string text: property.stringValue = text; break;
                    case Vector3 vector: property.vector3Value = vector; break;
                    case Object reference: property.objectReferenceValue = reference; break;
                    default: throw new ArgumentException($"Unsupported value for {name} in {path}");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        /// <summary>Fills a private serialized reference, or a list when the field is one.</summary>
        internal static void Set(Object target, string field, params Object[] values)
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

        internal static SerializedProperty Property(SerializedObject target, string name) =>
            target.FindProperty(name)
            ?? throw new InvalidOperationException($"{target.targetObject} has no serialized field '{name}'");
    }
}
