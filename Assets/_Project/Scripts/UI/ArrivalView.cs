using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Tells how the player came here, line by line over a dark picture. Then the eyes open.</summary>
    internal sealed class ArrivalView : VisualElement
    {
        /// <summary>In the order of ArrivalKind. Every line has the second of the film at which it comes.</summary>
        private static readonly (string Picture, (float At, string Text)[] Lines)[] Stories =
        {
            ("z-arrival-plane", new[]
            {
                (0.8f, "Flight 417 was the last plane out. They said everybody on board was clean."),
                (5f, "Nobody had told them about the storm."),
                (8.9f, "Then the left engine was gone."),
                (12.6f, "You remember the screams, the smoke, and the ground above your head."),
                (18f, "And then the trees."),
                (23.4f, "Now it is quiet. Something in the wreck still moves.")
            }),
            ("z-arrival-ship", new[]
            {
                (0.8f, "Nine days at sea. On the third day the radio went silent."),
                (5.4f, "The captain locked himself in. From inside, something scratched at his door."),
                (11.6f, "Then came the storm, and nobody was left to steer."),
                (16.4f, "The last wave was higher than the mast."),
                (23.4f, "You wake up in cold sand. The ship is dead. The town behind the beach is not.")
            }),
            ("z-arrival-bunker", new[]
            {
                (0.8f, "Your third week as an intern in the laboratory. You carry samples and make coffee."),
                (6.2f, "Nobody ever told you what was in the tank."),
                (10.2f, "It took ten seconds. Everybody in the room breathed it in."),
                (14.9f, "You stood next to the storage room. You are not immune. You were only lucky."),
                (19.4f, "Yesterday they knew your name. Now they beat on the door."),
                (23.8f, "In the morning it is silent. The way out is open.")
            })
        };

        private readonly VisualElement picture = new VisualElement();
        private readonly VisualElement screen = new VisualElement();
        private readonly Label line;
        private readonly Label hint;
        private readonly bool isAlone;
        private int shownStory = -1;
        private bool isFilmShown;

        /// <summary>If the film has not begun by then, there is a picture instead.</summary>
        private const float SecondsToWait = 2f;

        public ArrivalView(bool isAlone)
        {
            this.isAlone = isAlone;
            UiStyle.Fill(this);
            style.backgroundColor = Color.black;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.FlexEnd;
            UiStyle.Fill(picture);
            picture.AddToClassList("z-arrival");
            Add(picture);
            // The film keeps its shape, with black above and below it.
            UiStyle.Fill(screen);
            screen.AddToClassList("z-photo");
            Add(screen);
            Add(line = UiStyle.CreateHead("", 25, TextAnchor.MiddleCenter));
            line.style.whiteSpace = WhiteSpace.Normal;
            line.style.width = 860f;
            line.style.height = 72f;
            Add(hint = UiStyle.CreateFaint("Space   Skip", 14, TextAnchor.MiddleCenter));
            hint.style.marginTop = 4f;
            hint.style.marginBottom = 14f;
        }

        /// <param name="kind">How they came here.</param>
        /// <param name="elapsed">Seconds since the story began.</param>
        /// <param name="left">Seconds until the player can move.</param>
        /// <param name="wakeSeconds">How long opening the eyes and getting up takes.</param>
        /// <param name="film">What is played, or null when there is only the picture.</param>
        public void Show(ArrivalKind kind, float elapsed, float left, float wakeSeconds, ArrivalFilm film)
        {
            (string look, (float At, string Text)[] lines) = Stories[(int)kind];
            bool hasFilm = film != null && film.IsShown;
            if (hasFilm && !isFilmShown) screen.style.backgroundImage = Background.FromRenderTexture(film.Picture);
            isFilmShown = hasFilm;
            UiStyle.Show(screen, hasFilm && left > wakeSeconds);
            // Black until the film begins, and only then a picture.
            UiStyle.Show(picture, !hasFilm && (film == null || elapsed > SecondsToWait));
            if (shownStory != (int)kind)
            {
                shownStory = (int)kind;
                picture.AddToClassList(look);
            }

            int index = lines.Length - 1;
            while (index > 0 && elapsed < lines[index].At) index--;
            float within = elapsed - lines[index].At;
            bool isLast = index == lines.Length - 1;
            line.text = isLast && !isAlone ? lines[index].Text + " You are not alone. Find the others." : lines[index].Text;
            float fade = Mathf.Clamp01(within / 0.5f);
            line.style.opacity = isLast ? fade : Mathf.Min(fade, Mathf.Clamp01((lines[index + 1].At - elapsed) / 0.4f));
            // Comes slowly nearer.
            float larger = elapsed * 0.25f;
            picture.style.left = picture.style.right = picture.style.top = picture.style.bottom = new Length(-larger, LengthUnit.Percent);
            picture.style.opacity = Mathf.Clamp01(elapsed / 2f) * 0.85f;
            // Two heavy blinks, then the world.
            float open = 1f - left / wakeSeconds;
            style.opacity = left > wakeSeconds ? 1f : open < 0.18f ? 1f - open * 3f : open < 0.3f ? 1f : open < 0.45f ? 1f - (open - 0.3f) * 5f : open < 0.52f ? 0.8f : Mathf.Clamp01(1f - (open - 0.52f) * 2.6f);
            bool isWaking = left <= wakeSeconds;
            UiStyle.Show(hint, !isWaking);
            if (isWaking) picture.style.opacity = line.style.opacity = 0f;
        }
    }
}
