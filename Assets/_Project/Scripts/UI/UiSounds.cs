using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>The small sounds of buttons when the pointer comes over them and when they are pressed.</summary>
    internal sealed class UiSounds
    {
        private readonly AudioSource source;
        private readonly AudioClip hover;
        private readonly AudioClip click;
        private VisualElement hovered;

        /// <param name="root">Every button below this one gets them.</param>
        /// <param name="owner">Keeps the source of the sound.</param>
        /// <param name="hover">When the pointer comes over a button. Null for none.</param>
        /// <param name="click">When a button is pressed. Null for none.</param>
        public UiSounds(VisualElement root, GameObject owner, AudioClip hover, AudioClip click)
        {
            this.hover = hover;
            this.click = click;
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            // The pause stops every other sound.
            source.ignoreListenerPause = true;
            root.RegisterCallback<PointerOverEvent>(over => Hover(ButtonAt(over.target)));
            // Before the button itself, because a click can take it away.
            root.RegisterCallback<PointerDownEvent>(down =>
            {
                if (ButtonAt(down.target) != null) Play(this.click, 0.9f);
            }, TrickleDown.TrickleDown);
        }

        /// <summary>The button, tab or link below the pointer, or null.</summary>
        private static VisualElement ButtonAt(IEventHandler target)
        {
            for (var element = target as VisualElement; element != null; element = element.parent)
            {
                if (element is Button || element is Toggle || element.ClassListContains("z-bookmark") || element.ClassListContains("z-book-link")) return element.enabledInHierarchy ? element : null;
            }

            return null;
        }

        private void Hover(VisualElement button)
        {
            if (button == hovered) return;
            hovered = button;
            if (button != null) Play(hover, 0.5f);
        }

        private void Play(AudioClip clip, float volume)
        {
            if (clip != null) source.PlayOneShot(clip, volume * GameSettings.Effects);
        }
    }
}
