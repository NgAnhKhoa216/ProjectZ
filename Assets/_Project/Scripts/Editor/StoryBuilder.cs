using ProjectZ.TownPlan;
using ProjectZ.Gameplay;
using UnityEngine;
using static ProjectZ.Editor.PrototypeSetup;

namespace ProjectZ.Editor
{
    /// <summary>Puts the radio and the helicopter into the open town.</summary>
    internal static class StoryBuilder
    {
        internal static void AddToScene()
        {
            // New each time, because all of it is made here.
            GameObject old = GameObject.Find("Story");
            if (old != null) Object.DestroyImmediate(old);
            var layout = new TownLayout();
            Transform root = new GameObject("Story").transform;
            var manager = root.gameObject.AddComponent<StoryManager>();
            Set(manager, "session", GameObject.Find("Game Session").GetComponent<GameSession>());
            Set(manager, "spawner", GameObject.Find("Zombie Spawner").GetComponent<ZombieSpawner>());

            Set(manager, "radio", CreateRadio(manager, layout.Radio));

            Transform landing = Child(root, "Landing Place", new Vector3(layout.Landing.X, layout.GroundAt(layout.Landing.X, layout.Landing.Z), layout.Landing.Z));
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

        private static StoryItem CreateRadio(StoryManager manager, Spot spot)
        {
            Transform root = Child(manager.transform, "Radio", new Vector3(spot.X, spot.Y + TownView.Layout.GroundAt(spot.X, spot.Z), spot.Z));
            // Nothing that walks may get stuck on it.
            var reach = root.gameObject.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.up * 0.6f;
            reach.size = new Vector3(1.7f, 1.2f, 0.8f);
            TownBuilder.Show(root, "Radio", StoryModel.OfRadio(), false);

            var glow = Child(root, "Glow", new Vector3(0f, 1.6f, -0.5f)).gameObject.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.85f, 0.45f);
            glow.range = 3.5f;
            glow.intensity = 3f;

            var item = root.gameObject.AddComponent<StoryItem>();
            Set(item, "story", manager);
            return item;
        }
    }
}
