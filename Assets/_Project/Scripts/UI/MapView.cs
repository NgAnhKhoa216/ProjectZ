using System.Collections.Generic;
using System.Linq;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>
    /// A map turned like the camera, so that up on the map is up on the screen. The small one follows
    /// the player, and the large one shows everything with names.
    /// </summary>
    internal sealed class MapView : VisualElement
    {
        public static readonly Color Goal = new Color(1f, 0.55f, 0.1f);
        public static readonly Color Self = new Color(1f, 0.85f, 0.35f);
        public static readonly Color Mark = new Color(0.95f, 0.3f, 0.2f);
        public static readonly Color Teammate = new Color(0.4f, 0.7f, 1f);
        public static readonly Color Car = new Color(0.92f, 0.92f, 0.88f);

        private const int MaxMarks = 8;
        private const float ZoomStep = 1.25f;
        private const float MaxZoom = 7f;

        /// <summary>A press that moves further than this is not a click.</summary>
        private const float DragDistance = 6f;
        private const float MarkSize = 12f;
        private const float NameWidth = 160f;
        private const float NameHeight = 58f;

        /// <summary>How near the large map is when it opens for the first time.</summary>
        private const float FirstZoom = 2.4f;

        /// <summary>The zoom at which the names of areas make room for those of places, and at which homes get theirs.</summary>
        private const float PlacesZoom = 1.9f, HomesZoom = 4.2f;

        private readonly GameSession session;
        private readonly PlayerCharacter player;
        private readonly Bounds area;
        private readonly float size;
        private readonly float baseScale;
        private float scale;

        /// <summary>The middle of the large map, in metres from its upper left corner.</summary>
        private Vector2 view;
        private Vector2 pressedAt;
        private Vector2 lastPointer;
        private bool isDragging;
        private readonly List<(VisualElement Label, MapName Name)> names = new List<(VisualElement, MapName)>();
        private bool wasOpened;
        private readonly bool isWhole;
        private readonly float turn;
        private readonly VisualElement world = new VisualElement();
        private readonly VisualElement self;
        private readonly VisualElement[] cars;
        private readonly List<Vector3> marks;
        private readonly List<VisualElement> markDots = new List<VisualElement>();
        private readonly List<VisualElement> goalDots = new List<VisualElement>();
        private readonly Dictionary<PlayerCharacter, VisualElement> team =
            new Dictionary<PlayerCharacter, VisualElement>();

        /// <param name="marks">Places the player marked. Shared by both maps, and changed by clicks on the large one.</param>
        /// <param name="size">Width and height on the screen.</param>
        /// <param name="scale">Size of one metre on the screen.</param>
        /// <param name="isWhole">Whether it shows the whole map with names, and does not follow the player.</param>
        public MapView(GameSession session, PlayerCharacter player, MapPainter map, List<Vector3> marks,
            float size, float scale, bool isWhole)
        {
            this.session = session;
            this.player = player;
            this.marks = marks;
            this.size = size;
            this.scale = scale;
            this.isWhole = isWhole;
            area = map.Area;
            turn = -Camera.main.transform.eulerAngles.y;

            pickingMode = isWhole ? PickingMode.Position : PickingMode.Ignore;
            baseScale = scale;
            view = new Vector2(area.size.x, area.size.z) / 2f;
            if (isWhole)
            {
                RegisterCallback<WheelEvent>(wheel => ZoomAt(wheel.localMousePosition, wheel.delta.y < 0f ? ZoomStep : 1f / ZoomStep));
                RegisterCallback<PointerDownEvent>(OnPress);
                RegisterCallback<PointerMoveEvent>(OnDrag);
                RegisterCallback<PointerUpEvent>(OnRelease);
            }

            // The large one takes the space that there is.
            if (!isWhole) style.width = style.height = size;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = (Color)TownMap.Outside;
            UiStyle.SetCorners(this, 2f);
            UiStyle.SetBorder(this, 1f, new Color(1f, 1f, 1f, 0.2f));

            world.style.position = Position.Absolute;
            Resize();
            world.style.backgroundImage = new StyleBackground(map.Texture);
            world.style.rotate = new Rotate(new Angle(turn));
            Add(world);
            if (isWhole) foreach (MapName name in map.Names) AddName(name);
            ShowNames();

            // Below the players.
            cars = Vehicle.All.Select(_ => CreateDot(Car, 9f)).ToArray();
            foreach (VisualElement car in cars)
            {
                UiStyle.SetCorners(car, 1f);
                UiStyle.SetBorder(car, 1f, Color.black);
            }

            self = CreateDot(Self, 11f);
            var nose = new VisualElement();
            nose.style.position = Position.Absolute;
            nose.style.left = 4f;
            nose.style.top = -6f;
            nose.style.width = 3f;
            nose.style.height = 7f;
            nose.style.backgroundColor = Self;
            self.Add(nose);
        }

        public void Refresh()
        {
            Vector3 position = player.transform.position;
            if (isWhole && !wasOpened)
            {
                wasOpened = true;
                FindPlayer();
            }

            for (int i = 0; i < cars.Length; i++) MoveDot(cars[i], Vehicle.All[i].transform.position);
            Vector2 center = isWhole ? view * scale : ToMap(position);
            Vector2 middle = Middle;
            world.style.left = middle.x - center.x;
            world.style.top = middle.y - center.y;
            world.style.transformOrigin = new TransformOrigin(center.x, center.y, 0f);
            MoveDot(self, position);
            self.style.rotate = new Rotate(new Angle(player.transform.eulerAngles.y));

            ShowMarks(center);
            ShowGoals(center);
            // Only when somebody left, because looking costs memory in every frame.
            bool hasSomebodyLeft = team.Count > session.Players.Count - 1;
            if (hasSomebodyLeft) foreach (PlayerCharacter gone in team.Keys.Where(other => !session.Players.Contains(other)).ToArray())
            {
                team[gone].RemoveFromHierarchy();
                team.Remove(gone);
            }

            foreach (PlayerCharacter other in session.Players)
            {
                if (other == player) continue;
                if (!team.TryGetValue(other, out VisualElement dot)) team.Add(other, dot = CreateDot(Teammate, 10f));
                MoveDot(dot, other.transform.position);
                dot.style.backgroundColor = other.IsDown ? Mark : Teammate;
            }
        }

        private void Resize()
        {
            world.style.width = area.size.x * scale;
            world.style.height = area.size.z * scale;
            foreach ((VisualElement label, MapName name) in names) PutName(label, name.Position);
            ShowNames();
        }

        /// <summary>Of what is visible, on the screen.</summary>
        private Vector2 Middle => isWhole && resolvedStyle.width > 0f
            ? new Vector2(resolvedStyle.width, resolvedStyle.height) / 2f : Vector2.one * size / 2f;

        /// <summary>From far away the areas have names, and close by every house.</summary>
        private void ShowNames()
        {
            float zoom = scale / baseScale;
            foreach ((VisualElement label, MapName name) in names)
            {
                UiStyle.Show(label, name.Rank == 0 ? zoom < PlacesZoom : name.Rank == 1 ? zoom >= PlacesZoom : zoom >= HomesZoom);
            }
        }

        public void FindPlayer()
        {
            Vector3 position = player.transform.position;
            scale = Mathf.Max(scale, baseScale * FirstZoom);
            MoveView(new Vector2(position.x - area.min.x, area.max.z - position.z));
            Resize();
        }

        public void ShowAll()
        {
            scale = baseScale;
            MoveView(new Vector2(area.size.x, area.size.z) / 2f);
            Resize();
        }

        public void RemoveMarks() => marks.Clear();

        /// <summary>Makes it larger or smaller, and keeps what is below the pointer there.</summary>
        private void ZoomAt(Vector2 pointer, float factor)
        {
            Vector2 aside = Unturn(pointer - Middle);
            Vector2 below = view + aside / scale;
            scale = Mathf.Clamp(scale * factor, baseScale, baseScale * MaxZoom);
            MoveView(below - aside / scale);
            Resize();
        }

        private void MoveView(Vector2 middle)
        {
            // As a whole it stays in the middle, and close by it goes up to the edge.
            float free = 0.5f - 0.5f * baseScale / scale;
            var whole = new Vector2(area.size.x, area.size.z);
            view = Vector2.Max(whole * (0.5f - free), Vector2.Min(whole * (0.5f + free), middle));
        }

        private void OnPress(PointerDownEvent press)
        {
            pressedAt = lastPointer = press.localPosition;
            isDragging = false;
            this.CapturePointer(press.pointerId);
        }

        private void OnDrag(PointerMoveEvent move)
        {
            if (!this.HasPointerCapture(move.pointerId)) return;
            Vector2 pointer = move.localPosition;
            isDragging |= Vector2.Distance(pointer, pressedAt) > DragDistance;
            if (isDragging) MoveView(view - Unturn(pointer - lastPointer) / scale);
            lastPointer = pointer;
        }

        private void OnRelease(PointerUpEvent release)
        {
            if (!this.HasPointerCapture(release.pointerId)) return;
            this.ReleasePointer(release.pointerId);
            if (!isDragging) ToggleMark(world.WorldToLocal(release.position));
        }

        /// <summary>From a direction on the screen to one on the map, which is turned.</summary>
        private Vector2 Unturn(Vector2 way)
        {
            float angle = -turn * Mathf.Deg2Rad, sin = Mathf.Sin(angle), cos = Mathf.Cos(angle);
            return new Vector2(way.x * cos - way.y * sin, way.x * sin + way.y * cos);
        }

        private void ToggleMark(Vector2 place)
        {
            int marked = marks.FindIndex(mark => Vector2.Distance(ToMap(mark), place) < MarkSize);
            if (marked >= 0)
            {
                marks.RemoveAt(marked);
                return;
            }

            if (marks.Count == MaxMarks) marks.RemoveAt(0);
            marks.Add(new Vector3(area.min.x + place.x / scale, 0f, area.max.z - place.y / scale));
        }

        /// <summary>Where the story goes on. One that is too far for the small map stays at its edge.</summary>
        private void ShowGoals(Vector2 center)
        {
            int count = 0;
            if (session.Story != null) foreach (Vector3 goal in session.Story.Goals)
            {
                if (count == goalDots.Count)
                {
                    VisualElement dot = CreateDot(Goal, MarkSize);
                    UiStyle.SetBorder(dot, 2f, Color.black);
                    UiStyle.SetCorners(dot, 2f);
                    goalDots.Add(dot);
                }

                Vector2 place = ToMap(goal);
                if (!isWhole) place = center + Vector2.ClampMagnitude(place - center, size / 2f - MarkSize);
                PutDot(goalDots[count++], place);
            }

            for (int i = 0; i < goalDots.Count; i++) UiStyle.Show(goalDots[i], i < count);
        }

        private void ShowMarks(Vector2 center)
        {
            while (markDots.Count < marks.Count)
            {
                VisualElement dot = CreateDot(Mark, MarkSize);
                UiStyle.SetBorder(dot, 2f, Color.white);
                markDots.Add(dot);
            }

            for (int i = 0; i < markDots.Count; i++)
            {
                UiStyle.Show(markDots[i], i < marks.Count);
                if (i >= marks.Count) continue;
                Vector2 place = ToMap(marks[i]);
                // One that is too far for the small map stays at its edge and shows the way.
                if (!isWhole) place = center + Vector2.ClampMagnitude(place - center, size / 2f - MarkSize);
                PutDot(markDots[i], place);
            }
        }

        private Vector2 ToMap(Vector3 position) =>
            new Vector2(position.x - area.min.x, area.max.z - position.z) * scale;

        private void MoveDot(VisualElement dot, Vector3 position) => PutDot(dot, ToMap(position));

        private static void PutDot(VisualElement dot, Vector2 place)
        {
            float half = dot.style.width.value.value / 2f;
            dot.style.left = place.x - half;
            dot.style.top = place.y - half;
        }

        private VisualElement CreateDot(Color color, float dotSize)
        {
            var dot = new VisualElement();
            dot.style.position = Position.Absolute;
            dot.style.width = dot.style.height = dotSize;
            dot.style.backgroundColor = color;
            UiStyle.SetCorners(dot, dotSize / 2f);
            world.Add(dot);
            return dot;
        }

        private void AddName(MapName name)
        {
            // As wide as any name, so that its middle is known before there is a layout.
            var place = new VisualElement { pickingMode = PickingMode.Ignore };
            place.style.position = Position.Absolute;
            place.style.width = NameWidth;
            place.style.height = NameHeight;
            place.style.alignItems = Align.Center;
            // Below a building, which would be hidden otherwise.
            place.style.justifyContent = name.Rank == 0 ? Justify.Center : Justify.FlexEnd;
            place.style.rotate = new Rotate(new Angle(-turn));
            Label label = name.Rank == 0 ? UiStyle.CreateHead(name.Text, 21, TextAnchor.MiddleCenter) : UiStyle.CreateText(name.Text, name.Rank == 1 ? 13 : 11);
            label.style.whiteSpace = WhiteSpace.NoWrap;
            label.style.paddingLeft = label.style.paddingRight = 6f;
            label.style.paddingTop = label.style.paddingBottom = 1f;
            label.style.backgroundColor = new Color(0.03f, 0.04f, 0.04f, name.Rank == 0 ? 0.5f : 0.72f);
            UiStyle.SetCorners(label, 2f);
            place.Add(label);
            world.Add(place);
            names.Add((place, name));
            PutName(place, name.Position);
        }

        private void PutName(VisualElement label, Vector3 position)
        {
            Vector2 place = ToMap(position);
            label.style.left = place.x - NameWidth / 2f;
            label.style.top = place.y - NameHeight / 2f;
        }
    }
}
