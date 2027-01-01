using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectZ.UI
{
    /// <summary>The dashboard of a vehicle: needles, warning lamps and a clock over a picture that belongs to its kind.</summary>
    internal sealed class DashboardView : VisualElement
    {
        /// <summary>Where things are in the picture, which is 1024 wide. The same numbers are in generate_dashboards.py.</summary>
        private sealed class Plan
        {
            public string Picture;
            public (float X, float Y, float Radius) Revs, Speed, Fuel, Engine;
            public Vector2 Lamps;

            /// <summary>Middle and width of the display of the radio.</summary>
            public (float X, float Width) Display;
        }

        private static readonly Plan Standard = new Plan
        {
            Picture = "z-dash-standard", Revs = (270f, 146f, 92f), Speed = (560f, 146f, 92f), Fuel = (415f, 100f, 46f), Engine = (710f, 150f, 46f),
            Lamps = new Vector2(29f, 86f), Display = (911f, 110f)
        };

        private static readonly Plan Heavy = new Plan
        {
            Picture = "z-dash-heavy", Revs = (233f, 133f, 86f), Speed = (439f, 133f, 86f), Fuel = (619f, 83f, 47f), Engine = (619f, 184f, 47f),
            Lamps = new Vector2(21f, 86f), Display = (854f, 176f)
        };

        private static readonly Plan Sports = new Plan
        {
            Picture = "z-dash-sports", Revs = (262f, 134f, 96f), Speed = (478f, 134f, 96f), Fuel = (656f, 78f, 46f), Engine = (656f, 186f, 46f),
            Lamps = new Vector2(21f, 86f), Display = (880f, 176f)
        };

        private const float Scale = 0.625f, Sweep = 120f, SmallSweep = 55f, KmhOnDial = 80f;
        private static readonly string[] LampNames = { "light", "battery", "engine", "fuel", "window", "snow" };
        private static readonly Color Green = new Color(0.35f, 0.9f, 0.45f), Amber = new Color(1f, 0.68f, 0.16f), Red = new Color(1f, 0.25f, 0.18f), Blue = new Color(0.5f, 0.78f, 1f);
        private static readonly Color Ink = new Color(0.78f, 0.92f, 0.5f);

        private readonly VisualElement[] needles = new VisualElement[4];
        private readonly VisualElement[] caps = new VisualElement[4];
        private readonly float[] shown = new float[4];
        private readonly VisualElement[] lamps = new VisualElement[LampNames.Length];
        private readonly Label gear, kmh, display;
        private Plan plan;

        public DashboardView()
        {
            style.width = 1024f * Scale;
            style.height = 256f * Scale;
            for (int i = 0; i < needles.Length; i++)
            {
                Add(needles[i] = new VisualElement());
                needles[i].style.position = Position.Absolute;
                needles[i].style.backgroundColor = new Color(0.93f, 0.34f, 0.2f);
                needles[i].style.borderTopLeftRadius = needles[i].style.borderTopRightRadius = 2f;
            }

            for (int i = 0; i < caps.Length; i++)
            {
                Add(caps[i] = new VisualElement());
                caps[i].style.position = Position.Absolute;
                caps[i].style.backgroundColor = new Color(0.1f, 0.1f, 0.1f);
                UiStyle.SetBorder(caps[i], 1f, new Color(0.3f, 0.3f, 0.3f));
            }

            for (int i = 0; i < lamps.Length; i++)
            {
                Add(lamps[i] = new VisualElement());
                lamps[i].AddToClassList($"z-lamp-{LampNames[i]}");
                lamps[i].style.position = Position.Absolute;
                lamps[i].style.width = lamps[i].style.height = 24f * Scale;
            }

            Add(gear = CreateReading(15));
            Add(kmh = CreateReading(15));
            Add(display = CreateReading(14));
        }

        private static Label CreateReading(int size)
        {
            Label label = UiStyle.CreateHead("", size, TextAnchor.MiddleCenter);
            label.style.position = Position.Absolute;
            label.style.color = Ink;
            return label;
        }

        private static Plan PlanOf(VehicleKind kind)
        {
            switch (kind)
            {
                case VehicleKind.Pickup:
                case VehicleKind.Truck: return Heavy;
                case VehicleKind.Motorbike: return Sports;
                default: return Standard;
            }
        }

        public void Refresh(Vehicle car, float hour, float degrees)
        {
            if (plan != PlanOf(car.Kind)) Arrange(PlanOf(car.Kind));
            int gears = car.Kind == VehicleKind.Truck || car.Kind == VehicleKind.Motorbike ? 5 : 4;
            float share = Mathf.Sign(car.Speed) * car.SpeedShare, speed = Mathf.Abs(car.Speed) * 3.6f;
            Turn(0, CarGauges.Revs(share, gears, car.IsRunning), Sweep);
            Turn(1, speed / KmhOnDial, Sweep);
            Turn(2, car.Fuel, SmallSweep);
            Turn(3, car.Health, SmallSweep);
            gear.text = CarGauges.Gear(share, gears);
            kmh.text = $"{speed:0}";
            int minutes = Mathf.FloorToInt(hour * 60f);
            display.text = $"{minutes / 60 % 24:00}:{minutes % 60:00}   {degrees:0} °C";
            bool isBlinkOn = Time.unscaledTime % 0.8f < 0.5f;
            Light(0, car.IsLightOn && car.IsRunning, Green);
            Light(1, car.IsStarting, Red);
            Light(2, car.Health < 0.4f && (car.Health > 0.15f || isBlinkOn), car.Health < 0.15f ? Red : Amber);
            Light(3, car.Fuel < 0.15f && (car.Fuel > 0.05f || isBlinkOn), Amber);
            Light(4, car.IsGlassBroken && !car.IsOpen, Amber);
            Light(5, car.Road.IsSnowy || car.IsStuck, Blue);
            // The lamps behind the dials go on with the headlights.
            style.unityBackgroundImageTintColor = car.IsLightOn && car.IsRunning ? Color.white : new Color(0.8f, 0.8f, 0.8f);
        }

        private void Arrange(Plan next)
        {
            if (plan != null) RemoveFromClassList(plan.Picture);
            plan = next;
            AddToClassList(plan.Picture);
            PlaceNeedle(0, plan.Revs, 3.5f);
            PlaceNeedle(1, plan.Speed, 3.5f);
            PlaceNeedle(2, plan.Fuel, 2.5f);
            PlaceNeedle(3, plan.Engine, 2.5f);
            for (int i = 0; i < lamps.Length; i++)
            {
                lamps[i].style.left = (plan.Lamps.x + 6f + i % 2 * 41f) * Scale;
                lamps[i].style.top = (plan.Lamps.y + 11f + i / 2 * 53f) * Scale;
            }

            PlaceReading(gear, plan.Revs.X, plan.Revs.Y + plan.Revs.Radius * 0.42f + 13f, 30f);
            PlaceReading(kmh, plan.Speed.X, plan.Speed.Y + plan.Speed.Radius * 0.42f + 13f, 52f);
            PlaceReading(display, plan.Display.X, 108f, plan.Display.Width);
        }

        private static void PlaceReading(Label label, float x, float y, float width)
        {
            const float height = 30f;
            label.style.left = (x - width / 2f) * Scale;
            label.style.top = (y - height / 2f) * Scale;
            label.style.width = width * Scale;
            label.style.height = height * Scale;
        }

        /// <summary>It stands upright, and turns around a point close to its lower end.</summary>
        private void PlaceNeedle(int index, (float X, float Y, float Radius) dial, float wide)
        {
            const float tail = 0.14f, reach = 0.8f;
            float length = dial.Radius * (tail + reach) * Scale, x = dial.X * Scale, y = dial.Y * Scale, cap = dial.Radius * 0.13f * Scale;
            VisualElement needle = needles[index], middle = caps[index];
            needle.style.width = wide;
            needle.style.height = length;
            needle.style.left = x - wide / 2f;
            needle.style.top = y - dial.Radius * reach * Scale;
            needle.style.transformOrigin = new TransformOrigin(wide / 2f, dial.Radius * reach * Scale, 0f);
            middle.style.width = middle.style.height = cap * 2f;
            middle.style.left = x - cap;
            middle.style.top = y - cap;
            middle.style.borderTopLeftRadius = middle.style.borderTopRightRadius = middle.style.borderBottomLeftRadius = middle.style.borderBottomRightRadius = cap;
        }

        private void Turn(int index, float share, float sweep)
        {
            const float followRate = 9f;
            shown[index] = Mathf.Lerp(shown[index], Mathf.Clamp01(share), 1f - Mathf.Exp(-followRate * Time.unscaledDeltaTime));
            float angle = Mathf.Lerp(-sweep, sweep, shown[index]);
            needles[index].style.rotate = new Rotate(new Angle(angle));
        }

        private void Light(int index, bool isOn, Color color)
        {
            UiStyle.Show(lamps[index], isOn);
            lamps[index].style.unityBackgroundImageTintColor = color;
        }
    }
}
