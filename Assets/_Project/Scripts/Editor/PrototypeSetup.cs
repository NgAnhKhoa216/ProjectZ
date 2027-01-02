using ProjectZ.TownPlan;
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
        private static readonly string[] StructureFiles = { "Barricade", "WoodWall", "SpikeTrap", "Door", "Bed", "StorageBox", "Campfire", "BearTrap" };

        internal const string SoundBankPath = Root + "/Configs/Sounds.asset";
        /// <summary>Raise it when Rebalance gets new numbers.</summary>
        private const int BalanceVersion = 3;

        private const string CatalogPath = Root + "/Configs/Catalog.asset";
        internal const int CharacterLayer = 2; // Built-in "Ignore Raycast": zombie sight checks skip it.

        [MenuItem("Project Z/Set Up Prototype")]
        internal static void Run()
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
            AddPictures();
            FigureBuilder.ShapeThings();
            CreateSounds();
            CreateStructures();
            AssetDatabase.SaveAssets();

            EditorSceneManager.OpenScene(ScenePath);
            AddLootToScene();
            CreateBorder(20f);
            CompleteOpenScene();
            SaveOpenScene(ScenePath);
            TownBuilder.CreateIfMissing();
            MenuBuilder.CreateIfMissing();
            AssetDatabase.SaveAssets();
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
            // Part of the folder for settings and saves, so a change after the first save would lose them.
            if (PlayerSettings.companyName == "DefaultCompany") PlayerSettings.companyName = "Project Z";
            // Unity's own first number. A newer one, set for a release, stays.
            if (PlayerSettings.bundleVersion == "1.0" || PlayerSettings.bundleVersion == "0.9.0") PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.resizableWindow = true;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/Icon.png");
            if (icon == null) throw new InvalidOperationException("The icon Textures/Icon.png is missing");
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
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

            // The isometric camera is further away than the first one was.
            urp.shadowDistance = Mathf.Max(urp.shadowDistance, 60f);
            // With fewer, lamps that flicker take turns on the ground, which then blinks.
            var lamps = new SerializedObject(urp);
            Property(lamps, "m_AdditionalLightsPerObjectLimit").intValue = 8;
            lamps.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            GraphicsSettings.defaultRenderPipeline = urp;
        }

        /// <summary>Creates the zombie types and adds those that a spawn config does not list yet.</summary>
        private static void CreateZombies()
        {
            // Materials and prefabs that exist are kept, so the standard zombie stays as it was tuned.
            ZombieController standard = ZombiePrefab("Zombie", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/StandardZombie.asset"), 1f);
            ZombieController runner = ZombiePrefab("Runner", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/RunnerZombie.asset", ("MaxHealth", 55f), ("MoveSpeed", 5.2f), ("DetectRange", 16f),
                ("AttackDamage", 9f), ("WindupSeconds", 0.35f), ("RecoverSeconds", 0.6f), ("Experience", 15)),
                0.85f);
            ZombieController screamer = ZombiePrefab("Screamer", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/ScreamerZombie.asset", ("MaxHealth", 70f), ("MoveSpeed", 2.4f), ("DetectRange", 18f),
                ("ScreamRange", 30f), ("AttackDamage", 8f), ("Experience", 20)),
                0.95f);
            ZombieController tank = ZombiePrefab("Tank", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/TankZombie.asset", ("MaxHealth", 450f), ("MoveSpeed", 1.9f), ("AttackDamage", 40f),
                ("AttackRange", 1.9f), ("AttackReach", 2.6f), ("WindupSeconds", 0.9f), ("RecoverSeconds", 1.4f),
                ("Experience", 50)), 1.45f);
            ZombieController bloater = ZombiePrefab("Bloater", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/BloaterZombie.asset", ("MaxHealth", 130f), ("MoveSpeed", 2.1f),
                ("AttackDamage", 12f), ("BurstRange", 3.2f), ("BurstDamage", 45f), ("Experience", 25)),
                1.2f);
            ZombieController stalker = ZombiePrefab("Stalker", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/StalkerZombie.asset", ("MaxHealth", 80f), ("MoveSpeed", 4.6f), ("DetectRange", 22f),
                ("ViewDegrees", 360f), ("AttackDamage", 22f), ("WindupSeconds", 0.35f), ("IsSilent", true),
                ("Experience", 30)), 0.95f);

            // Slow while it is watched, and at the back of whoever does something else.
            ZombieController lurker = ZombiePrefab("Lurker", LoadOrCreate<ZombieConfig>(
                $"{Root}/Configs/LurkerZombie.asset", ("MaxHealth", 85f), ("MoveSpeed", 3f), ("DetectRange", 26f), ("ViewDegrees", 360f), ("AttackDamage", 32f),
                ("WindupSeconds", 0.45f), ("LoseTargetSeconds", 20f), ("SearchSeconds", 10f), ("WanderSpeedFactor", 0.5f), ("IsSilent", true), ("IsAmbusher", true), ("Experience", 40)), 1f);

            FillSpawns(LoadOrCreate<SpawnConfig>($"{Root}/Configs/PrototypeSpawns.asset"));
            FillSpawns(LoadOrCreate<SpawnConfig>(TownBuilder.SpawnConfigPath,
                ("MaxAlive", 22), ("MinPlayerDistance", 22f)));

            void FillSpawns(SpawnConfig config)
            {
                var spawns = new SerializedObject(config);
                SerializedProperty entries = Property(spawns, "entries");
                AddSpawn(entries, standard, 12f, 1);
                AddSpawn(entries, runner, 4f, 5);
                AddSpawn(entries, screamer, 2f, 4);
                AddSpawn(entries, tank, 1f, 7);
                AddSpawn(entries, bloater, 2f, 3);
                AddSpawn(entries, stalker, 2.5f, 6, true);
                AddSpawn(entries, lurker, 1.6f, 5, true);
                spawns.ApplyModifiedPropertiesWithoutUndo();
            }

            var heavy = new SerializedObject(LoadOrCreate<ZombieConfig>($"{Root}/Configs/TankZombie.asset"));
            Property(heavy, "<IsUnstoppable>k__BackingField").boolValue = true;
            heavy.ApplyModifiedPropertiesWithoutUndo();
            Rebalance();
        }

        /// <summary>
        /// Slow but deadly zombies, few at first and more with every level. Replaces the numbers of an
        /// older balance once, and leaves later changes made by hand alone.
        /// </summary>
        private static void Rebalance()
        {
            var town = LoadOrCreate<SpawnConfig>(TownBuilder.SpawnConfigPath);
            int version = Property(new SerializedObject(town), "balanceVersion").intValue;
            if (version >= BalanceVersion) return;

            // Version 2: a strike that can be dodged.
            if (version < 2) Zombie("Standard", ("WindupSeconds", 0.75f), ("AttackReach", 1.65f));
            if (version >= 1)
            {
                Crowd();
                var done = new SerializedObject(town);
                Property(done, "balanceVersion").intValue = BalanceVersion;
                done.ApplyModifiedPropertiesWithoutUndo();
                return;
            }

            Zombie("Standard", ("MoveSpeed", 1.15f), ("AttackDamage", 34f));
            Zombie("Runner", ("MoveSpeed", 3.3f), ("AttackDamage", 18f));
            Zombie("Screamer", ("MoveSpeed", 1.2f), ("AttackDamage", 15f));
            Zombie("Tank", ("MoveSpeed", 1f), ("AttackDamage", 70f));
            Zombie("Bloater", ("MoveSpeed", 0.9f), ("AttackDamage", 20f), ("BurstDamage", 55f));
            Zombie("Stalker", ("MoveSpeed", 3.4f), ("AttackDamage", 35f));
            Spawns(town, 8, 9f);
            Spawns(LoadOrCreate<SpawnConfig>($"{Root}/Configs/PrototypeSpawns.asset"), 6, 7f);
            Crowd();

            // Version 3: more zombies everywhere, and hordes that deserve the name.
            void Crowd()
            {
                Assign(town, ("MaxAlive", 14), ("SecondsBetweenSpawns", 6.5f), ("MinSecondsBetweenHordes", 170f), ("MaxSecondsBetweenHordes", 280f));
                var more = new SerializedObject(town);
                Property(more, "nightPressure").floatValue = 1.8f;
                Property(more, "maxAliveLimit").intValue = 70;
                Property(more, "hordeSize").intValue = 14;
                Property(more, "hordeSizePerLevel").intValue = 4;
                Property(more, "maxHordeSize").intValue = 60;
                more.ApplyModifiedPropertiesWithoutUndo();
            }

            void Zombie(string name, params (string, object)[] values)
            {
                var config = LoadOrCreate<ZombieConfig>($"{Root}/Configs/{name}Zombie.asset");
                Assign(config, values);
                Assign(config, ("LoseTargetSeconds", 8f), ("SearchSeconds", 10f), ("WanderSpeedFactor", 0.6f));
            }

            void Spawns(SpawnConfig config, int maxAlive, float seconds)
            {
                Assign(config, ("MaxAlive", maxAlive), ("SecondsBetweenSpawns", seconds));
                var serialized = new SerializedObject(config);
                Property(serialized, "nightPressure").floatValue = 1.5f;
                Property(serialized, "balanceVersion").intValue = BalanceVersion;
                SerializedProperty entries = Property(serialized, "entries");
                foreach ((string prefab, float weight, int level) in new[]
                {
                    ("Zombie", 12f, 1), ("Bloater", 2f, 3), ("Screamer", 2f, 4), ("Runner", 4f, 5),
                    ("Stalker", 2.5f, 6), ("Tank", 1f, 7)
                })
                {
                    for (int i = 0; i < entries.arraySize; i++)
                    {
                        SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                        if (entry.FindPropertyRelative("prefab").objectReferenceValue.name != prefab) continue;
                        entry.FindPropertyRelative("weight").floatValue = weight;
                        entry.FindPropertyRelative("firstLevel").intValue = level;
                    }
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static void AddSpawn(SerializedProperty entries, ZombieController prefab, float weight, int firstLevel,
            bool nightOnly = false)
        {
            // At the end, because the place in the list is the type in network messages.
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty listed = entries.GetArrayElementAtIndex(i);
                if (listed.FindPropertyRelative("prefab").objectReferenceValue != prefab) continue;
                // The lurker came by day as well at first.
                if (nightOnly) listed.FindPropertyRelative("nightOnly").boolValue = true;
                return;
            }

            SerializedProperty entry = Append(entries);
            entry.FindPropertyRelative("prefab").objectReferenceValue = prefab;
            entry.FindPropertyRelative("weight").floatValue = weight;
            entry.FindPropertyRelative("firstLevel").intValue = firstLevel;
            entry.FindPropertyRelative("nightOnly").boolValue = nightOnly;
        }

        private static ZombieController ZombiePrefab(string name, ZombieConfig config, float scale)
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

            var controller = root.AddComponent<ZombieController>();
            Set(controller, "config", config);
            Set(controller, "eyes", Child(root.transform, "Eyes", Vector3.up * 1.6f));
            var view = root.AddComponent<ZombieView>();
            Set(view, "body", body);
            var serialized = new SerializedObject(view);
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
                ("Damage", 25f), ("Range", 1.5f), ("SecondsBetweenShots", 0.45f), ("ArcDegrees", 60f));
            WeaponConfig bat = Weapon("SpikedBat", ("DisplayName", "Spiked bat"), ("Kind", (int)WeaponKind.Melee),
                ("Damage", 55f), ("Range", 1.9f), ("SecondsBetweenShots", 0.75f), ("ArcDegrees", 120f),
                ("MaxHits", 25));
            WeaponConfig shotgun = Weapon("Shotgun", ("DisplayName", "Shotgun"), ("Damage", 16f), ("Range", 12f),
                ("SecondsBetweenShots", 0.85f), ("SpreadDegrees", 9f), ("Pellets", 7), ("MagazineSize", 5),
                ("ReloadSeconds", 2.2f), ("Ammo", shells));
            WeaponConfig smg = Weapon("Smg", ("DisplayName", "SMG"), ("Damage", 18f), ("Range", 18f),
                ("SecondsBetweenShots", 0.09f), ("SpreadDegrees", 5f), ("MagazineSize", 30),
                ("ReloadSeconds", 1.8f), ("Ammo", ammo));

            ItemConfig batItem = Item("SpikedBatItem", ("DisplayName", "Spiked bat"), ("MaxStack", 1), ("Weapon", bat));
            ItemConfig shotgunItem = Item("ShotgunItem",
                ("DisplayName", "Shotgun"), ("MaxStack", 1), ("Weapon", shotgun));
            ItemConfig smgItem = Item("SmgItem", ("DisplayName", "SMG"), ("MaxStack", 1), ("Weapon", smg));

            ItemConfig rifleAmmo = Item("RifleAmmo", ("DisplayName", "Rifle rounds"), ("MaxStack", 40));
            ItemConfig firstAid = Item("FirstAidKit",
                ("DisplayName", "First aid kit"), ("MaxStack", 2), ("HealthRestored", 100f));
            WeaponConfig rifle = Weapon("HuntingRifle", ("DisplayName", "Hunting rifle"), ("Damage", 110f),
                ("Range", 40f), ("SecondsBetweenShots", 1.1f), ("SpreadDegrees", 0.3f), ("Pierce", 2),
                ("MagazineSize", 5), ("ReloadSeconds", 2.6f), ("NoiseRange", 35f), ("Ammo", rifleAmmo));
            WeaponConfig assault = Weapon("AssaultRifle", ("DisplayName", "Assault rifle"), ("Damage", 34f),
                ("Range", 28f), ("SecondsBetweenShots", 0.12f), ("SpreadDegrees", 3f), ("MagazineSize", 30),
                ("ReloadSeconds", 2.1f), ("NoiseRange", 30f), ("Ammo", rifleAmmo));
            WeaponConfig machete = Weapon("Machete", ("DisplayName", "Machete"), ("Kind", (int)WeaponKind.Melee),
                ("Damage", 45f), ("Range", 1.7f), ("SecondsBetweenShots", 0.5f), ("ArcDegrees", 90f),
                ("MaxHits", 40));
            WeaponConfig axe = Weapon("Axe", ("DisplayName", "Axe"), ("Kind", (int)WeaponKind.Melee), ("Damage", 60f), ("Range", 1.8f),
                ("SecondsBetweenShots", 0.85f), ("ArcDegrees", 90f), ("MaxHits", 150), ("ChopPower", 1), ("ChopItem", wood));
            WeaponConfig sniper = Weapon("SniperRifle", ("DisplayName", "Sniper rifle"), ("Damage", 280f), ("Range", 62f),
                ("SecondsBetweenShots", 1.7f), ("SpreadDegrees", 0.1f), ("Pierce", 4), ("MagazineSize", 5), ("ReloadSeconds", 3.2f),
                ("NoiseRange", 75f), ("Ammo", rifleAmmo));
            // 450 strikes are about a minute of cutting.
            WeaponConfig chainsaw = Weapon("Chainsaw", ("DisplayName", "Chainsaw"), ("Kind", (int)WeaponKind.Melee), ("Damage", 26f),
                ("Range", 1.9f), ("SecondsBetweenShots", 0.13f), ("ArcDegrees", 60f), ("MaxHits", 450), ("IsMotor", true),
                ("NoiseRange", 45f), ("ChopPower", 1), ("ChopItem", wood));
            ItemConfig sniperItem = Item("SniperRifleItem", ("DisplayName", "Sniper rifle"), ("MaxStack", 1), ("Weapon", sniper));
            ItemConfig chainsawItem = Item("ChainsawItem", ("DisplayName", "Chainsaw"), ("MaxStack", 1), ("Weapon", chainsaw));
            // Before, most guns were as quiet as a pistol.
            MakeLouder(shotgun, 22f, 42f);
            MakeLouder(smg, 22f, 28f);
            MakeLouder(assault, 30f, 46f);
            MakeLouder(rifle, 35f, 58f);
            ItemConfig pistolItem = Item("PistolItem", ("DisplayName", "Pistol"), ("MaxStack", 1), ("Weapon", pistol));
            ItemConfig axeItem = Item("AxeItem", ("DisplayName", "Axe"), ("MaxStack", 1), ("Weapon", axe));
            ItemConfig rifleItem = Item("HuntingRifleItem",
                ("DisplayName", "Hunting rifle"), ("MaxStack", 1), ("Weapon", rifle));
            ItemConfig assaultItem = Item("AssaultRifleItem",
                ("DisplayName", "Assault rifle"), ("MaxStack", 1), ("Weapon", assault));
            ItemConfig macheteItem = Item("MacheteItem",
                ("DisplayName", "Machete"), ("MaxStack", 1), ("Weapon", machete));

            var player = LoadOrCreate<PlayerConfig>($"{Root}/Configs/Player.asset");
            WeaponConfig fists = Weapon("Fists", ("DisplayName", "Fists"), ("Kind", (int)WeaponKind.Melee), ("Damage", 14f), ("Range", 1.25f), ("SecondsBetweenShots", 0.5f), ("ArcDegrees", 70f),
                ("StrongDamage", 1.8f), ("StrongPush", 6f));
            // Everybody had the knife before the start depended on the arrival.
            if (player.StartingMelee == null || player.StartingMelee == knife) Set(player, "<StartingMelee>k__BackingField", fists);
            WeaponConfig crashAxe = Weapon("CrashAxe", ("DisplayName", "Crash axe"), ("Kind", (int)WeaponKind.Melee), ("Damage", 38f), ("Range", 1.65f), ("SecondsBetweenShots", 0.65f),
                ("ArcDegrees", 80f), ("ChopPower", 1), ("ChopItem", wood));
            WeaponConfig crowbar = Weapon("Crowbar", ("DisplayName", "Crowbar"), ("Kind", (int)WeaponKind.Melee), ("Damage", 42f), ("Range", 1.75f), ("SecondsBetweenShots", 0.72f), ("ArcDegrees", 90f));
            WeaponConfig extinguisher = Weapon("Extinguisher", ("DisplayName", "Fire extinguisher"), ("Kind", (int)WeaponKind.Melee), ("Damage", 36f), ("Range", 1.6f),
                ("SecondsBetweenShots", 0.95f), ("ArcDegrees", 115f));
            WeaponConfig wrench = Weapon("Wrench", ("DisplayName", "Wrench"), ("Kind", (int)WeaponKind.Melee), ("Damage", 36f), ("Range", 1.55f), ("SecondsBetweenShots", 0.58f), ("ArcDegrees", 80f));
            FightProperly(crashAxe, Core.MeleeStyle.Bat, 5.5f, 1.2f);
            FightProperly(crowbar, Core.MeleeStyle.Bat, 6.5f, 1.4f);
            // Heavy and slow, but nothing stands for long after it.
            FightProperly(extinguisher, Core.MeleeStyle.Bat, 9.5f, 1.8f);
            FightProperly(wrench, Core.MeleeStyle.Blade, 5f, 1.2f);
            ItemConfig knifeItem = Item("KnifeItem", ("DisplayName", "Survival knife"), ("MaxStack", 1), ("Weapon", knife));
            ItemConfig crashAxeItem = Item("CrashAxeItem", ("DisplayName", "Crash axe"), ("MaxStack", 1), ("Weapon", crashAxe));
            ItemConfig crowbarItem = Item("CrowbarItem", ("DisplayName", "Crowbar"), ("MaxStack", 1), ("Weapon", crowbar));
            ItemConfig extinguisherItem = Item("ExtinguisherItem", ("DisplayName", "Fire extinguisher"), ("MaxStack", 1), ("Weapon", extinguisher));
            ItemConfig wrenchItem = Item("WrenchItem", ("DisplayName", "Wrench"), ("MaxStack", 1), ("Weapon", wrench));
            if (player.Recipes.Count == 0)
            {
                Set(player, "recipes",
                    Recipe("BandageRecipe", bandage, 1, (cloth, 2)),
                    Recipe("SpikedBatRecipe", batItem, 1, (wood, 2), (scrap, 1)),
                    Recipe("PistolAmmoRecipe", ammo, 10, (scrap, 2)),
                    Recipe("ShellsRecipe", shells, 4, (scrap, 2)));
            }

            AddRecipe(player, Recipe("RifleAmmoRecipe", rifleAmmo, 5, (scrap, 3)));
            AddRecipe(player, Recipe("FirstAidKitRecipe", firstAid, 1, (bandage, 2), (cloth, 2)));

            ItemConfig fuel = Item("FuelCan", ("DisplayName", "Fuel can"), ("MaxStack", 2), ("FuelRestored", 0.45f));
            if (scrap.CarRepair <= 0f)
            {
                // Once, for scrap from before there were cars.
                var serialized = new SerializedObject(scrap);
                Property(serialized, "<CarRepair>k__BackingField").floatValue = 0.15f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            CreateZombies();
            AnimalBuilder.CreateAnimals(player, wood);
            FigureBuilder.DressAnimals();
            FigureBuilder.ShapeWeapons();

            // Loot: six boxes per restock roughly cover one player's food and water, but not ammo for every zombie.
            TownBuilder.CreateLootTables(ammo, shells, bandage, food, water, cloth, wood, scrap, shotgunItem, smgItem);
            TownBuilder.CreateOuterLootTables(ammo, shells, rifleAmmo, bandage, firstAid, food, water, cloth, wood,
                scrap, shotgunItem, smgItem, rifleItem, assaultItem, macheteItem);

            ItemConfig smallBag = Item("SmallBag", ("DisplayName", "Small bag"), ("MaxStack", 1), ("BagSlots", 8));
            ItemConfig backpack = Item("Backpack", ("DisplayName", "Backpack"), ("MaxStack", 1), ("BagSlots", 12));
            ItemConfig bigPack = Item("HikingPack",
                ("DisplayName", "Hiking backpack"), ("MaxStack", 1), ("BagSlots", 16));
            AddRecipe(player, Recipe("SmallBagRecipe", smallBag, 1, (cloth, 3)));
            AddRecipe(player, Recipe("BackpackRecipe", backpack, 1, (cloth, 6), (scrap, 2)));
            AddRecipe(player, Recipe("HikingPackRecipe", bigPack, 1, (cloth, 10), (scrap, 4), (wood, 2)));

            Heals(bandage, Core.Treatment.Bandage, false);
            Heals(firstAid, Core.Treatment.Bandage | Core.Treatment.Disinfect | Core.Treatment.Splint, true);
            ItemConfig disinfectant = Item("Disinfectant",
                ("DisplayName", "Disinfectant"), ("MaxStack", 3), ("Treats", (int)Core.Treatment.Disinfect));
            ItemConfig splint = Item("Splint",
                ("DisplayName", "Splint"), ("MaxStack", 3), ("Treats", (int)Core.Treatment.Splint));
            ItemConfig pills = Item("Painkillers",
                ("DisplayName", "Painkillers"), ("MaxStack", 4), ("PainReliefSeconds", 90f));
            AddRecipe(player, Recipe("AxeRecipe", axeItem, 1, (wood, 2), (scrap, 3)));
            AddRecipe(player, Recipe("SplintRecipe", splint, 1, (wood, 2), (cloth, 1)));
            TownBuilder.CreateFarLootTables(ammo, shells, rifleAmmo, bandage, firstAid, food, water, cloth, wood, scrap, shotgunItem,
                smgItem, rifleItem, assaultItem, macheteItem, disinfectant, pills, splint, fuel);
            TownBuilder.CreateFurnitureLootTables(ammo, shells, rifleAmmo, bandage, firstAid, food, water, cloth, wood, scrap, shotgunItem, macheteItem, pistolItem, disinfectant,
                pills, splint, fuel);
            TownBuilder.AddMedicine(disinfectant, pills);

            LootTable table = LoadLootTable();
            AddLoot(table, disinfectant, 0.15f, 1, 1);
            AddLoot(table, pills, 0.15f, 1, 2);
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
            StartWithPockets(player, cloth);
            WalkSlower(player);
            TurnSlower(player);
            ClimbSlower(player);
            LiveSlower(player);
            ClimbSmoothly(player);
            PassTimeSlower();
            HoldProperly(shotgun, Core.ReloadStyle.Shells, false);
            HoldProperly(rifle, Core.ReloadStyle.Bolt, true);
            HoldProperly(sniper, Core.ReloadStyle.Bolt, true);
            FightProperly(bat, Core.MeleeStyle.Bat, 7.5f, 1.5f);
            FightProperly(machete, Core.MeleeStyle.Blade, 5f, 1.1f);
            FightProperly(axe, Core.MeleeStyle.Bat, 6.5f, 1.3f);
            TownBuilder.CreatePockets(ammo, shells, bandage, firstAid, food, water, cloth, scrap, shotgunItem, smgItem, disinfectant, pills);
            foreach ((string name, float chance) in new[] { ("FarmLoot", 0.35f), ("CampLoot", 0.3f), ("GarageLoot", 0.15f), ("WarehouseLoot", 0.15f) })
            {
                AddLoot(AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Configs/{name}.asset"), axeItem, chance, 1, 1);
            }

            foreach ((string name, ItemConfig item, float chance) in new[]
            {
                ("GarageLoot", chainsawItem, 0.1f), ("FarmLoot", chainsawItem, 0.12f), ("FactoryLoot", chainsawItem, 0.07f), ("CampLoot", chainsawItem, 0.08f),
                ("MilitaryLoot", sniperItem, 0.16f), ("CheckpointLoot", sniperItem, 0.08f), ("PoliceLoot", sniperItem, 0.04f)
            })
            {
                AddLoot(AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Configs/{name}.asset"), item, chance, 1, 1);
            }

            ItemConfig vest = Item("ArmorVest", ("DisplayName", "Body armor"), ("MaxStack", 1), ("Wears", (int)Core.Gear.Vest));
            ItemConfig helmet = Item("ArmorHelmet", ("DisplayName", "Helmet"), ("MaxStack", 1), ("Wears", (int)Core.Gear.Helmet));
            foreach ((string name, float vests, float helmets) in new[]
            {
                ("PoliceLoot", 0.22f, 0.12f), ("MilitaryLoot", 0.3f, 0.3f), ("CheckpointLoot", 0.2f, 0.2f), ("CampLoot", 0.1f, 0.15f),
                ("CopPockets", 0.12f, 0.05f)
            })
            {
                var place = AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Configs/{name}.asset");
                AddLoot(place, vest, vests, 1, 1);
                AddLoot(place, helmet, helmets, 1, 1);
            }

            // Everybody begins with a knife, so there have to be some.
            foreach ((string name, float chance) in new[]
            {
                ("HomeLoot", 0.07f), ("ApartmentLoot", 0.1f), ("MotelLoot", 0.1f), ("PoliceLoot", 0.4f), ("CheckpointLoot", 0.35f), ("CampLoot", 0.2f), ("GasStationLoot", 0.1f),
                ("MilitaryLoot", 0.25f), ("WarehouseLoot", 0.07f), ("CopPockets", 0.3f), ("PrototypeLoot", 0.25f)
            })
            {
                AddLoot(AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Configs/{name}.asset"), pistolItem, chance, 1, 1);
            }

            FigureBuilder.DressZombies();
            CreateThrown(player, cloth, scrap, disinfectant);
            foreach ((string name, ItemConfig item, float chance) in new[]
            {
                ("HomeLoot", knifeItem, 0.12f), ("ApartmentLoot", knifeItem, 0.12f), ("DinerLoot", knifeItem, 0.25f), ("DrawersLoot", knifeItem, 0.03f), ("CampLoot", knifeItem, 0.2f),
                ("GarageLoot", crowbarItem, 0.18f), ("WarehouseLoot", crowbarItem, 0.12f), ("ToolsLoot", crowbarItem, 0.03f), ("GarageLoot", wrenchItem, 0.2f), ("ToolsLoot", wrenchItem, 0.05f),
                ("HospitalLoot", extinguisherItem, 0.06f), ("SchoolLoot", extinguisherItem, 0.06f), ("FactoryLoot", extinguisherItem, 0.08f), ("MilitaryLoot", crashAxeItem, 0.08f)
            })
            {
                AddLoot(AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Configs/{name}.asset"), item, chance, 1, 1);
            }

            ItemConfig medicalKit = Item("MedicalKit", ("DisplayName", "Medical kit"), ("MaxStack", 3), ("HealthRestored", 100f),
                ("Treats", (int)(Core.Treatment.Bandage | Core.Treatment.Disinfect | Core.Treatment.Splint)), ("TreatsWholeBody", true));
            CreateMoreToCraft(player, ammo, shells, rifleAmmo, bandage, firstAid, water, cloth, wood, scrap, disinfectant, pills, fuel);
            // In the order of ArrivalKind: the plane, the ship and the bunker.
            SetKits(player, "arrivalKits",
                (null, new (ItemConfig, int)[0], new[] { (crashAxeItem, 1), (bandage, 3), (disinfectant, 1), (splint, 1), (pills, 1), (food, 1), (water, 1) }),
                (null, new (ItemConfig, int)[0], new[] { (crowbarItem, 1) }),
                (null, new (ItemConfig, int)[0], new[] { (extinguisherItem, 1), (pills, 1) }));
            LayDown(player, 0, crashAxe, crashAxeItem);
            LayDown(player, 2, extinguisher, extinguisherItem);
            // In the order of Role.
            var none = new (ItemConfig, int)[0];
            SetKits(player, "roleKits", (null, none, none), (pistol, new[] { (ammo, 24) }, none), (null, new[] { (medicalKit, 3), (bandage, 1) }, none), (wrench, new[] { (scrap, 4) }, none),
                (knife, none, none), (axe, none, none), (rifle, new[] { (rifleAmmo, 10) }, none));
        }

        /// <summary>At first the axe of the plane and the extinguisher of the bunker were in the hand without anybody seeing where they came from.</summary>
        private static void LayDown(PlayerConfig player, int arrival, WeaponConfig weapon, ItemConfig item)
        {
            var serialized = new SerializedObject(player);
            SerializedProperty kit = Property(serialized, "arrivalKits").GetArrayElementAtIndex(arrival);
            if (kit.FindPropertyRelative("weapon").objectReferenceValue != weapon) return;
            kit.FindPropertyRelative("weapon").objectReferenceValue = null;
            SerializedProperty part = Append(kit.FindPropertyRelative("nearby"));
            part.FindPropertyRelative("item").objectReferenceValue = item;
            part.FindPropertyRelative("count").intValue = 1;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Once. Later changes made by hand stay.</summary>
        private static void SetKits(PlayerConfig player, string field, params (WeaponConfig Weapon, (ItemConfig, int)[] Items, (ItemConfig, int)[] Nearby)[] kits)
        {
            var serialized = new SerializedObject(player);
            SerializedProperty list = Property(serialized, field);
            if (list.arraySize > 0) return;
            foreach ((WeaponConfig weapon, (ItemConfig, int)[] items, (ItemConfig, int)[] nearby) in kits)
            {
                SerializedProperty kit = Append(list);
                kit.FindPropertyRelative("weapon").objectReferenceValue = weapon;
                Fill(kit.FindPropertyRelative("items"), items);
                Fill(kit.FindPropertyRelative("nearby"), nearby);
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();

            void Fill(SerializedProperty parts, (ItemConfig Item, int Count)[] from)
            {
                // A new element is a copy of the one before.
                parts.ClearArray();
                foreach ((ItemConfig item, int count) in from)
                {
                    SerializedProperty part = Append(parts);
                    part.FindPropertyRelative("item").objectReferenceValue = item;
                    part.FindPropertyRelative("count").intValue = count;
                }
            }
        }

        /// <summary>What has no use by itself, and what can be made of it.</summary>
        private static void CreateMoreToCraft(PlayerConfig player, ItemConfig ammo, ItemConfig shells, ItemConfig rifleAmmo, ItemConfig bandage, ItemConfig firstAid, ItemConfig water,
            ItemConfig cloth, ItemConfig wood, ItemConfig scrap, ItemConfig disinfectant, ItemConfig pills, ItemConfig fuel)
        {
            ItemConfig nails = Item("Nails", ("DisplayName", "Nails"), ("MaxStack", 30));
            ItemConfig tape = Item("DuctTape", ("DisplayName", "Duct tape"), ("MaxStack", 5));
            ItemConfig powder = Item("Gunpowder", ("DisplayName", "Gunpowder"), ("MaxStack", 10));
            ItemConfig bottle = Item("EmptyBottle", ("DisplayName", "Empty bottle"), ("MaxStack", 5));
            ItemConfig leather = Item("Leather", ("DisplayName", "Leather"), ("MaxStack", 10));
            ItemConfig herbs = Item("Herbs", ("DisplayName", "Herbs"), ("MaxStack", 10));
            ItemConfig vegetables = Item("Vegetables", ("DisplayName", "Vegetables"), ("MaxStack", 5), ("HungerRestored", 18f), ("ThirstRestored", 6f));
            ItemConfig tea = Item("HerbalTea", ("DisplayName", "Herbal tea"), ("MaxStack", 3), ("ThirstRestored", 55f), ("PainReliefSeconds", 70f));
            ItemConfig stew = Item("Stew", ("DisplayName", "Stew"), ("MaxStack", 2), ("HungerRestored", 95f), ("ThirstRestored", 25f));

            // Keeps them at a distance, but only one at a time.
            WeaponConfig spear = Weapon("Spear", ("DisplayName", "Spear"), ("Kind", (int)WeaponKind.Melee), ("Damage", 46f), ("Range", 2.5f), ("SecondsBetweenShots", 0.7f), ("ArcDegrees", 38f), ("MaxHits", 45));
            WeaponConfig sledge = Weapon("Sledgehammer", ("DisplayName", "Sledgehammer"), ("Kind", (int)WeaponKind.Melee), ("Damage", 95f), ("Range", 1.95f), ("SecondsBetweenShots", 1.25f), ("ArcDegrees", 110f), ("MaxHits", 120));
            FightProperly(spear, Core.MeleeStyle.Blade, 5f, 1.1f);
            FightProperly(sledge, Core.MeleeStyle.Bat, 9f, 1.8f);
            foreach (WeaponConfig made in new[] { spear, sledge }) Set(made, "<Model>k__BackingField", FigureBuilder.SaveWeapon(made.name));
            ItemConfig spearItem = Item("SpearItem", ("DisplayName", "Spear"), ("MaxStack", 1), ("Weapon", spear));
            ItemConfig sledgeItem = Item("SledgehammerItem", ("DisplayName", "Sledgehammer"), ("MaxStack", 1), ("Weapon", sledge));
            ItemConfig pipeBomb = Item("PipeBomb", ("DisplayName", "Pipe bomb"), ("MaxStack", 4), ("Throws", (int)Core.ThrowKind.Grenade));
            FigureBuilder.ShapeThrown(pipeBomb);

            ItemConfig meat = Item("CookedMeat"), molotov = Item("Molotov"), liquor = Item("Liquor"), vest = Item("ArmorVest"), helmet = Item("ArmorHelmet"), kit = Item("MedicalKit");
            foreach (RecipeConfig recipe in new[]
            {
                Recipe("SpearRecipe", spearItem, 1, (wood, 2), (scrap, 1), (tape, 1)),
                Recipe("SledgehammerRecipe", sledgeItem, 1, (wood, 2), (scrap, 6), (tape, 1)),
                Recipe("PipeBombRecipe", pipeBomb, 1, (powder, 2), (scrap, 2), (nails, 5), (tape, 1)),
                Recipe("MolotovBatchRecipe", molotov, 3, (bottle, 3), (cloth, 2), (fuel, 1)),
                Recipe("PistolAmmoPowderRecipe", ammo, 24, (powder, 1), (scrap, 2)),
                Recipe("ShellsPowderRecipe", shells, 10, (powder, 1), (scrap, 2)),
                Recipe("RifleAmmoPowderRecipe", rifleAmmo, 14, (powder, 2), (scrap, 2)),
                Recipe("DisinfectantRecipe", disinfectant, 2, (liquor, 1), (herbs, 2)),
                Recipe("PainkillersRecipe", pills, 1, (herbs, 4)),
                Recipe("HerbalTeaRecipe", tea, 1, (water, 1), (herbs, 2)),
                Recipe("StewRecipe", stew, 1, (meat, 1), (vegetables, 2), (water, 1)),
                Recipe("MedicalKitRecipe", kit, 1, (firstAid, 2), (disinfectant, 1), (pills, 1)),
                Recipe("ArmorVestRecipe", vest, 1, (leather, 5), (scrap, 4), (tape, 2)),
                Recipe("ArmorHelmetRecipe", helmet, 1, (leather, 2), (scrap, 4), (tape, 1))
            })
            {
                AddRecipe(player, recipe);
                if (recipe.CraftSound.clips.Length > 0) continue;
                // The same as for an axe.
                var made = new SerializedObject(recipe);
                made.CopyFromSerializedProperty(Property(new SerializedObject(AssetDatabase.LoadAssetAtPath<RecipeConfig>($"{Root}/Configs/AxeRecipe.asset")), "<CraftSound>k__BackingField"));
                made.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach (string animal in new[] { "Deer", "Wolf", "Bear", "Boar", "Leopard" })
            {
                var config = new SerializedObject(AssetDatabase.LoadAssetAtPath<ZombieConfig>($"{Root}/Configs/{animal}Animal.asset"));
                Property(config, "<Hide>k__BackingField").objectReferenceValue = leather;
                config.ApplyModifiedPropertiesWithoutUndo();
            }

            foreach ((ItemConfig item, string name, float chance, int least, int most) in new[]
            {
                (nails, "GarageLoot", 0.5f, 5, 15), (nails, "ToolsLoot", 0.35f, 4, 12), (nails, "WarehouseLoot", 0.5f, 8, 20), (nails, "FarmLoot", 0.35f, 5, 12), (nails, "FactoryLoot", 0.45f, 8, 20), (nails, "DrawersLoot", 0.06f, 3, 8),
                (tape, "GarageLoot", 0.4f, 1, 2), (tape, "ToolsLoot", 0.22f, 1, 1), (tape, "WarehouseLoot", 0.3f, 1, 2), (tape, "HomeLoot", 0.1f, 1, 1), (tape, "DrawersLoot", 0.07f, 1, 1), (tape, "GasStationLoot", 0.25f, 1, 2), (tape, "FactoryLoot", 0.3f, 1, 2),
                (powder, "PoliceLoot", 0.3f, 1, 3), (powder, "MilitaryLoot", 0.5f, 2, 5), (powder, "CheckpointLoot", 0.35f, 1, 3), (powder, "CampLoot", 0.35f, 1, 4), (powder, "LockersLoot", 0.06f, 1, 2), (powder, "FarmLoot", 0.12f, 1, 2),
                (bottle, "DinerLoot", 0.5f, 1, 3), (bottle, "HomeLoot", 0.2f, 1, 2), (bottle, "FridgeLoot", 0.12f, 1, 2), (bottle, "MotelLoot", 0.25f, 1, 2), (bottle, "GasStationLoot", 0.25f, 1, 3), (bottle, "MarketLoot", 0.15f, 1, 2),
                (leather, "ClosetLoot", 0.06f, 1, 1), (leather, "CampLoot", 0.25f, 1, 3), (leather, "FarmLoot", 0.25f, 1, 3),
                (herbs, "CampLoot", 0.35f, 2, 4), (herbs, "FarmLoot", 0.45f, 2, 5), (herbs, "MedicineLoot", 0.12f, 1, 3), (herbs, "ChurchLoot", 0.3f, 1, 3), (herbs, "FridgeLoot", 0.06f, 1, 2),
                (vegetables, "FridgeLoot", 0.22f, 1, 3), (vegetables, "FarmLoot", 0.55f, 2, 4), (vegetables, "MarketLoot", 0.3f, 1, 3), (vegetables, "MarketShelfLoot", 0.1f, 1, 2), (vegetables, "DinerLoot", 0.35f, 1, 3),
                (sledgeItem, "GarageLoot", 0.07f, 1, 1), (sledgeItem, "FactoryLoot", 0.09f, 1, 1), (sledgeItem, "WarehouseLoot", 0.06f, 1, 1),
                (nails, "PrototypeLoot", 0.3f, 5, 10), (tape, "PrototypeLoot", 0.25f, 1, 1), (powder, "PrototypeLoot", 0.25f, 1, 2), (herbs, "PrototypeLoot", 0.3f, 1, 3)
            })
            {
                AddLoot(AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Configs/{name}.asset"), item, chance, least, most);
            }
        }

        /// <summary>Bottles that burn, grenades and gas.</summary>
        private static void CreateThrown(PlayerConfig player, ItemConfig cloth, ItemConfig scrap, ItemConfig disinfectant)
        {
            ItemConfig liquor = Item("Liquor", ("DisplayName", "Liquor"), ("MaxStack", 3), ("ThirstRestored", 6f), ("PainReliefSeconds", 40f));
            ItemConfig grenade = Item("Grenade", ("DisplayName", "Grenade"), ("MaxStack", 4), ("Throws", (int)Core.ThrowKind.Grenade));
            ItemConfig molotov = Item("Molotov", ("DisplayName", "Molotov cocktail"), ("MaxStack", 4), ("Throws", (int)Core.ThrowKind.Molotov));
            ItemConfig gas = Item("GasBomb", ("DisplayName", "Gas bomb"), ("MaxStack", 4), ("Throws", (int)Core.ThrowKind.Gas));
            FigureBuilder.ShapeThrown(grenade, molotov, gas);
            AddRecipe(player, Recipe("MolotovRecipe", molotov, 1, (liquor, 1), (cloth, 1)));
            AddRecipe(player, Recipe("GasBombRecipe", gas, 1, (disinfectant, 2), (scrap, 2)));
            foreach ((ItemConfig item, string name, float chance, int most) in new[]
            {
                (liquor, "HomeLoot", 0.15f, 1), (liquor, "ApartmentLoot", 0.18f, 1), (liquor, "MotelLoot", 0.35f, 2), (liquor, "DinerLoot", 0.4f, 2), (liquor, "MarketLoot", 0.18f, 2),
                (liquor, "MarketShelfLoot", 0.14f, 1), (liquor, "GasStationLoot", 0.3f, 2), (liquor, "FridgeLoot", 0.12f, 1), (liquor, "ChurchLoot", 0.3f, 2), (liquor, "DrawersLoot", 0.05f, 1),
                (liquor, "WarehouseLoot", 0.2f, 2), (liquor, "PrototypeLoot", 0.3f, 2), (liquor, "ZombiePockets", 0.04f, 1), (molotov, "CampLoot", 0.18f, 2),
                (grenade, "MilitaryLoot", 0.45f, 2), (grenade, "CheckpointLoot", 0.3f, 2), (grenade, "PoliceLoot", 0.15f, 1), (grenade, "CampLoot", 0.12f, 1), (grenade, "LockersLoot", 0.03f, 1),
                (grenade, "CopPockets", 0.05f, 1), (grenade, "PrototypeLoot", 0.15f, 1), (gas, "PoliceLoot", 0.14f, 1), (gas, "MilitaryLoot", 0.18f, 2), (gas, "HospitalLoot", 0.06f, 1)
            })
            {
                AddLoot(AssetDatabase.LoadAssetAtPath<LootTable>($"{Root}/Configs/{name}.asset"), item, chance, 1, most);
            }
        }

        /// <summary>For medicine from before there were wounds. Does nothing the second time.</summary>
        private static void Heals(ItemConfig item, Core.Treatment treatment, bool isForAll)
        {
            if (item.Treats != Core.Treatment.None) return;
            var serialized = new SerializedObject(item);
            Property(serialized, "<Treats>k__BackingField").intValue = (int)treatment;
            Property(serialized, "<TreatsWholeBody>k__BackingField").boolValue = isForAll;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Once, for a player from before version 2. Later changes made by hand stay.</summary>
        private static void WalkSlower(PlayerConfig player)
        {
            var serialized = new SerializedObject(player);
            SerializedProperty version = Property(serialized, "balanceVersion");
            if (version.intValue >= 2) return;
            version.intValue = 2;
            Property(serialized, "<MoveSpeed>k__BackingField").floatValue = 3.2f;
            Property(serialized, "<SprintMultiplier>k__BackingField").floatValue = 1.7f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Once, for a player from before version 3.</summary>
        private static void TurnSlower(PlayerConfig player)
        {
            var serialized = new SerializedObject(player);
            SerializedProperty version = Property(serialized, "balanceVersion");
            if (version.intValue >= 3) return;
            version.intValue = 3;
            Property(serialized, "<TurnDegreesPerSecond>k__BackingField").floatValue = 400f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Once, for a player from before version 4.</summary>
        private static void ClimbSlower(PlayerConfig player)
        {
            var serialized = new SerializedObject(player);
            SerializedProperty version = Property(serialized, "balanceVersion");
            if (version.intValue >= 4) return;
            version.intValue = 4;
            Property(serialized, "<VaultSeconds>k__BackingField").floatValue = 0.9f;
            Property(serialized, "<MinClimbSeconds>k__BackingField").floatValue = 0.5f;
            Property(serialized, "<ClimbSecondsPerMetre>k__BackingField").floatValue = 0.55f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Once, for a player from before version 6: slowly enough to see every hand and foot.</summary>
        private static void ClimbSmoothly(PlayerConfig player)
        {
            var serialized = new SerializedObject(player);
            SerializedProperty version = Property(serialized, "balanceVersion");
            if (version.intValue >= 6) return;
            version.intValue = 6;
            Property(serialized, "<VaultSeconds>k__BackingField").floatValue = 1.6f;
            Property(serialized, "<MinClimbSeconds>k__BackingField").floatValue = 1.1f;
            Property(serialized, "<ClimbSecondsPerMetre>k__BackingField").floatValue = 0.95f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Once, for a player from before version 5: on foot at the speed of a person, and needs for a day that is longer.</summary>
        private static void LiveSlower(PlayerConfig player)
        {
            var serialized = new SerializedObject(player);
            SerializedProperty version = Property(serialized, "balanceVersion");
            if (version.intValue >= 5) return;
            version.intValue = 5;
            foreach ((string name, float value) in new[]
            {
                ("MoveSpeed", 2.1f), ("SprintMultiplier", 1.75f), ("MeleeSpeedMultiplier", 1.06f), ("TurnDegreesPerSecond", 270f), ("SecondsToStarve", 1500f), ("SecondsToDehydrate", 1000f)
            }) Property(serialized, $"<{name}>k__BackingField").floatValue = value;
            var body = new Core.BodyHeatTuning();
            SerializedProperty heat = Property(serialized, "<BodyHeat>k__BackingField");
            foreach ((string name, float value) in new[]
            {
                ("bodySeconds", body.bodySeconds), ("secondsToFever", body.secondsToFever), ("secondsToRecover", body.secondsToRecover),
                ("freezingDamage", body.freezingDamage), ("heatStrokeDamage", body.heatStrokeDamage), ("feverDamage", body.feverDamage)
            }) heat.FindPropertyRelative(name).floatValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>A day of 40 minutes instead of 5. A number changed by hand stays.</summary>
        private static void PassTimeSlower()
        {
            var day = new SerializedObject(LoadOrCreate<DayConfig>($"{Root}/Configs/PrototypeDay.asset"));
            SerializedProperty seconds = Property(day, "secondsPerDay");
            if (Mathf.Approximately(seconds.floatValue, 300f)) seconds.floatValue = 2400f;
            var tuning = new Core.WeatherTuning();
            SerializedProperty weather = Property(day, "<Weather>k__BackingField");
            if (weather.FindPropertyRelative("minSeconds").floatValue <= 50f)
            {
                weather.FindPropertyRelative("minSeconds").floatValue = tuning.minSeconds;
                weather.FindPropertyRelative("maxSeconds").floatValue = tuning.maxSeconds;
                weather.FindPropertyRelative("changeSeconds").floatValue = tuning.changeSeconds;
            }

            day.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>For melee weapons that are not a knife. Does nothing the second time.</summary>
        private static void FightProperly(WeaponConfig weapon, Core.MeleeStyle style, float push, float stagger)
        {
            if (weapon.MeleeStyle == style) return;
            var serialized = new SerializedObject(weapon);
            Property(serialized, "<MeleeStyle>k__BackingField").intValue = (int)style;
            Property(serialized, "<StrongPush>k__BackingField").floatValue = push;
            Property(serialized, "<StaggerSeconds>k__BackingField").floatValue = stagger;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Zombies hear it further. A number changed by hand stays.</summary>
        private static void MakeLouder(WeaponConfig gun, float before, float after)
        {
            if (!Mathf.Approximately(gun.NoiseRange, before)) return;
            var serialized = new SerializedObject(gun);
            Property(serialized, "<NoiseRange>k__BackingField").floatValue = after;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>For guns that differ from the others. Does nothing the second time.</summary>
        private static void HoldProperly(WeaponConfig gun, Core.ReloadStyle style, bool hasScope)
        {
            if (gun.ReloadStyle == style) return;
            var serialized = new SerializedObject(gun);
            Property(serialized, "<ReloadStyle>k__BackingField").intValue = (int)style;
            if (hasScope)
            {
                Property(serialized, "<HasScope>k__BackingField").boolValue = true;
                Property(serialized, "<AimDistance>k__BackingField").floatValue = 10f;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Takes the full bag away, once, and puts enough cloth for the first one into the homes near the
        /// start. Later changes made by hand stay.
        /// </summary>
        private static void StartWithPockets(PlayerConfig player, ItemConfig cloth)
        {
            var serialized = new SerializedObject(player);
            SerializedProperty version = Property(serialized, "balanceVersion");
            if (version.intValue >= 1) return;
            version.intValue = 1;
            Property(serialized, "<InventorySlots>k__BackingField").intValue = 4;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            MoreCloth("PrototypeLoot", 0.7f, 2);
            MoreCloth("HomeLoot", 0.9f, 2);
            MoreCloth("MarketLoot", 0.5f, 1);

            void MoreCloth(string file, float chance, int min)
            {
                var table = new SerializedObject(LoadOrCreate<LootTable>($"{Root}/Configs/{file}.asset"));
                SerializedProperty entries = Property(table, "entries");
                for (int i = 0; i < entries.arraySize; i++)
                {
                    SerializedProperty entry = entries.GetArrayElementAtIndex(i);
                    if (entry.FindPropertyRelative("item").objectReferenceValue != cloth) continue;
                    entry.FindPropertyRelative("chance").floatValue = chance;
                    entry.FindPropertyRelative("min").intValue = min;
                    entry.FindPropertyRelative("max").intValue = 3;
                }

                table.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Adds a recipe at the end, unless the player already knows it.</summary>
        internal static void AddRecipe(PlayerConfig player, RecipeConfig recipe)
        {
            foreach (RecipeConfig known in player.Recipes)
            {
                if (known == recipe) return;
            }

            var serialized = new SerializedObject(player);
            Append(Property(serialized, "recipes")).objectReferenceValue = recipe;
            serialized.ApplyModifiedPropertiesWithoutUndo();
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

        internal static RecipeConfig Recipe(string file, ItemConfig result, int count,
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
            FigureBuilder.DressPlayer(FindInScene<PlayerCharacter>("Player").gameObject);
            AddDayNightToScene();
            AddCatalogToScene();
            AddHudToScene();
            AddStructuresToScene();
            AddDropsToScene();
            AddCutawayToScene();
            AddAudioToScene();
            AddBloodToScene();
            AddSaverToScene();
            AddRestToScene();
            AddWeatherToScene();
            AddHazardsToScene();
            AddArrivalToScene();
        }

        private static void AddArrivalToScene()
        {
            GameObject existing = GameObject.Find("Arrival");
            var stage = existing != null ? existing.GetComponent<ArrivalStage>() : new GameObject("Arrival").AddComponent<ArrivalStage>();
            Set(stage, "player", FindInScene<PlayerCharacter>("Player"));
            Set(stage, "birdBody", FigureBuilder.SaveWeapon("GullBody"));
            Set(stage, "birdWing", FigureBuilder.SaveWeapon("GullWing"));
            Set(stage, "birdMaterial", FigureBuilder.HeldMaterial());
            Set(stage, "gull", LoadSound("Gull"));
            Set(stage, "ringing", LoadSound("Ringing"));
            Set(stage, "drag", LoadSound("Drag"));
        }

        /// <summary>
        /// Invisible walls above the outer ones, once, so that nobody climbs out. Not part of the walkable
        /// area, which is made from other objects.
        /// </summary>
        internal static void CreateBorder(float halfSize)
        {
            if (GameObject.Find("Border") != null) return;
            const float height = 12f;
            var border = new GameObject("Border");
            for (int i = 0; i < 4; i++)
            {
                var wall = border.AddComponent<BoxCollider>();
                Vector3 side = Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward;
                wall.center = side * (halfSize + 0.5f) + Vector3.up * height / 2f;
                float length = halfSize * 2f + 2f;
                wall.size = i % 2 == 0 ? new Vector3(length, height, 1f) : new Vector3(1f, height, length);
            }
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
            var view = hud.GetComponent<GameHud>();
            bool isNew = view == null;
            if (isNew)
            {
                hud.AddComponent<UIDocument>().panelSettings = MenuBuilder.LoadOrCreatePanel();
                view = hud.AddComponent<GameHud>();
            }

            Set(view, "hoverSound", LoadSound("UiHover"));
            Set(view, "clickSound", LoadSound("UiClick"));
            // In the order of ArrivalKind.
            Set(view, "films", Array.ConvertAll(new[] { "Plane", "Ship", "Lab" }, name =>
            {
                string path = $"{Root}/Video/Arrival{name}.webm";
                var film = AssetDatabase.LoadAssetAtPath<UnityEngine.Video.VideoClip>(path);
                if (film == null) Debug.LogWarning($"No opening film at {path}. There will be a picture instead.");
                return (Object)film;
            }));
            if (!isNew) return;
            Set(view, "session", FindInScene<GameSession>("Game Session"));
            Set(view, "player", FindInScene<PlayerCharacter>("Player"));
        }

        private static void AddAudioToScene()
        {
            GameObject existing = GameObject.Find("Audio");
            if (existing != null)
            {
                Set(existing.GetComponent<GameAudio>(), "structures", FindInScene<StructureManager>("Structures"));
                return;
            }

            // The ear moves from the camera to the player.
            var camera = FindInScene<Camera>("Main Camera");
            Object.DestroyImmediate(camera.GetComponent<AudioListener>());
            var audio = new GameObject("Audio").AddComponent<GameAudio>();
            Set(audio, "bank", LoadOrCreate<SoundBank>(SoundBankPath));
            Set(audio, "session", FindInScene<GameSession>("Game Session"));
            Set(audio, "localPlayer", FindInScene<PlayerCharacter>("Player"));
            Set(audio, "spawner", FindInScene<ZombieSpawner>("Zombie Spawner"));
            Set(audio, "structures", FindInScene<StructureManager>("Structures"));
            Set(audio, "viewCamera", camera);
        }

        /// <summary>Also makes the beds of the town usable.</summary>
        private static void AddRestToScene()
        {
            GameObject town = GameObject.Find("Town");
            if (town != null)
            {
                foreach (Transform part in town.transform)
                {
                    if (part.name == "Bed" && part.GetComponent<Bed>() == null) part.gameObject.AddComponent<Bed>();
                }
            }

            GameObject existing = GameObject.Find("Rest");
            var rest = existing != null ? existing.GetComponent<RestManager>() : new GameObject("Rest").AddComponent<RestManager>();
            // A night of a longer day.
            var speed = new SerializedObject(rest);
            Property(speed, "sleepSpeed").floatValue = 70f;
            speed.ApplyModifiedPropertiesWithoutUndo();
            if (existing != null) return;
            Set(rest, "session", FindInScene<GameSession>("Game Session"));
            Set(rest, "spawner", FindInScene<ZombieSpawner>("Zombie Spawner"));
        }

        private static void AddWeatherToScene()
        {
            if (GameObject.Find("Weather") != null) return;
            const string shader = "Universal Render Pipeline/Unlit";
            Material rain = CreateMaterial("Rain", Color.white, shader);
            Material fog = CreateMaterial("Fog", Color.white, shader);
            TownBuilder.MakeTransparent(rain, 0.5f);
            TownBuilder.MakeTransparent(fog, 0.6f);
            var view = new GameObject("Weather").AddComponent<WeatherView>();
            Set(view, "session", FindInScene<GameSession>("Game Session"));
            Set(view, "viewCamera", FindInScene<Camera>("Main Camera"));
            Set(view, "rainMaterial", rain);
            Set(view, "fogMaterial", fog);
        }

        private static void AddHazardsToScene()
        {
            if (GameObject.Find("Hazards") != null) return;
            var hazards = new GameObject("Hazards").AddComponent<Hazards>();
            Set(hazards, "session", FindInScene<GameSession>("Game Session"));
            Set(hazards, "spawner", FindInScene<ZombieSpawner>("Zombie Spawner"));
            Set(hazards, "structures", FindInScene<StructureManager>("Structures"));
            Set(hazards, "glow", CreateParticleMaterial("FireGlow", true));
            Set(hazards, "smoke", CreateParticleMaterial("FireSmoke", false));
            Set(hazards, "held", FigureBuilder.HeldMaterial());
        }

        /// <summary>Every particle has a colour of its own, which only this shader shows.</summary>
        private static Material CreateParticleMaterial(string name, bool addsLight)
        {
            Material material = CreateMaterial(name, Color.white, "Universal Render Pipeline/Particles/Unlit");
            material.SetFloat("_Surface", 1f);
            // As in the list of the inspector: 0 covers, 2 adds.
            material.SetFloat("_Blend", addsLight ? 2f : 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)(addsLight ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent + (addsLight ? 1 : 0);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void AddSaverToScene()
        {
            if (GameObject.Find("Saves") != null) return;
            var saver = new GameObject("Saves").AddComponent<GameSaver>();
            Set(saver, "session", FindInScene<GameSession>("Game Session"));
            Set(saver, "player", FindInScene<PlayerCharacter>("Player"));
            Set(saver, "spawner", FindInScene<ZombieSpawner>("Zombie Spawner"));
            Set(saver, "structures", FindInScene<StructureManager>("Structures"));
            Set(saver, "drops", FindInScene<DroppedItems>("Dropped Items"));
        }

        private static void AddBloodToScene()
        {
            if (GameObject.Find("Blood") != null) return;
            var blood = new GameObject("Blood").AddComponent<Blood>();
            Set(blood, "session", FindInScene<GameSession>("Game Session"));
            Set(blood, "spawner", FindInScene<ZombieSpawner>("Zombie Spawner"));
            Set(blood, "material", CreateMaterial("Blood", new Color(0.23f, 0.02f, 0.02f)));
        }

        private static void AddStructuresToScene()
        {
            GameObject existing = GameObject.Find("Structures");
            StructureManager manager = existing != null
                ? existing.GetComponent<StructureManager>()
                : new GameObject("Structures").AddComponent<StructureManager>();
            Set(manager, "session", FindInScene<GameSession>("Game Session"));
            // The order is the number in network messages.
            Set(manager, "types", Array.ConvertAll(StructureFiles, file =>
                (Object)AssetDatabase.LoadAssetAtPath<StructureConfig>($"{Root}/Configs/{file}.asset")));
        }

        private static void AddCutawayToScene()
        {
            var camera = FindInScene<Camera>("Main Camera");
            if (camera.GetComponent<WallCutaway>() != null) return;
            Set(camera.gameObject.AddComponent<WallCutaway>(), "target", FindInScene<Transform>("Player"));
        }

        private static void AddDropsToScene()
        {
            GameObject existing = GameObject.Find("Dropped Items");
            DroppedItems drops = existing != null ? existing.GetComponent<DroppedItems>() : new GameObject("Dropped Items").AddComponent<DroppedItems>();
            Set(drops, "session", FindInScene<GameSession>("Game Session"));
            Set(drops, "prefab", CreateDropPrefab());
        }

        /// <summary>Shows the thing itself. At first it was a small sack for everything.</summary>
        private static DroppedItem CreateDropPrefab()
        {
            string path = $"{Root}/Prefabs/DroppedItem.prefab";
            var root = new GameObject("DroppedItem");
            var reach = root.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.up * 0.2f;
            reach.size = new Vector3(0.6f, 0.4f, 0.6f);
            var item = root.AddComponent<DroppedItem>();
            var shape = new GameObject("Shape").AddComponent<MeshFilter>();
            shape.transform.SetParent(root.transform, false);
            Set(item, "shape", shape);
            Set(item, "skin", shape.gameObject.AddComponent<MeshRenderer>());
            Set(item, "weaponMaterial", FigureBuilder.HeldMaterial());
            Set(item, "thingMaterial", FigureBuilder.ThingMaterial());

            // The scene is told again, because the parts of the prefab are new ones.
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<DroppedItem>();
        }

        private static void CreateStructures()
        {
            ItemConfig wood = Item("Wood");
            ItemConfig scrap = Item("Scrap");
            Material material = CreateMaterial("Structure", Color.white);

            Create("Barricade", new Vector3(2f, 1.1f, 0.3f), false, new[] { (wood, 2) },
                ("DisplayName", "Barricade"), ("MaxHealth", 250f));
            Create("WoodWall", new Vector3(2f, 2.2f, 0.3f), false, new[] { (wood, 4), (scrap, 1) },
                ("DisplayName", "Wooden wall"), ("MaxHealth", 600f), ("RepairShare", 0.25f));
            Create("SpikeTrap", new Vector3(2f, 0.4f, 1f), true, new[] { (wood, 1), (scrap, 2) },
                ("DisplayName", "Spike trap"), ("MaxHealth", 150f), ("RepairShare", 0.5f), ("IsTrap", true),
                ("TrapDamage", 20f));
            Create("Door", new Vector3(TownLayout.DoorWidth, 2.2f, 0.2f), false, new[] { (wood, 3), (scrap, 1) },
                ("DisplayName", "Door"), ("MaxHealth", 220f), ("RepairShare", 0.34f));

            ItemConfig cloth = Item("Cloth");
            Create("Bed", new Vector3(1.1f, 0.6f, 2.1f), false, new[] { (wood, 4), (cloth, 4) },
                ("DisplayName", "Bed"), ("MaxHealth", 150f), ("RepairShare", 0.4f));
            Create("StorageBox", new Vector3(1.2f, 0.75f, 0.7f), false, new[] { (wood, 4), (scrap, 2) },
                ("DisplayName", "Storage box"), ("MaxHealth", 300f), ("RepairShare", 0.3f));

            // Nobody bumps into it.
            Create("Campfire", new Vector3(1f, 0.6f, 1f), true, new[] { (wood, 3) },
                ("DisplayName", "Campfire"), ("MaxHealth", 240f), ("RepairShare", 0.35f));

            // It snaps shut once. Zombies cannot get out for a while, and people hurt their legs.
            Create("BearTrap", new Vector3(0.9f, 0.3f, 0.9f), true, new[] { (scrap, 4) },
                ("DisplayName", "Bear trap"), ("MaxHealth", 10f), ("RepairShare", 1f), ("IsTrap", true), ("TrapDamage", 70f), ("TrapWear", 10f), ("HoldSeconds", 7f));

            void Create(string file, Vector3 size, bool isTrap, (ItemConfig Item, int Count)[] cost,
                params (string Name, object Value)[] values)
            {
                string path = $"{Root}/Configs/{file}.asset";
                if (AssetDatabase.LoadAssetAtPath<StructureConfig>(path) != null) return;

                var config = LoadOrCreate<StructureConfig>(path, values);
                Set(config, "<Prefab>k__BackingField", CreateStructurePrefab(file, size, isTrap, material));
                Set(config, "<RepairItem>k__BackingField", wood);
                var serialized = new SerializedObject(config);
                Property(serialized, "<Size>k__BackingField").vector3Value = size;
                foreach ((ItemConfig item, int count) in cost)
                {
                    SerializedProperty part = Append(Property(serialized, "cost"));
                    part.FindPropertyRelative("item").objectReferenceValue = item;
                    part.FindPropertyRelative("count").intValue = count;
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        /// <summary>Two open bows with teeth around a plate.</summary>
        private static void SetJaws(GameObject root)
        {
            Material steel = CreateMaterial("Jaws", new Color(0.24f, 0.2f, 0.17f)), plate = CreateMaterial("JawsPlate", new Color(0.36f, 0.33f, 0.3f));
            Shape(PrimitiveType.Cylinder, root.transform, "Plate", Vector3.up * 0.05f, new Vector3(0.26f, 0.02f, 0.26f), plate, false);
            Shape(PrimitiveType.Cube, root.transform, "Spring", Vector3.up * 0.03f, new Vector3(1.05f, 0.04f, 0.09f), steel, false);
            const int teeth = 14;
            for (int i = 0; i < teeth; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 360f / teeth, 0f);
                GameObject bow = Shape(PrimitiveType.Cube, root.transform, "Bow", turn * new Vector3(0f, 0.05f, 0.38f), new Vector3(0.18f, 0.05f, 0.04f), steel, false);
                bow.transform.localRotation = turn;
                GameObject tooth = Shape(PrimitiveType.Cube, root.transform, "Tooth", turn * new Vector3(0f, 0.11f, 0.36f), new Vector3(0.035f, 0.12f, 0.03f), plate, false);
                tooth.transform.localRotation = turn * Quaternion.Euler(-25f, 0f, 0f);
            }

            var look = new SerializedObject(root.GetComponent<Structure>());
            Property(look, "hasOwnColors").boolValue = true;
            look.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Structure CreateStructurePrefab(string name, Vector3 size, bool isTrap, Material material)
        {
            string path = $"{Root}/Prefabs/{name}.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<Structure>(path);
            if (existing != null) return existing;

            var root = new GameObject(name);
            var box = root.AddComponent<BoxCollider>();
            box.size = size;
            box.center = Vector3.up * size.y / 2f;
            box.isTrigger = isTrap;
            root.AddComponent<Structure>();
            if (name == "Door")
            {
                AddLeaves(root, size, material);
            }
            else if (name == "Campfire")
            {
                AddFire(root);
            }
            else if (name == "Bed" || name == "StorageBox")
            {
                Furnish(root, name == "Bed", size);
            }
            else if (name == "BearTrap")
            {
                SetJaws(root);
            }
            else if (isTrap)
            {
                Shape(PrimitiveType.Cube, root.transform, "Base", Vector3.up * 0.04f,
                    new Vector3(size.x, 0.08f, size.z), material, false);
                for (int i = 0; i < 10; i++)
                {
                    var place = new Vector3((i % 5 - 2) * size.x / 5.5f, size.y / 2f, i < 5 ? -0.25f : 0.25f);
                    GameObject spike = Shape(PrimitiveType.Cube, root.transform, "Spike", place,
                        new Vector3(0.07f, size.y, 0.07f), material, false);
                    spike.transform.localRotation = Quaternion.Euler(i < 5 ? 18f : -18f, 45f, 0f);
                }
            }
            else
            {
                // Planks between two posts.
                int planks = Mathf.RoundToInt(size.y / 0.37f);
                for (int i = 0; i < planks; i++)
                {
                    float y = (i + 0.5f) * size.y / planks;
                    GameObject plank = Shape(PrimitiveType.Cube, root.transform, "Plank", Vector3.up * y,
                        new Vector3(size.x, size.y / planks * 0.82f, 0.1f), material, false);
                    plank.transform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 1.5f : -1.5f);
                }

                foreach (float side in new[] { -1f, 1f })
                {
                    Shape(PrimitiveType.Cube, root.transform, "Post",
                        new Vector3(side * (size.x / 2f - 0.12f), size.y / 2f, 0f),
                        new Vector3(0.16f, size.y, size.z), material, false);
                }
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Structure>();
        }

        /// <summary>With their own colours, unlike what is made of planks only.</summary>
        private static void Furnish(GameObject root, bool isBed, Vector3 size)
        {
            Material wood = CreateMaterial("BuiltWood", new Color(0.42f, 0.29f, 0.17f));
            if (isBed)
            {
                root.AddComponent<Bed>();
                Material sheet = CreateMaterial("BuiltSheet", new Color(0.74f, 0.71f, 0.63f));
                Material blanket = CreateMaterial("BuiltBlanket", new Color(0.27f, 0.34f, 0.3f));
                Part("Frame", wood, 0f, 0.2f, 0f, size.x, 0.18f, size.z);
                Part("Mattress", sheet, 0f, 0.38f, 0f, size.x - 0.06f, 0.2f, size.z - 0.1f);
                Part("Blanket", blanket, 0f, 0.4f, 0.25f, size.x, 0.2f, size.z - 0.62f);
                Part("Pillow", sheet, 0f, 0.52f, -size.z / 2f + 0.3f, size.x * 0.65f, 0.1f, 0.34f);
                Part("Head", wood, 0f, 0.42f, -size.z / 2f + 0.03f, size.x, 0.84f, 0.07f);
            }
            else
            {
                root.AddComponent<Storage>();
                Material metal = CreateMaterial("BuiltMetal", new Color(0.24f, 0.25f, 0.26f));
                Part("Box", wood, 0f, 0.29f, 0f, size.x - 0.04f, 0.56f, size.z - 0.04f);
                Part("Lid", wood, 0f, 0.65f, 0f, size.x, 0.16f, size.z);
                foreach (float side in new[] { -0.36f, 0.36f })
                {
                    Part("Band", metal, side * size.x, 0.37f, 0f, 0.07f, 0.74f, size.z + 0.02f);
                }

                Part("Lock", metal, 0f, 0.55f, size.z / 2f, 0.13f, 0.16f, 0.05f);
            }

            KeepColors(root);

            void Part(string name, Material material, float x, float y, float z, float width, float height, float depth) =>
                Shape(PrimitiveType.Cube, root.transform, name, new Vector3(x, y, z), new Vector3(width, height, depth), material, false);
        }

        private static void KeepColors(GameObject root)
        {
            var serialized = new SerializedObject(root.GetComponent<Structure>());
            Property(serialized, "hasOwnColors").boolValue = true;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Logs in a ring of stones, and flames that the campfire moves.</summary>
        private static void AddFire(GameObject root)
        {
            Material stone = CreateMaterial("FireStone", new Color(0.33f, 0.32f, 0.31f));
            Material log = CreateMaterial("FireLog", new Color(0.2f, 0.13f, 0.08f));
            for (int i = 0; i < 9; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 40f, 0f);
                GameObject part = Shape(PrimitiveType.Cube, root.transform, "Stone", turn * Vector3.forward * 0.42f + Vector3.up * 0.07f,
                    new Vector3(0.22f, 0.15f + i % 3 * 0.03f, 0.16f), stone, false);
                part.transform.localRotation = turn * Quaternion.Euler(0f, i % 2 * 20f, 8f);
            }

            for (int i = 0; i < 4; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, i * 90f + 20f, 0f);
                GameObject part = Shape(PrimitiveType.Cube, root.transform, "Log", turn * Vector3.forward * 0.13f + Vector3.up * 0.17f,
                    new Vector3(0.09f, 0.09f, 0.44f), log, false);
                part.transform.localRotation = turn * Quaternion.Euler(38f, 0f, 0f);
            }

            var campfire = new SerializedObject(root.AddComponent<Campfire>());
            SerializedProperty flames = Property(campfire, "flames");
            const string shader = "Universal Render Pipeline/Unlit";
            Material outer = CreateMaterial("FlameOuter", new Color(0.95f, 0.36f, 0.06f), shader);
            Material inner = CreateMaterial("FlameInner", new Color(1f, 0.78f, 0.25f), shader);
            for (int i = 0; i < 5; i++)
            {
                float height = i == 0 ? 0.42f : 0.26f + i % 2 * 0.06f;
                Vector3 place = i == 0 ? Vector3.zero : Quaternion.Euler(0f, i * 90f, 0f) * Vector3.forward * 0.13f;
                Transform flame = Child(root.transform, "Flame", place + Vector3.up * 0.14f);
                // A square on its corner is a tongue of fire.
                GameObject tongue = Shape(PrimitiveType.Cube, flame, "Tongue", Vector3.up * height * 0.6f,
                    Vector3.one * height * 0.6f, i == 0 ? inner : outer, false);
                tongue.transform.localRotation = Quaternion.FromToRotation(Vector3.one, Vector3.up);
                Append(flames).objectReferenceValue = flame;
            }

            var glow = Child(root.transform, "Glow", Vector3.up * 0.9f).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.6f, 0.28f);
            glow.range = 8f;
            glow.intensity = 5f;
            Property(campfire, "glow").objectReferenceValue = glow;
            campfire.ApplyModifiedPropertiesWithoutUndo();
            KeepColors(root);
        }

        /// <summary>Two halves of a door that turn at the outer edges.</summary>
        private static void AddLeaves(GameObject root, Vector3 size, Material material)
        {
            Transform left = CreateLeaf(-1f);
            Transform right = CreateLeaf(1f);
            var door = root.AddComponent<Door>();
            Set(door, "leftHinge", left);
            Set(door, "rightHinge", right);

            Transform CreateLeaf(float side)
            {
                float width = size.x / 2f - 0.03f;
                Transform hinge = Child(root.transform, "Hinge", new Vector3(side * size.x / 2f, 0f, 0f));
                Shape(PrimitiveType.Cube, hinge, "Leaf", new Vector3(-side * width / 2f, size.y / 2f, 0f),
                    new Vector3(width, size.y, 0.08f), material, false);
                Shape(PrimitiveType.Cube, hinge, "Handle", new Vector3(-side * (width - 0.12f), size.y * 0.48f, 0f),
                    new Vector3(0.06f, 0.16f, 0.18f), material, false);
                return hinge;
            }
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
            FillSet("tailRoom", "TailRoom");
            FillSet("tailHall", "TailHall");
            FillSet("tailStreet", "TailStreet");
            FillSet("tailField", "TailField");
            FillSet("footstep", "Footstep1", "Footstep2", "Footstep3", "Footstep4");
            FillSet("playerHurt", "PlayerHurt1", "PlayerHurt2");
            FillSet("playerDeath", "PlayerDeath");
            FillSet("pickup", "Pickup");
            FillSet("use", "Use");
            FillSet("search", "Pickup");
            FillSet("levelUp", "LevelUp");
            FillSet("zombieGroan", "ZombieGroan1", "ZombieGroan2", "ZombieGroan3", "ZombieGroan4");
            FillSet("zombieAttack", "ZombieAttack1", "ZombieAttack2", "ZombieAttack3");
            FillSet("zombieDeath", "ZombieDeath1", "ZombieDeath2");
            FillSet("zombieScream", "ZombieScream");
            FillSet("zombieBurst", "Burst");
            FillSet("structureWork", "Hit1", "Hit2");
            FillSet("structureHit", "Hit2", "Hit3");
            FillSet("structureBreak", "Hit1", "Hit3");
            FillSet("doorOpen", "Swing");
            FillSet("doorClose", "Hit2");
            FillSet("glass", "Glass");
            FillSet("heartbeat", "Heartbeat");
            FillSet("pour", "Pour");
            GiveVoice("Boar", "Grunt1", "Grunt2", "Grunt3");
            GiveVoice("Snake", "Hiss1", "Hiss2");
            Calm("Snake", 0.45f, 12f);
            FillSet("thunder", "Thunder1", "Thunder2");
            FillSet("cough", "Cough1", "Cough2");
            FillLoop("rain", "Rain");
            FillLoop("wind", "Wind");
            FillLoop("fire", "Fire");
            FillLoop("engine", "Engine");
            FillLoop("helicopter", "Helicopter");
            FillSet("tailFar", "TailFar");
            FillLoop("chainsawIdle", "ChainsawIdle");
            FillLoop("chainsawRun", "ChainsawRun");
            FillSet("radio", "Radio");
            FillSet("crash", "Crash1", "Crash2");
            FillSet("crashWood", "CrashWood1", "CrashWood2");
            FillSet("crashStone", "CrashStone");
            FillSet("knockBin", "KnockBin");
            FillSet("knockPole", "KnockPole");
            FillSet("vault", "Pickup");
            FillSet("chop", "Chop1", "Chop2", "Chop3");
            FillSet("treeFall", "TreeFall");
            FillSet("throwing", "Throw");
            FillSet("explosion", "Explosion");
            FillSet("bottle", "BottleFire");
            FillSet("gas", "GasLeak");
            FillSet("grenadeLands", "Clank");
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
            FillWeapon("Machete", "Swing");
            FillWeapon("Axe", "Swing");
            FillWeapon("HuntingRifle", "Rifle");
            FillWeapon("AssaultRifle", "AssaultRifle");
            FillWeapon("SniperRifle", "Rifle");
            FillWeapon("Chainsaw", "Swing");
            foreach (string blunt in new[] { "Fists", "CrashAxe", "Crowbar", "Extinguisher", "Wrench" }) FillWeapon(blunt, "Swing");
            SoundPacks.UseGunMixes();

            void GiveVoice(string animal, params string[] sounds)
            {
                var config = new SerializedObject(LoadOrCreate<ZombieConfig>($"{Root}/Configs/{animal}Animal.asset"));
                SerializedProperty clips = Property(config, "<Voice>k__BackingField").FindPropertyRelative("clips");
                if (clips.arraySize > 0) return;
                foreach (string sound in sounds) Append(clips).objectReferenceValue = LoadSound(sound);
                config.ApplyModifiedPropertiesWithoutUndo();
            }

            // Once, because a snake was as loud as a horde.
            void Calm(string animal, float volume, float range)
            {
                const float loud = 30f;
                var config = new SerializedObject(LoadOrCreate<ZombieConfig>($"{Root}/Configs/{animal}Animal.asset"));
                SerializedProperty voice = Property(config, "<Voice>k__BackingField");
                if (voice.FindPropertyRelative("range").floatValue != loud) return;
                voice.FindPropertyRelative("volume").floatValue = volume;
                voice.FindPropertyRelative("range").floatValue = range;
                config.ApplyModifiedPropertiesWithoutUndo();
            }

            void FillSet(string field, params string[] sounds)
            {
                SerializedProperty clips = Property(bank, field).FindPropertyRelative("clips");
                // A link to a deleted file counts as empty.
                if (clips.arraySize > 0 && clips.GetArrayElementAtIndex(0).objectReferenceValue != null) return;
                clips.ClearArray();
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

        /// <summary>Links every item to the picture with its name. One chosen by hand stays.</summary>
        private static void AddPictures()
        {
            foreach (string guid in AssetDatabase.FindAssets($"t:{nameof(ItemConfig)}", new[] { $"{Root}/Configs" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemConfig>(AssetDatabase.GUIDToAssetPath(guid));
                if (item.Picture != null) continue;
                var picture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{Root}/Textures/Items/{item.name}.png");
                if (picture == null) Debug.LogWarning($"No picture for {item.name}. tools/art/generate_items.py makes them.");
                else Set(item, "<Picture>k__BackingField", picture);
            }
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

        /// <summary>Sets auto-properties by name.</summary>
        private static void Assign(ScriptableObject asset, params (string Name, object Value)[] values)
        {
            var serialized = new SerializedObject(asset);
            foreach ((string name, object value) in values)
            {
                SerializedProperty property = Property(serialized, $"<{name}>k__BackingField");
                switch (value)
                {
                    case int number: property.intValue = number; break;
                    case float number: property.floatValue = number; break;
                    case bool flag: property.boolValue = flag; break;
                    case string text: property.stringValue = text; break;
                    case Vector3 vector: property.vector3Value = vector; break;
                    case Object reference: property.objectReferenceValue = reference; break;
                    default: throw new ArgumentException($"Unsupported value for {name} in {asset.name}");
                }
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Loads the asset, or creates it with the given auto-property values.</summary>
        internal static T LoadOrCreate<T>(string path, params (string Name, object Value)[] values)
            where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);

            Assign(asset, values);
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
