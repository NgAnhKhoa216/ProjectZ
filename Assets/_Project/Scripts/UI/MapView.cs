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
        private static readonly Color Self = new Color(1f, 0.85f, 0.35f);
        private static readonly Color Teammate = new Color(0.4f, 0.7f, 1f);

        private readonly GameSession session;
        private readonly PlayerCharacter player;
        private readonly Bounds area;
        private readonly float size;
        private readonly float scale;
        private readonly bool isWhole;
        private readonly float turn;
        private readonly VisualElement world = new VisualElement();
        private readonly VisualElement self;
        private readonly Dictionary<PlayerCharacter, VisualElement> team =
            new Dictionary<PlayerCharacter, VisualElement>();

        /// <param name="size">Width and height on the screen.</param>
        /// <param name="scale">Size of one metre on the screen.</param>
        /// <param name="isWhole">Whether it shows the whole map with names, and does not follow the player.</param>
        public MapView(GameSession session, PlayerCharacter player, MapPainter map, float size, float scale, bool isWhole)
        {
            this.session = session;
            this.player = player;
            this.size = size;
            this.scale = scale;
            this.isWhole = isWhole;
            area = map.Area;
            turn = -Camera.main.transform.eulerAngles.y;

            pickingMode = PickingMode.Ignore;
            style.width = style.height = size;
            style.overflow = Overflow.Hidden;
            style.backgroundColor = UiStyle.Panel;
            UiStyle.SetCorners(this, 4f);
            UiStyle.SetBorder(this, 1f, new Color(1f, 1f, 1f, 0.2f));

            world.style.position = Position.Absolute;
            world.style.width = area.size.x * scale;
            world.style.height = area.size.z * scale;
            world.style.backgroundImage = new StyleBackground(map.Texture);
            world.style.rotate = new Rotate(new Angle(turn));
            Add(world);
            if (isWhole) foreach ((string name, Vector3 position) in map.Names) AddName(name, position);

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
            Vector2 center = ToMap(isWhole ? area.center : position);
            world.style.left = size / 2f - center.x;
            world.style.top = size / 2f - center.y;
            world.style.transformOrigin = new TransformOrigin(center.x, center.y, 0f);
            MoveDot(self, position);
            self.style.rotate = new Rotate(new Angle(player.transform.eulerAngles.y));

            foreach (PlayerCharacter gone in team.Keys.Where(other => !session.Players.Contains(other)).ToArray())
            {
                team[gone].RemoveFromHierarchy();
                team.Remove(gone);
            }

            foreach (PlayerCharacter other in session.Players)
            {
                if (other == player) continue;
                if (!team.TryGetValue(other, out VisualElement dot)) team.Add(other, dot = CreateDot(Teammate, 10f));
                MoveDot(dot, other.transform.position);
            }
        }

        private Vector2 ToMap(Vector3 position) =>
            new Vector2(position.x - area.min.x, area.max.z - position.z) * scale;

        private void MoveDot(VisualElement dot, Vector3 position)
        {
            Vector2 place = ToMap(position);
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

        private void AddName(string text, Vector3 position)
        {
            const float width = 120f;
            const float height = 18f;
            Label label = UiStyle.CreateText(text, 13);
            Vector2 place = ToMap(position);
            label.style.position = Position.Absolute;
            label.style.width = width;
            label.style.height = height;
            label.style.left = place.x - width / 2f;
            label.style.top = place.y - height / 2f;
            label.style.rotate = new Rotate(new Angle(-turn));
            world.Add(label);
        }
    }
}
