using System;
using ProjectZ.Network;
using ProjectZ.UI;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using static ProjectZ.Editor.PrototypeSetup;

namespace ProjectZ.Editor
{
    /// <summary>Creates the Menu scene, which holds the main menu and the LAN room.</summary>
    internal static class MenuBuilder
    {
        internal const string ScenePath = Root + "/Scenes/Menu.unity";

        private const string ThemePath = Root + "/UI/RuntimeTheme.tss";
        private const string PanelPath = Root + "/UI/MenuPanel.asset";

        /// <summary>Opens the menu, building it first when it does not exist. Delete the scene to rebuild it.</summary>
        internal static void CreateIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                AddMusic();
                SaveOpenScene(ScenePath);
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camera = new GameObject("Main Camera") { tag = "MainCamera" }.AddComponent<Camera>();
            camera.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.06f, 0.07f);

            // A NetworkManager must sit on a root object.
            var network = new GameObject("Network");
            network.AddComponent<UnityTransport>();
            network.AddComponent<NetworkManager>();
            var session = network.AddComponent<RoomSession>();

            var menu = new GameObject("Menu");
            menu.AddComponent<UIDocument>().panelSettings = LoadOrCreatePanel();
            Set(menu.AddComponent<MenuScreen>(), "session", session);

            AddMusic();
            SaveOpenScene(ScenePath);
        }

        private static void AddMusic()
        {
            GameObject menu = GameObject.Find("Menu");
            if (menu == null) throw new InvalidOperationException($"{ScenePath} has no 'Menu' object");
            var music = menu.GetComponent<AudioSource>();
            if (music == null) music = menu.AddComponent<AudioSource>();
            // Not the calm music of the game: it is so low that the speakers of a laptop cannot play it.
            music.clip = LoadSound("MusicMenu");
            music.loop = true;
            // MenuScreen lets it come slowly.
            music.volume = 0f;
            var screen = menu.GetComponent<MenuScreen>();
            Set(screen, "hoverSound", LoadSound("UiHover"));
            Set(screen, "clickSound", LoadSound("UiClick"));
        }

        internal static PanelSettings LoadOrCreatePanel()
        {
            var panel = LoadOrCreate<PanelSettings>(PanelPath);
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null) throw new InvalidOperationException($"Theme not found: {ThemePath}");
            panel.themeStyleSheet = theme;
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1280, 720);
            panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            panel.match = 1f;
            EditorUtility.SetDirty(panel);
            AssetDatabase.SaveAssets();
            return panel;
        }
    }
}
