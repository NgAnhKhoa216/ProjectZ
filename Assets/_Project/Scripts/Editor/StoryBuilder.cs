using System;
using System.Linq;
using ProjectZ.Gameplay;
using UnityEditor;
using UnityEngine;
using static ProjectZ.Editor.PrototypeSetup;

namespace ProjectZ.Editor
{
    /// <summary>Puts the radio, its parts and the helicopter into the open town, once.</summary>
    internal static class StoryBuilder
    {
        internal static void AddToScene()
        {
            if (GameObject.Find("Story") != null) return;
            var layout = new TownLayout();
            Transform root = new GameObject("Story").transform;
            var manager = root.gameObject.AddComponent<StoryManager>();
            Set(manager, "session", GameObject.Find("Game Session").GetComponent<GameSession>());
            Set(manager, "spawner", GameObject.Find("Zombie Spawner").GetComponent<ZombieSpawner>());

            Set(manager, "parts", layout.StoryParts.Select((part, i) =>
                (UnityEngine.Object)CreateItem(manager, i, part.Name, part.PlaceName, part.Spot, StoryModel.OfPart(i))).ToArray());
            Set(manager, "radio", CreateItem(manager, -1, "radio", "Police station", layout.Radio, StoryModel.OfRadio()));

            Transform landing = Child(root, "Landing Place", new Vector3(layout.Landing.X, 0f, layout.Landing.Z));
            TownBuilder.Show(landing, "Landing", StoryModel.OfLandingPlace(), false);
            Set(manager, "landing", landing);

            Transform helicopter = Child(root, "Helicopter", landing.position);
            TownBuilder.Show(helicopter, "Hull", StoryModel.OfHelicopter(), false);
            Transform rotor = Child(helicopter, "Rotor", new Vector3(0f, 3.1f, 0f));
            TownBuilder.Show(rotor, "Rotor", StoryModel.OfRotor(true), false);
            Transform tail = Child(helicopter, "Tail Rotor", new Vector3(0.16f, 2.75f, -6.4f));
            TownBuilder.Show(tail, "Tail Rotor", StoryModel.OfRotor(false), false);
            Set(manager, "helicopter", helicopter);
            Set(manager, "rotor", rotor);
            Set(manager, "tailRotor", tail);

            // Shows from far away where it is, also at night.
            var beam = Child(helicopter, "Searchlight", new Vector3(0f, 0.5f, 2.6f)).gameObject.AddComponent<Light>();
            beam.type = LightType.Spot;
            beam.transform.localRotation = Quaternion.Euler(72f, 0f, 0f);
            beam.spotAngle = 48f;
            beam.range = 55f;
            beam.intensity = 420f;
            beam.color = new Color(0.9f, 0.95f, 1f);
            helicopter.gameObject.SetActive(false);
        }

        private static StoryItem CreateItem(StoryManager manager, int part, string displayName, string placeName, Spot spot,
            TownModel.Model model)
        {
            bool isRadio = part < 0;
            Transform root = Child(manager.transform, isRadio ? "Radio" : $"Part {displayName}", new Vector3(spot.X, spot.Y, spot.Z));
            // Nothing that walks may get stuck on it.
            var reach = root.gameObject.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.up * 0.5f;
            reach.size = isRadio ? new Vector3(1.7f, 1f, 0.8f) : new Vector3(0.7f, 1f, 0.7f);
            TownBuilder.Show(root, displayName, model, false);

            var glow = Child(root, "Glow", new Vector3(0f, 1.6f, isRadio ? -0.5f : 0f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.85f, 0.45f);
            glow.range = 3.5f;
            glow.intensity = 3f;

            var item = root.gameObject.AddComponent<StoryItem>();
            Set(item, "story", manager);
            var serialized = new SerializedObject(item);
            Property(serialized, "part").intValue = part;
            Property(serialized, "<DisplayName>k__BackingField").stringValue = displayName;
            Property(serialized, "<PlaceName>k__BackingField").stringValue = placeName;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return item;
        }
    }
}
