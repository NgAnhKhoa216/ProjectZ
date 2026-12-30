using System;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>The settings, shown in the main menu and in the pause menu. Every change counts at once.</summary>
    internal sealed class SettingsPage : VisualElement
    {
        public SettingsPage(Action onBack)
        {
            AddVolume("Volume", GameSettings.Master, GameSettings.SetMaster);
            AddVolume("Sounds", GameSettings.Effects, GameSettings.SetEffects);
            AddVolume("Music", GameSettings.Music, GameSettings.SetMusic);
            AddSlider("View distance", GameSettings.View, GameSettings.MinView, GameSettings.MaxView, GameSettings.SetView);
            AddSwitch("Fullscreen", Screen.fullScreen, GameSettings.SetFullscreen);
            AddSwitch("VSync", GameSettings.IsVSyncOn, GameSettings.SetVSync);
            AddSwitch("Show FPS", GameSettings.IsFpsShown, GameSettings.SetFpsShown);
            Add(UiStyle.CreateButton("Back", () =>
            {
                // Otherwise Unity only writes them on a normal exit, and a crash would lose them.
                PlayerPrefs.Save();
                onBack();
            }, true));
        }

        private void AddVolume(string title, float value, Action<float> set) => AddSlider(title, value, 0f, 1f, set);

        private void AddSlider(string title, float value, float min, float max, Action<float> set)
        {
            Label label = UiStyle.CreateText("", 15, TextAnchor.MiddleLeft);
            label.style.marginTop = 8f;
            var slider = new Slider(min, max) { value = value };
            ShowValue(value);
            slider.RegisterValueChangedCallback(change =>
            {
                set(change.newValue);
                ShowValue(change.newValue);
            });
            Add(label);
            Add(slider);

            void ShowValue(float share) => label.text = $"{title}: {Mathf.RoundToInt(share * 100f)}%";
        }

        private void AddSwitch(string title, bool isOn, Action<bool> set)
        {
            Button button = null;
            button = UiStyle.CreateButton("", () =>
            {
                isOn = !isOn;
                set(isOn);
                ShowValue();
            });
            ShowValue();
            Add(button);

            void ShowValue() => button.text = $"{title}: {(isOn ? "On" : "Off")}";
        }
    }
}
