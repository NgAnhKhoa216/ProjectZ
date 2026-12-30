using System;
using System.Collections.Generic;
using System.Linq;
using ProjectZ.Gameplay;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectZ.Editor
{
    /// <summary>
    /// Puts the recordings that tools/audio/fetch_recordings.py sorted into folders where they belong.
    /// A folder that is missing leaves the current sounds in place. See ASSET_LICENSES.md.
    /// </summary>
    internal static class SoundPacks
    {
        // Item file, folder of its pickup sound, folder of its use sound. Ammo and materials are not used by hand.
        private static readonly (string Item, string Pickup, string Use)[] Items =
        {
            ("PistolAmmo", "Ammo", null),
            ("ShotgunShells", "Ammo", null),
            ("Bandage", "Cloth", "Bandage"),
            ("CannedFood", "Can", "Eat"),
            ("WaterBottle", "Bottle", "Drink"),
            ("Cloth", "Cloth", null),
            ("Wood", "Wood", null),
            ("Scrap", "Metal", null),
            ("SpikedBatItem", "Wood", "Wood"),
            ("ShotgunItem", "Gun", "RackShotgun"),
            ("PistolItem", "Gun", "Magazine"),
            ("SmgItem", "Gun", "Magazine"),
            ("RifleAmmo", "Ammo", null),
            ("FirstAidKit", "Cloth", "Bandage"),
            ("HuntingRifleItem", "Gun", "Magazine"),
            ("AssaultRifleItem", "Gun", "Magazine"),
            ("MacheteItem", "Metal", "Metal"),
            ("AxeItem", "Wood", "Wood"),
            ("RawMeat", "Punch", "Eat"),
            ("CookedMeat", "Cloth", "Eat")
        };

        private static readonly (string Recipe, string Craft)[] Recipes =
        {
            ("BandageRecipe", "Cloth"),
            ("SpikedBatRecipe", "Craft"),
            ("AxeRecipe", "Craft"),
            ("PistolAmmoRecipe", "Craft"),
            ("ShellsRecipe", "Craft"),
            ("RifleAmmoRecipe", "Craft"),
            ("FirstAidKitRecipe", "Cloth"),
            ("CookedMeatRecipe", "Craft"),
            ("SmallBagRecipe", "Cloth"),
            ("BackpackRecipe", "Cloth"),
            ("HikingPackRecipe", "Cloth")
        };

        private static readonly (string Weapon, string Reload)[] Weapons =
        {
            ("Pistol", "LoadPistol"),
            ("Smg", "LoadSmg"),
            ("Shotgun", "LoadShotgun"),
            ("HuntingRifle", "LoadRifle"),
            ("SniperRifle", "LoadSniper"),
            ("AssaultRifle", "LoadAssault")
        };

        private static readonly (string Weapon, string Draw)[] Draws =
        {
            ("Pistol", "Magazine"),
            ("Smg", "Magazine"),
            ("Shotgun", "RackShotgun"),
            ("HuntingRifle", "Magazine"),
            ("SniperRifle", "Magazine"),
            ("Chainsaw", "Gun"),
            ("AssaultRifle", "Magazine"),
            ("Knife", "Gun"),
            ("Machete", "Blade"),
            ("SpikedBat", "Wood"),
            ("Axe", "Wood")
        };

        private static readonly (string Weapon, string Shot)[] Shots =
        {
            ("Pistol", "GunPistol"),
            ("Smg", "GunSmg"),
            ("Shotgun", "GunShotgun"),
            ("HuntingRifle", "GunRifle"),
            ("AssaultRifle", "GunAssault"),
            ("SniperRifle", "GunSniper"),
            ("Machete", "Blade")
        };

        private static readonly (string Animal, string Voice)[] Animals =
        {
            ("WolfAnimal", "Wolf"),
            ("InfectedWolfAnimal", "Wolf"),
            ("BearAnimal", "Bear"),
            // The snarl of a dog comes close to a large cat.
            ("LeopardAnimal", "Wolf"),
            ("InfectedBearAnimal", "Bear")
        };

        /// <summary>Only on this computer, because they may not be shared as files. See tools/audio/mix_reloads.py.</summary>
        private const string OwnSounds = PrototypeSetup.Root + "/Audio/MyGuns";

        private static readonly SortedSet<string> Missing = new SortedSet<string>();

        [MenuItem("Project Z/Use Recorded Sounds")]
        private static void Run()
        {
            AssetDatabase.Refresh();
            Missing.Clear();

            var bank = PrototypeSetup.LoadOrCreate<SoundBank>(PrototypeSetup.SoundBankPath);
            Replace(bank, "footstep", LoadFolder("Footsteps"));
            Replace(bank, "zombieHit", LoadFolder("Punch"));
            Replace(bank, "playerHurt", LoadFolder("Hurt"));
            Replace(bank, "playerDeath", LoadFolder("Death"));

            Replace(bank, "zombieScream", LoadFolder("Scream"));
            Replace(bank, "search", LoadFolder("Cloth"));
            // Never without one: an earlier pack only had taps on glass, and is gone.
            AudioClip[] glass = LoadFolder("GlassSmash");
            Replace(bank, "glass", glass.Length > 0 ? glass : new[] { PrototypeSetup.LoadSound("Glass") });
            Replace(bank, "vault", LoadFolder("Cloth"));
            Replace(bank, "doorOpen", LoadFolder("DoorOpen"));
            Replace(bank, "doorClose", LoadFolder("DoorClose"));
            Replace(bank, "structureWork", LoadFolder("Craft"));
            Replace(bank, "structureHit", LoadFolder("Wood"));
            Replace(bank, "structureBreak", LoadFolder("Wood"));

            // The files are only numbered. Short ones suit an attack, long ones a groan, and the rest a death.
            AudioClip[] zombies = LoadFolder("Zombies");
            int third = zombies.Length / 3;
            Replace(bank, "zombieAttack", zombies.Take(third).ToArray());
            Replace(bank, "zombieDeath", zombies.Skip(third).Take(third).ToArray());
            Replace(bank, "zombieGroan", zombies.Skip(third * 2).ToArray());

            foreach ((string item, string pickup, string use) in Items)
            {
                var config = Load<ItemConfig>(item);
                Replace(config, "<PickupSound>k__BackingField", LoadFolder(pickup));
                if (use != null) Replace(config, "<UseSound>k__BackingField", LoadFolder(use));
            }

            foreach ((string recipe, string craft) in Recipes)
            {
                Replace(Load<RecipeConfig>(recipe), "<CraftSound>k__BackingField", LoadFolder(craft));
            }

            foreach ((string weapon, string reload) in Weapons)
            {
                Replace(Load<WeaponConfig>(weapon), "<ReloadSound>k__BackingField", LoadFolder(reload));
            }

            foreach ((string weapon, string draw) in Draws)
            {
                Replace(Load<WeaponConfig>(weapon), "<DrawSound>k__BackingField", LoadFolder(draw));
            }

            foreach ((string weapon, string shot) in Shots)
            {
                Replace(Load<WeaponConfig>(weapon), "<AttackSounds>k__BackingField", LoadFolder(shot));
            }

            // A short swish for the light knife, and a long one for the heavy bat.
            AudioClip[] swishes = LoadFolder("Swish");
            int few = Mathf.Min(4, swishes.Length);
            Replace(Load<WeaponConfig>("Knife"), "<AttackSounds>k__BackingField", swishes.Take(few).ToArray());
            Replace(Load<WeaponConfig>("SpikedBat"), "<AttackSounds>k__BackingField",
                swishes.Skip(swishes.Length - few).ToArray());

            foreach ((string animal, string voice) in Animals)
            {
                Replace(Load<ZombieConfig>(animal), "<Voice>k__BackingField", LoadFolder(voice));
            }

            AssetDatabase.SaveAssets();
            if (Missing.Count == 0) Debug.Log("Project Z: all recorded sounds are in use.");
            else Debug.LogWarning($"Project Z: no recordings in Audio/{string.Join(", Audio/", Missing)}. " +
                "Those keep their current sound. Run tools/audio/fetch_recordings.py to get them.");
        }

        /// <summary>Gives every gun its own shot and reload, made by tools/audio/mix_reloads.py.</summary>
        internal static void UseGunMixes()
        {
            foreach ((string weapon, string reload) in Weapons)
            {
                var config = Load<WeaponConfig>(weapon);
                Replace(config, "<ReloadSound>k__BackingField", LoadFolder(reload));
                // In step with the hands.
                var serialized = new SerializedObject(config);
                PrototypeSetup.Property(serialized, "<ReloadSound>k__BackingField").FindPropertyRelative("pitchVariation").floatValue = 0.01f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            var bank = new SerializedObject(PrototypeSetup.LoadOrCreate<SoundBank>(PrototypeSetup.SoundBankPath));
            foreach ((string field, string loop) in new[] { ("chainsawIdle", "ChainsawIdle"), ("chainsawRun", "ChainsawRun") })
            {
                if (AssetDatabase.IsValidFolder($"{OwnSounds}/{loop}")) PrototypeSetup.Property(bank, field).objectReferenceValue = LoadFolder(loop)[0];
            }

            bank.ApplyModifiedPropertiesWithoutUndo();
            foreach ((string weapon, string shot) in Shots)
            {
                if (!shot.StartsWith("Gun")) continue;
                var config = Load<WeaponConfig>(weapon);
                Replace(config, "<AttackSounds>k__BackingField", LoadFolder(shot));
                // People hear it from further away than zombies understand it.
                const float further = 2.2f;
                var serialized = new SerializedObject(config);
                PrototypeSetup.Property(serialized, "<AttackSounds>k__BackingField").FindPropertyRelative("range").floatValue = config.NoiseRange * further;
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static T Load<T>(string file) where T : ScriptableObject
        {
            string path = $"{PrototypeSetup.Root}/Configs/{file}.asset";
            var config = AssetDatabase.LoadAssetAtPath<T>(path);
            if (config == null) throw new InvalidOperationException($"{path} is missing. Run Set Up Prototype first.");
            return config;
        }

        /// <summary>All sounds of a folder, shortest first. A folder with the same name in MyGuns wins.</summary>
        private static AudioClip[] LoadFolder(string name)
        {
            string folder = $"{OwnSounds}/{name}";
            if (!AssetDatabase.IsValidFolder(folder)) folder = $"{PrototypeSetup.Root}/Audio/{name}";
            AudioClip[] clips = !AssetDatabase.IsValidFolder(folder)
                ? Array.Empty<AudioClip>()
                : AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                    .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                    .OrderBy(clip => clip.length).ToArray();
            if (clips.Length == 0) Missing.Add(name);
            return clips;
        }

        private static void Replace(Object owner, string set, AudioClip[] clips)
        {
            if (clips.Length == 0) return;
            var serialized = new SerializedObject(owner);
            SerializedProperty list = PrototypeSetup.Property(serialized, set).FindPropertyRelative("clips");
            list.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
