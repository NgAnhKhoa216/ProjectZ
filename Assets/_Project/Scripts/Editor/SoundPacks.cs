using System;
using System.Linq;
using ProjectZ.Gameplay;
using UnityEditor;
using UnityEngine;

namespace ProjectZ.Editor
{
    /// <summary>Replaces generated sounds with recordings from the two folders below. See ASSET_LICENSES.md.</summary>
    internal static class SoundPacks
    {
        private const string FootstepFolder = PrototypeSetup.Root + "/Audio/Footsteps";
        private const string ZombieFolder = PrototypeSetup.Root + "/Audio/Zombies";

        [MenuItem("Project Z/Use Recorded Sounds")]
        private static void Run()
        {
            AssetDatabase.Refresh();
            var bank = new SerializedObject(
                PrototypeSetup.LoadOrCreate<SoundBank>(PrototypeSetup.SoundBankPath));

            AudioClip[] footsteps = LoadFolder(FootstepFolder);
            Replace(bank, "footstep", footsteps);

            // The files are only numbered. Short ones suit an attack, long ones a groan, and the rest a death.
            AudioClip[] zombies = LoadFolder(ZombieFolder);
            int third = zombies.Length / 3;
            Replace(bank, "zombieAttack", zombies.Take(third).ToArray());
            Replace(bank, "zombieDeath", zombies.Skip(third).Take(third).ToArray());
            Replace(bank, "zombieGroan", zombies.Skip(third * 2).ToArray());

            bank.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log($"Project Z: using {footsteps.Length} recorded footsteps and {zombies.Length} zombie sounds. " +
                "To move a sound to another group, edit Configs/Sounds.");
        }

        /// <summary>All sounds of a folder, shortest first. None when the folder does not exist.</summary>
        private static AudioClip[] LoadFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return Array.Empty<AudioClip>();
            return AssetDatabase.FindAssets("t:AudioClip", new[] { folder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(clip => clip.length).ToArray();
        }

        private static void Replace(SerializedObject bank, string set, AudioClip[] clips)
        {
            if (clips.Length == 0)
            {
                Debug.LogWarning($"Project Z: no recorded sounds for '{set}', so the current ones stay.");
                return;
            }

            SerializedProperty list = PrototypeSetup.Property(bank, set).FindPropertyRelative("clips");
            list.arraySize = clips.Length;
            for (int i = 0; i < clips.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = clips[i];
        }
    }
}
