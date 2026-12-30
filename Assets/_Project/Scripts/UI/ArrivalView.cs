using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>Tells how the player came here, line by line over a dark picture. Then the eyes open.</summary>
    internal sealed class ArrivalView : VisualElement
    {
        private const float SecondsPerLine = 3.3f;

        /// <summary>In the order of ArrivalKind.</summary>
        private static readonly (string Picture, string[] Lines)[] Stories =
        {
            ("z-arrival-plane", new[]
            {
                "Flight 417 was the last plane out. They said everybody on board was clean.",
                "They were wrong. It began in row 23, one hour before the coast.",
                "You remember the screams, the smoke, and then the trees.",
                "Now it is quiet. Something in the wreck still moves."
            }),
            ("z-arrival-ship", new[]
            {
                "Nine days at sea. On the third day the radio went silent.",
                "The captain locked himself in. From inside, something scratched at his door.",
                "Then came the storm, and nobody was left to steer.",
                "You wake up in cold sand. The ship is dead. The town behind the beach is not."
            }),
            ("z-arrival-bunker", new[]
            {
                "You do not know how long you slept.",
                "There is a band around your wrist. It says SUBJECT 12, and below that: IMMUNE?",
                "Eleven beds are empty. The doors are open from the outside. The doctors are gone.",
                "They made it here. And they were not finished with you."
            })
        };

        private readonly VisualElement picture = new VisualElement();
        private readonly Label line;
        private readonly Label hint;
        private readonly bool isAlone;
        private int shownStory = -1;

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
            Add(line = UiStyle.CreateHead("", 30, TextAnchor.MiddleCenter));
            line.style.whiteSpace = WhiteSpace.Normal;
            line.style.width = 860f;
            line.style.height = 90f;
            Add(hint = UiStyle.CreateFaint("Space   Skip", 14, TextAnchor.MiddleCenter));
            hint.style.marginTop = 24f;
            hint.style.marginBottom = 34f;
        }

        /// <param name="kind">How they came here.</param>
        /// <param name="elapsed">Seconds since the story began.</param>
        /// <param name="left">Seconds until the player can move.</param>
        /// <param name="wakeSeconds">How long opening the eyes and getting up takes.</param>
        public void Show(ArrivalKind kind, float elapsed, float left, float wakeSeconds)
        {
            (string look, string[] lines) = Stories[(int)kind];
            if (shownStory != (int)kind)
            {
                shownStory = (int)kind;
                picture.AddToClassList(look);
            }

            int index = Mathf.Clamp((int)(elapsed / SecondsPerLine), 0, lines.Length - 1);
            float within = elapsed - index * SecondsPerLine;
            line.text = index == lines.Length - 1 && !isAlone ? lines[index] + " You are not alone. Find the others." : lines[index];
            float fade = Mathf.Clamp01(within / 0.6f);
            line.style.opacity = index < lines.Length - 1 ? Mathf.Min(fade, Mathf.Clamp01((SecondsPerLine - within) / 0.5f)) : fade;
            // Comes slowly nearer.
            float larger = elapsed * 0.35f;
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
