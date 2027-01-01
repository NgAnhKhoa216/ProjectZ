using ProjectZ.Core;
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
                (1f, "Somebody paid a stranger a lot of money to open one door."),
                (7.6f, "Your third week as an intern in the laboratory. You carry samples and make coffee."),
                (13.2f, "Nobody ever told you what was in the tank. Then the computers stopped listening."),
                (17.4f, "It took ten seconds. Everybody in the room breathed it in."),
                (21.9f, "You stood next to the storage room. You are not immune. You were only lucky."),
                (26.4f, "Yesterday they knew your name. Now they beat on the door."),
                (30.8f, "At dawn it is silent. Then you hear the fire. Run.")
            })
        };

        /// <summary>What to do first, in the order of ArrivalKind.</summary>
        public static string GoalOf(ArrivalKind kind, bool isStory)
        {
            switch (kind)
            {
                case ArrivalKind.PlaneCrash: return "You are injured. Find something to heal yourself. There is medicine in the wreck";
                case ArrivalKind.Shipwreck: return "You are thirsty. Find something to drink before you do anything else";
                default: return isStory ? "You are the only one left. Find a way to call for help" : "You are the only one left. Find a way to survive this";
            }
        }

        private const float GoalAt = 7.8f, BarHeight = 74f;
        private readonly VisualElement upperBar = CreateBar(), lowerBar = CreateBar();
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
            Add(upperBar);
            Add(lowerBar);
            upperBar.style.top = lowerBar.style.bottom = 0f;
            Add(line = UiStyle.CreateHead("", 25, TextAnchor.MiddleCenter));
            line.style.whiteSpace = WhiteSpace.Normal;
            line.style.width = 860f;
            line.style.height = 72f;
            Add(hint = UiStyle.CreateFaint("Space   Skip", 14, TextAnchor.MiddleCenter));
            hint.style.marginTop = 4f;
            hint.style.marginBottom = 14f;
        }

        private static VisualElement CreateBar()
        {
            var bar = new VisualElement();
            bar.style.position = Position.Absolute;
            bar.style.left = bar.style.right = 0f;
            bar.style.backgroundColor = Color.black;
            return bar;
        }

        /// <summary>Black, until it is known what to show.</summary>
        public void ShowWaiting(bool isForHost)
        {
            UiStyle.Show(screen, false);
            UiStyle.Show(picture, false);
            UiStyle.Show(hint, false);
            style.backgroundColor = Color.black;
            line.text = isForHost ? "Waiting for the host...     Esc   Menu" : "";
            line.style.opacity = 0.6f;
        }

        /// <summary>Over the scene in which the character gets up, between two black bars. It cannot be skipped.</summary>
        /// <param name="kind">How they came here.</param>
        /// <param name="time">Seconds since the scene began.</param>
        /// <param name="isStory">Whether there is somebody to call.</param>
        public void ShowScene(ArrivalKind kind, float time, bool isStory)
        {
            UiStyle.Show(screen, false);
            UiStyle.Show(picture, false);
            UiStyle.Show(hint, false);
            style.backgroundColor = new Color(0f, 0f, 0f, ArrivalScene.Dark(kind, time));
            // They open when the game begins.
            upperBar.style.height = lowerBar.style.height = BarHeight * Mathf.Clamp01((ArrivalScene.Seconds - time) / 0.8f);
            line.text = GoalOf(kind, isStory);
            line.style.opacity = Mathf.Clamp01((time - GoalAt) / 0.6f) * Mathf.Clamp01((ArrivalScene.Seconds - time) / 0.5f);
        }

        /// <param name="kind">How they came here.</param>
        /// <param name="elapsed">Seconds since the story began.</param>
        /// <param name="film">What is played, or null when there is only the picture.</param>
        public void Show(ArrivalKind kind, float elapsed, ArrivalFilm film)
        {
            (string look, (float At, string Text)[] lines) = Stories[(int)kind];
            bool hasFilm = film != null && film.IsShown;
            UiStyle.Show(hint, true);
            if (hasFilm && !isFilmShown) screen.style.backgroundImage = Background.FromRenderTexture(film.Picture);
            isFilmShown = hasFilm;
            UiStyle.Show(screen, hasFilm);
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
        }
    }
}
