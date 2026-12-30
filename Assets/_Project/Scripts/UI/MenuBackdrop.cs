using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>
    /// Behind the menu: scenes of the town that follow each other. The view moves slowly, fog drifts by, and
    /// zombies walk along the roads. The pictures are in Textures/Menu and are linked in RuntimeTheme.tss.
    /// </summary>
    internal sealed class MenuBackdrop : VisualElement
    {
        private const float SceneSeconds = 13f;
        private const float FadeSeconds = 2.2f;
        private const int Frames = 12;

        /// <summary>Of a picture, as width to height.</summary>
        private const float Shape = 16f / 9f;

        /// <summary>One metre along a road, as a part of the width and the height of a picture.</summary>
        private const float MetreX = 0.0117f, MetreY = 0.01337f;

        /// <summary>The square of one zombie, and where its feet are in it.</summary>
        private const float ZombieWidth = 0.034f, ZombieHeight = 0.0765f, Feet = 0.72f;

        /// <summary>From the upper edge to below the lower one.</summary>
        private const float WayMetres = 92f;
        private const float FramesPerMetre = 11f;

        private static readonly string[] Kinds = { "man", "worker", "woman" };

        private readonly struct Road
        {
            public Road(float x, float y, bool isToTheRight)
            {
                X = x;
                Y = y;
                IsToTheRight = isToTheRight;
            }

            public float X { get; }
            public float Y { get; }
            public bool IsToTheRight { get; }
        }

        /// <summary>The roads begin at the upper edge, in the middle of the road. The colour is that of the light.</summary>
        private static readonly (string Name, Color Light, float Fog, Road[] Roads)[] Scenes =
        {
            ("lake", new Color(0.8f, 0.68f, 0.55f), 0.18f, new[] { new Road(0.15f, -0.055f, true) }),
            ("town", new Color(0.36f, 0.43f, 0.55f), 0.32f, new[] { new Road(0.103f, -0.055f, true), new Road(1.006f, -0.055f, false) }),
            ("camp", new Color(0.85f, 0.5f, 0.32f), 0.14f, new[] { new Road(-0.042f, -0.055f, true) }),
            ("harbour", new Color(0.26f, 0.28f, 0.38f), 0.22f, new[] { new Road(0.017f, -0.055f, true) }),
            ("farm", new Color(0.62f, 0.64f, 0.64f), 0.42f, new[] { new Road(1.03f, -0.033f, false) })
        };

        private readonly Layer[] layers = new Layer[Scenes.Length];
        private readonly VisualElement[] fogs = new VisualElement[2];
        private float time;

        private sealed class Layer
        {
            public VisualElement Root;
            public Walker[] Walkers;
        }

        private sealed class Walker
        {
            public VisualElement Root;
            public VisualElement Sheet;
            public Road Road;
            public float Start;
            public float Speed;

            /// <summary>Metres from the middle of the road.</summary>
            public float Aside;
        }

        public MenuBackdrop()
        {
            UiStyle.Fill(this);
            pickingMode = PickingMode.Ignore;
            style.overflow = Overflow.Hidden;
            for (int i = 0; i < layers.Length; i++) Add((layers[i] = CreateLayer(i)).Root);
            for (int i = 0; i < fogs.Length; i++)
            {
                Add(fogs[i] = CreateSheet("z-fog"));
                fogs[i].style.top = fogs[i].style.bottom = 0f;
                fogs[i].style.width = new Length(100f, LengthUnit.Percent);
            }

            Advance(0f);
        }

        public void Advance(float deltaTime)
        {
            time += deltaTime;
            float width = resolvedStyle.width, height = resolvedStyle.height;
            // Before the first layout.
            if (!(width > 0f)) (width, height) = (1280f, 720f);
            int current = (int)(time / SceneSeconds) % layers.Length;
            float inScene = time % SceneSeconds;
            float fade = Mathf.Clamp01((inScene - SceneSeconds + FadeSeconds) / FadeSeconds);
            int next = (current + 1) % layers.Length;
            for (int i = 0; i < layers.Length; i++)
            {
                bool isShown = i == current || i == next && fade > 0f;
                UiStyle.Show(layers[i].Root, isShown);
                if (!isShown) continue;
                // The next one lies on top while it appears, and is already moving.
                layers[i].Root.style.opacity = i == current ? 1f - fade : fade;
                Move(layers[i], i, i == current ? inScene : inScene - SceneSeconds, width, height);
            }

            float fog = Mathf.Lerp(Scenes[current].Fog, Scenes[next].Fog, fade);
            float drift = time * 1.6f % 100f;
            for (int i = 0; i < fogs.Length; i++)
            {
                fogs[i].style.left = new Length(i * 100f - drift, LengthUnit.Percent);
                fogs[i].style.opacity = fog;
            }
        }

        private void Move(Layer layer, int index, float seconds, float width, float height)
        {
            // Every other scene goes the other way.
            float way = Mathf.Clamp01((seconds + FadeSeconds) / (SceneSeconds + FadeSeconds));
            if (index % 2 == 1) way = 1f - way;
            float zoom = Mathf.Lerp(1.06f, 1.2f, way);
            float shownWidth = Mathf.Max(width, height * Shape) * zoom, shownHeight = shownWidth / Shape;
            layer.Root.style.width = shownWidth;
            layer.Root.style.height = shownHeight;
            layer.Root.style.left = (width - shownWidth) * Mathf.Lerp(0.75f, 0.35f, way);
            layer.Root.style.top = (height - shownHeight) * 0.5f;
            foreach (Walker walker in layer.Walkers)
            {
                float metres = (walker.Start + time * walker.Speed) % WayMetres;
                float side = walker.Road.IsToTheRight ? 1f : -1f;
                float x = walker.Road.X + side * metres * MetreX + side * walker.Aside * MetreX;
                float y = walker.Road.Y + metres * MetreY - walker.Aside * MetreY;
                walker.Root.style.left = new Length((x - ZombieWidth / 2f) * 100f, LengthUnit.Percent);
                walker.Root.style.top = new Length((y - ZombieHeight * Feet) * 100f, LengthUnit.Percent);
                int frame = (int)(metres * FramesPerMetre) % Frames;
                walker.Sheet.style.left = new Length(-100f * frame, LengthUnit.Percent);
            }
        }

        private static Layer CreateLayer(int index)
        {
            (string name, Color light, float _, Road[] roads) = Scenes[index];
            var layer = new Layer { Root = CreateSheet($"z-scene-{name}"), Walkers = new Walker[7] };
            for (int i = 0; i < layer.Walkers.Length; i++)
            {
                // The same crowd every time, but nobody in step with another one.
                var walker = new Walker
                {
                    Road = roads[i % roads.Length], Start = (i * 37f + index * 11f) % WayMetres, Speed = 0.75f + i * 53 % 7 * 0.07f,
                    Aside = (i * 29 % 7 - 3) * 0.9f, Root = CreateSheet(null)
                };
                walker.Root.style.width = new Length(ZombieWidth * 100f, LengthUnit.Percent);
                walker.Root.style.height = new Length(ZombieHeight * 100f, LengthUnit.Percent);
                walker.Root.style.overflow = Overflow.Hidden;
                walker.Root.Add(walker.Sheet = CreateSheet($"z-walk-{Kinds[i % Kinds.Length]}-{(walker.Road.IsToTheRight ? "right" : "left")}"));
                walker.Sheet.style.top = 0f;
                walker.Sheet.style.width = new Length(Frames * 100f, LengthUnit.Percent);
                walker.Sheet.style.height = new Length(100f, LengthUnit.Percent);
                walker.Sheet.style.unityBackgroundImageTintColor = light;
                layer.Root.Add(walker.Root);
                layer.Walkers[i] = walker;
            }

            return layer;
        }

        private static VisualElement CreateSheet(string className)
        {
            var sheet = new VisualElement { pickingMode = PickingMode.Ignore };
            sheet.style.position = Position.Absolute;
            if (className != null) sheet.AddToClassList(className);
            return sheet;
        }
    }
}
