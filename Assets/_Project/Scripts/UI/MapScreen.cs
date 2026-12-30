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
            legend.Add(CreateEntry("You", Color.clear, 18f, 0f, MapView.SelfClass));
            legend.Add(CreateEntry("Friends", Color.clear, 18f, 0f, MapView.FriendClass));
            legend.Add(CreateEntry("Vehicles", MapView.Car, 9f, 1f));
            legend.Add(CreateEntry("Your marks", MapView.Mark, 10f, 5f));
            legend.Add(CreateEntry("Where to go", Color.clear, 15f, 8f, null, MapView.Goal));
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

        private static VisualElement CreateEntry(string title, Color color, float size, float corners, string look = null, Color? ring = null)
        {
            VisualElement line = UiStyle.CreateLine();
            line.style.height = 25f;
            var sample = new VisualElement();
            sample.style.width = sample.style.height = size;
            // The words begin below each other.
            sample.style.marginLeft = sample.style.marginRight = (18f - size) / 2f;
            sample.style.backgroundColor = color;
            UiStyle.SetCorners(sample, corners);
            if (look != null) sample.AddToClassList(look);
            if (ring.HasValue) UiStyle.SetBorder(sample, 3f, ring.Value);
            // Dark on dark otherwise.
            else if (look == null) UiStyle.SetBorder(sample, 1f, new Color(0.78f, 0.73f, 0.6f, 0.8f));
            line.Add(sample);
            Label text = UiStyle.CreateText(title, 14, TextAnchor.MiddleLeft);
            text.style.marginLeft = 10f;
            line.Add(text);
            return line;
        }
    }
}
