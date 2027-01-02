using System;
using System.Collections;
using ProjectZ.Gameplay;
using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Covers the screen from the moment somebody starts a game until the town stands.</summary>
    internal sealed class LoadingView : MonoBehaviour
    {
        private static LoadingView shown;
        private Action load;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => SceneGate.Cover = Show;

        private static void Show(Action load)
        {
            // One is enough, and the newest wish counts.
            if (shown == null)
            {
                UIDocument other = FindAnyObjectByType<UIDocument>();
                if (other == null)
                {
                    load();
                    return;
                }

                var screen = new GameObject("Loading");
                // So that the document has its settings when it wakes up.
                screen.SetActive(false);
                DontDestroyOnLoad(screen);
                var document = screen.AddComponent<UIDocument>();
                document.panelSettings = other.panelSettings;
                document.sortingOrder = 1000f;
                shown = screen.AddComponent<LoadingView>();
                screen.SetActive(true);
            }

            shown.load = load;
        }

        private IEnumerator Start()
        {
            const float barWidth = 320f, partWidth = 90f, secondsAcross = 1.1f;
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            UiStyle.Fill(root);
            root.style.backgroundColor = new Color(0.02f, 0.024f, 0.024f);
            root.style.alignItems = Align.Center;
            root.style.justifyContent = Justify.Center;
            root.style.color = UiStyle.Text;
            root.Add(UiStyle.CreateHead("Loading the town", 34));
            var bar = new VisualElement();
            bar.style.width = barWidth;
            bar.style.height = 4f;
            bar.style.marginTop = bar.style.marginBottom = 18f;
            bar.style.overflow = Overflow.Hidden;
            bar.style.backgroundColor = new Color(1f, 1f, 1f, 0.12f);
            var part = new VisualElement();
            part.style.position = Position.Absolute;
            part.style.width = partWidth;
            part.style.height = 4f;
            part.style.backgroundColor = UiStyle.Accent;
            bar.Add(part);
            root.Add(bar);
            root.Add(UiStyle.CreateFaint("The screen can stand still for a moment.", 15));

            // It has to be drawn before everything stops.
            for (int frame = 0; frame < 3 || !TownShapes.IsReady; frame++)
            {
                part.style.left = Mathf.Repeat(Time.unscaledTime / secondsAcross, 1f) * (barWidth + partWidth) - partWidth;
                yield return null;
            }

            // From here on a new wish needs a new cover.
            shown = null;
            load();
            // The scene begins with the next frame, and its own interface one later.
            for (int frame = 0; frame < 3; frame++) yield return null;
            Destroy(gameObject);
        }
    }
}
