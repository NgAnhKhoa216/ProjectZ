using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>
    /// The first hours, where nobody can miss them: a card with a picture of the key that comes from the middle of the
    /// screen, and an arrow in the world over the thing that it is about.
    /// </summary>
    internal sealed class LessonView : VisualElement
    {
        private const float CardWidth = 480f, Top = 18f, ComesFrom = 250f;

        /// <summary>It waits in the middle, so that it is read, and then it makes room.</summary>
        private const float RestSeconds = 2.4f, MoveSeconds = 0.55f, DoneSeconds = 1.2f;
        private const float PictureSize = 62f, ArrowSize = 46f;

        private readonly VisualElement card = UiStyle.CreatePanel(14f);
        private readonly VisualElement keyPicture = new VisualElement();
        private readonly VisualElement mousePicture = new VisualElement();
        private readonly VisualElement mouseButton = new VisualElement();
        private readonly Label key = UiStyle.CreateHead("", 34, TextAnchor.MiddleCenter);
        private readonly Label story = UiStyle.CreateFaint("", 13);
        private readonly Label title = UiStyle.CreateHead("", 27);
        private readonly Label hint = UiStyle.CreateText("", 15, TextAnchor.UpperLeft);
        private readonly VisualElement dots = UiStyle.CreateLine();
        private readonly VisualElement marker = new VisualElement();
        private readonly VisualElement arrow = new VisualElement();
        private readonly Label markerText = UiStyle.CreateHead("", 18, TextAnchor.MiddleCenter);

        private readonly VisualElement holding = new VisualElement();
        private float held;
        private bool hasSkippedAll;
        private int pointed;

        private Scenario shown;
        private int step = -1;
        private float age;
        private bool isDone;
        private Vector3 place;
        private bool hasPlace;

        public LessonView()
        {
            pickingMode = PickingMode.Ignore;
            UiStyle.Fill(this);
            CreateMarker();
            CreateCard();
        }

        private void CreateCard()
        {
            card.pickingMode = PickingMode.Ignore;
            card.style.position = Position.Absolute;
            card.style.left = new Length(50f, LengthUnit.Percent);
            card.style.marginLeft = -CardWidth / 2f;
            card.style.width = CardWidth;
            card.style.backgroundColor = new Color(0.035f, 0.04f, 0.04f, 0.93f);
            card.style.borderTopWidth = 4f;
            Add(card);

            VisualElement line = UiStyle.CreateLine();
            card.Add(line);
            var picture = new VisualElement();
            picture.style.width = picture.style.height = PictureSize + 10f;
            picture.style.flexShrink = 0f;
            picture.style.marginRight = 16f;
            picture.style.alignItems = Align.Center;
            picture.style.justifyContent = Justify.Center;
            line.Add(picture);

            // A key from above: its side is the thick lower edge.
            keyPicture.style.minWidth = keyPicture.style.height = PictureSize;
            keyPicture.style.paddingLeft = keyPicture.style.paddingRight = 6f;
            keyPicture.style.alignItems = Align.Center;
            keyPicture.style.justifyContent = Justify.Center;
            keyPicture.style.backgroundColor = new Color(0.91f, 0.89f, 0.83f);
            UiStyle.SetBorder(keyPicture, 2f, new Color(0.5f, 0.48f, 0.43f));
            UiStyle.SetCorners(keyPicture, 9f);
            key.style.color = new Color(0.1f, 0.1f, 0.09f);
            keyPicture.Add(key);
            picture.Add(keyPicture);

            mousePicture.style.width = PictureSize * 0.68f;
            mousePicture.style.height = PictureSize;
            mousePicture.style.backgroundColor = new Color(0.91f, 0.89f, 0.83f);
            mousePicture.style.overflow = Overflow.Hidden;
            UiStyle.SetBorder(mousePicture, 2f, new Color(0.5f, 0.48f, 0.43f));
            UiStyle.SetCorners(mousePicture, 20f);
            mouseButton.style.width = new Length(50f, LengthUnit.Percent);
            mouseButton.style.height = new Length(45f, LengthUnit.Percent);
            mouseButton.style.borderRightWidth = mouseButton.style.borderBottomWidth = 2f;
            mouseButton.style.borderRightColor = mouseButton.style.borderBottomColor = new Color(0.5f, 0.48f, 0.43f);
            mousePicture.Add(mouseButton);
            picture.Add(mousePicture);

            var words = new VisualElement();
            words.style.flexGrow = 1f;
            words.style.flexShrink = 1f;
            words.style.flexBasis = 0f;
            words.Add(story);
            title.style.whiteSpace = WhiteSpace.Normal;
            words.Add(title);
            hint.style.marginTop = 3f;
            words.Add(hint);
            line.Add(words);
            dots.style.justifyContent = Justify.Center;
            dots.style.marginTop = 11f;
            card.Add(dots);
            VisualElement skips = UiStyle.CreateLine();
            skips.style.justifyContent = Justify.Center;
            skips.style.marginTop = 9f;
            skips.Add(CreateSkip("K", "Skip this step", () => shown?.Skip()));
            skips.Add(CreateSkip("Hold K", "Skip the tutorial", () => shown?.SkipAll()));
            card.Add(skips);
            // Grows while the key is held.
            holding.style.position = Position.Absolute;
            holding.style.left = holding.style.bottom = 0f;
            holding.style.height = 3f;
            holding.style.backgroundColor = UiStyle.Accent;
            card.Add(holding);
        }

        /// <summary>A key with what it does, which can also be clicked.</summary>
        private VisualElement CreateSkip(string cap, string meaning, System.Action onClick)
        {
            VisualElement button = UiStyle.CreateLine();
            button.pickingMode = PickingMode.Position;
            button.style.paddingLeft = button.style.paddingRight = 8f;
            button.style.paddingTop = button.style.paddingBottom = 4f;
            button.style.marginLeft = button.style.marginRight = 5f;
            button.style.backgroundColor = new Color(1f, 1f, 1f, 0.06f);
            UiStyle.SetCorners(button, 3f);
            button.Add(UiStyle.CreateKey(cap));
            Label text = UiStyle.CreateFaint(meaning, 13);
            text.style.marginLeft = 7f;
            button.Add(text);
            button.RegisterCallback<PointerEnterEvent>(_ => Light(true));
            button.RegisterCallback<PointerLeaveEvent>(_ => Light(false));
            button.RegisterCallback<PointerDownEvent>(_ => onClick());
            return button;

            void Light(bool isOn)
            {
                pointed = isOn ? pointed + 1 : Mathf.Max(0, pointed - 1);
                text.style.color = isOn ? UiStyle.Text : UiStyle.Faint;
            }
        }

        /// <summary>A short press skips one step, and a long one everything.</summary>
        private void ReadSkip(Scenario scenario, bool isHeld)
        {
            const float tap = 0.35f, whole = 1f;
            if (isHeld) held += Time.unscaledDeltaTime;
            else
            {
                if (held > 0f && held < tap && !isDone) scenario.Skip();
                held = 0f;
                hasSkippedAll = false;
            }

            if (held >= whole && !hasSkippedAll)
            {
                hasSkippedAll = true;
                scenario.SkipAll();
            }

            holding.style.width = new Length(held < tap ? 0f : Mathf.Clamp01(held / whole) * 100f, LengthUnit.Percent);
        }

        private void CreateMarker()
        {
            marker.pickingMode = PickingMode.Ignore;
            marker.style.position = Position.Absolute;
            marker.style.width = 180f;
            marker.style.height = ArrowSize;
            marker.style.alignItems = Align.Center;
            arrow.AddToClassList(MapView.SelfClass);
            arrow.style.width = arrow.style.height = ArrowSize;
            arrow.style.flexShrink = 0f;
            arrow.style.unityBackgroundImageTintColor = UiStyle.Accent;
            marker.Add(arrow);
            markerText.style.position = Position.Absolute;
            markerText.style.bottom = ArrowSize + 2f;
            markerText.style.left = markerText.style.right = 0f;
            markerText.style.unityTextOutlineWidth = 0.6f;
            markerText.style.unityTextOutlineColor = Color.black;
            marker.Add(markerText);
            Add(marker);
        }

        /// <summary>Call in every frame in which it can be seen.</summary>
        /// <param name="session">Knows the scenario and where it leads.</param>
        /// <param name="player">Who is led.</param>
        /// <param name="input">Knows the key that skips.</param>
        /// <param name="view">Shows the world.</param>
        public void Advance(GameSession session, PlayerCharacter player, LocalPlayerInput input, Camera view)
        {
            Scenario scenario = session.Scenario;
            // Before anything asks how old it is, or the last step would begin once more behind the end.
            age += Time.unscaledDeltaTime;
            if (scenario == null || scenario.IsOver && (step < 0 || scenario != shown || isDone && age > DoneSeconds))
            {
                UiStyle.Show(this, false);
                // It is gone without telling that the pointer has left.
                pointed = 0;
                input.IsOverButton = false;
                return;
            }

            UiStyle.Show(this, true);
            input.IsOverButton = pointed > 0;
            ReadSkip(scenario, input.IsSkipping);
            if (scenario != shown) Begin(scenario);
            else if (!isDone && scenario.Index > step) Finish();
            else if (isDone && age > DoneSeconds) Begin(scenario);
            Move();
            Point(isDone ? null : session.ScenarioGoal, session.ScenarioGoalName, player, view);
        }

        private void Begin(Scenario scenario)
        {
            shown = scenario;
            step = scenario.Index;
            age = 0f;
            isDone = false;
            ScenarioStep now = scenario.Current;
            story.text = $"{scenario.Name.ToUpperInvariant()}     {step + 1} / {scenario.Steps.Count}";
            title.text = now.Title;
            hint.text = now.Hint;
            bool isMouse = now.Key == "Mouse";
            UiStyle.Show(mousePicture, isMouse);
            UiStyle.Show(keyPicture, !isMouse);
            key.text = now.Key;
            key.style.fontSize = now.Key.Length > 2 ? 21 : 34;
            card.style.borderTopColor = UiStyle.Accent;
            title.style.color = UiStyle.Text;
            Mark(dots, scenario.Steps.Count);
        }

        private void Finish()
        {
            age = 0f;
            isDone = true;
            title.style.color = UiStyle.Good;
            hint.text = "Done!";
            card.style.borderTopColor = UiStyle.Good;
            step = shown.Index;
            Mark(dots, shown.Steps.Count);
        }

        /// <summary>One for each step: done, now, and to come.</summary>
        private void Mark(VisualElement line, int count)
        {
            line.Clear();
            for (int i = 0; i < count; i++)
            {
                var dot = new VisualElement();
                dot.style.width = i == step ? 30f : 18f;
                dot.style.height = 5f;
                dot.style.marginLeft = dot.style.marginRight = 2f;
                dot.style.backgroundColor = i < step ? UiStyle.Good : i == step ? UiStyle.Accent : new Color(1f, 1f, 1f, 0.16f);
                UiStyle.SetCorners(dot, 2f);
                line.Add(dot);
            }
        }

        private void Move()
        {
            // First in the middle of the screen, and then up to its place.
            float rest = isDone ? 1f : Mathf.SmoothStep(0f, 1f, (age - RestSeconds) / MoveSeconds);
            float appear = isDone ? 1f : Mathf.SmoothStep(0f, 1f, age / 0.3f);
            card.style.top = Mathf.Lerp(ComesFrom, Top, rest);
            card.style.opacity = appear;
            float size = Mathf.Lerp(1.3f, 1f, rest) * Mathf.Lerp(0.8f, 1f, appear) * (isDone ? 1f + 0.06f * Mathf.Max(0f, 1f - age / 0.3f) : 1f);
            card.style.scale = new Scale(new Vector3(size, size, 1f));

            // The key goes down and up again, as somebody has to press it.
            const float beat = 1.1f, pressed = 0.28f;
            bool isDown = !isDone && age % beat < pressed;
            keyPicture.style.borderBottomWidth = isDown ? 2f : 8f;
            keyPicture.style.marginTop = isDown ? 6f : 0f;
            keyPicture.style.backgroundColor = isDown ? UiStyle.Accent : new Color(0.91f, 0.89f, 0.83f);
            mouseButton.style.backgroundColor = isDown ? UiStyle.Accent : new Color(0.98f, 0.8f, 0.58f);
        }

        /// <summary>Over its goal it hops, and at the edge of the screen it shows the way.</summary>
        private void Point(Vector3? goal, string what, PlayerCharacter player, Camera view)
        {
            const float aboveGoal = 1.1f, near = 1.2f, edge = 86f, upperEdge = 190f, lowerEdge = 110f;
            float distance = goal.HasValue ? Vector3.Distance(goal.Value, player.transform.position) : 0f;
            bool isShown = goal.HasValue && distance > near && resolvedStyle.width > 0f;
            UiStyle.Show(marker, isShown);
            if (!isShown)
            {
                hasPlace = false;
                return;
            }

            // It is only looked up now and then, but a zombie does not stand still.
            place = hasPlace && Vector3.Distance(place, goal.Value) < 6f ? Vector3.Lerp(place, goal.Value, 1f - Mathf.Exp(-8f * Time.deltaTime)) : goal.Value;
            hasPlace = true;
            Vector3 seen = view.WorldToViewportPoint(place + Vector3.up * aboveGoal);
            float width = resolvedStyle.width, height = resolvedStyle.height;
            var at = new Vector2(seen.x * width, (1f - seen.y) * height);
            var middle = new Vector2(width / 2f, height / 2f);
            Vector2 way = at - middle;
            // As far towards it as the screen allows.
            float mostX = width / 2f - edge, mostY = height / 2f - (way.y < 0f ? upperEdge : lowerEdge);
            float over = Mathf.Max(Mathf.Abs(way.x) / mostX, Mathf.Abs(way.y) / mostY);
            bool isOutside = over > 1f;
            if (isOutside) at = middle + way / over;
            float hop = isOutside ? 0f : Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4.5f)) * 14f;
            marker.style.left = at.x - 90f;
            marker.style.top = at.y - (isOutside ? ArrowSize / 2f : ArrowSize + hop);
            markerText.text = $"{what}  {distance:0} m";
            // The picture looks up.
            float turn = isOutside ? Mathf.Atan2(way.x, -way.y) * Mathf.Rad2Deg : 180f;
            arrow.style.rotate = new Rotate(new Angle(turn));
        }
    }
}
