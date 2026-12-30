using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>The large map, with what its colours and marks mean at the left.</summary>
    internal sealed class MapScreen : VisualElement
    {
        private readonly MapView map;

        public MapScreen(MapView map)
        {
            this.map = map;
            style.flexDirection = FlexDirection.Row;
            VisualElement legend = UiStyle.CreateSection("Legend", out _);
            legend.style.width = 214f;
            legend.style.flexShrink = 0f;
            foreach ((string title, Color32 color, _) in TownMap.Kinds) legend.Add(CreateEntry(title, color, 14f, 2f));
            VisualElement line = new VisualElement();
            line.style.height = 1f;
            line.style.marginTop = line.style.marginBottom = 10f;
            line.style.backgroundColor = UiStyle.Line;
            legend.Add(line);
            legend.Add(CreateEntry("You", MapView.Self, 12f, 6f));
            legend.Add(CreateEntry("Friends", MapView.Teammate, 12f, 6f));
            legend.Add(CreateEntry("Vehicles", MapView.Car, 10f, 1f));
            legend.Add(CreateEntry("Your marks", MapView.Mark, 12f, 6f));
            legend.Add(CreateEntry("Where to go", MapView.Goal, 12f, 2f));
            var space = new VisualElement();
            space.style.flexGrow = 1f;
            legend.Add(space);
            legend.Add(UiStyle.CreateButton("Find me", map.FindPlayer, true));
            legend.Add(UiStyle.CreateButton("Whole map", map.ShowAll));
            legend.Add(UiStyle.CreateButton("Remove marks", map.RemoveMarks));
            Add(legend);

            map.style.flexGrow = 1f;
            map.style.marginLeft = map.style.marginRight = 5f;
            Add(map);
        }

        public void Refresh() => map.Refresh();

        private static VisualElement CreateEntry(string title, Color color, float size, float corners)
        {
            VisualElement line = UiStyle.CreateLine();
            line.style.height = 25f;
            var sample = new VisualElement();
            sample.style.width = sample.style.height = size;
            // The words begin below each other.
            sample.style.marginLeft = sample.style.marginRight = (18f - size) / 2f;
            sample.style.backgroundColor = color;
            UiStyle.SetCorners(sample, corners);
            line.Add(sample);
            Label text = UiStyle.CreateText(title, 14, TextAnchor.MiddleLeft);
            text.style.marginLeft = 10f;
            line.Add(text);
            return line;
        }
    }
}
