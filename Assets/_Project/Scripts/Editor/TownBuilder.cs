using System;
using System.Linq;
using ProjectZ.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static ProjectZ.Editor.PrototypeSetup;

namespace ProjectZ.Editor
{
    /// <summary>Turns <see cref="TownLayout"/> into the Town scene and its loot tables.</summary>
    internal static class TownBuilder
    {
        internal const string ScenePath = Root + "/Scenes/Town.unity";
        internal const string SpawnConfigPath = Root + "/Configs/TownSpawns.asset";

        private const float LootHeight = 0.8f;

        /// <summary>For a changed layout. Everything added to the scene by hand is lost, so it asks first.</summary>
        [MenuItem("Project Z/Rebuild Town")]
        private static void Rebuild()
        {
            if (!EditorUtility.DisplayDialog("Rebuild Town", "This makes the Town scene again from the town plan. " +
                    "Anything you added to that scene by hand is lost.", "Rebuild", "Cancel")) return;

            // Not while it is open: a missing scene file would leave the editor with an unsaved copy.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DeleteAsset(ScenePath);
            Run();
        }

        /// <summary>Opens the town, building it first when it does not exist. Delete the scene to rebuild it.</summary>
        internal static void CreateIfMissing()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                CreateBorder(TownLayout.HalfSize);
                CompleteOpenScene();
                AnimalBuilder.AddHomesToScene();
                SaveOpenScene(ScenePath);
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var layout = new TownLayout();
            CreateLighting();
            Transform town = CreateGround();
            foreach (Block block in layout.Blocks) CreateBlock(town, block);
            foreach ((Place place, Spot spot) in layout.Loot) CreateLootBox(town, place, spot, 0f);
            foreach ((Place place, Spot spot) in layout.RoofLoot)
            {
                CreateLootBox(town, place, spot, TownLayout.RoofTop);
            }

            foreach (Flight flight in layout.Flights) CreateSlope(town, flight);
            CreateBorder(TownLayout.HalfSize);

            // Added last: it scans the solid objects above.
            var navMesh = new SerializedObject(town.gameObject.AddComponent<ArenaNavMesh>());
            const float size = TownLayout.HalfSize * 2f + 10f;
            Property(navMesh, "bounds").boundsValue = new Bounds(Vector3.zero, new Vector3(size, 20f, size));
            navMesh.ApplyModifiedPropertiesWithoutUndo();

            PlayerCharacter player = CreateGame(
                SpawnConfigPath, ToPositions(layout.SpawnPoints), ToPositions(layout.StartingZombies));
            Transform roofs = new GameObject("Roofs").transform;
            foreach (Block roof in layout.Roofs) CreateRoof(roofs, roof, player.transform, false);
            // Part of the town, because it is walkable.
            foreach (Block roof in layout.WalkableRoofs) CreateRoof(town, roof, player.transform, true);

            CompleteOpenScene();
            AnimalBuilder.AddHomesToScene();
            SaveOpenScene(ScenePath);
        }

        /// <summary>Loot by place. The town restocks slowly, so exploring pays more than waiting.</summary>
        internal static void CreateLootTables(ItemConfig ammo, ItemConfig shells, ItemConfig bandage, ItemConfig food,
            ItemConfig water, ItemConfig cloth, ItemConfig wood, ItemConfig scrap, ItemConfig shotgun, ItemConfig smg)
        {
            Fill(Place.Home, (food, 0.35f, 1, 1), (water, 0.35f, 1, 1), (cloth, 0.5f, 1, 3), (wood, 0.3f, 1, 2),
                (bandage, 0.15f, 1, 1), (ammo, 0.25f, 6, 12), (shells, 0.1f, 2, 4));
            Fill(Place.Market, (food, 0.65f, 1, 2), (water, 0.65f, 1, 2), (cloth, 0.15f, 1, 2));
            Fill(Place.Clinic, (bandage, 0.8f, 1, 2), (cloth, 0.6f, 1, 3), (water, 0.25f, 1, 1));
            Fill(Place.Warehouse, (scrap, 0.8f, 2, 4), (wood, 0.7f, 1, 3), (ammo, 0.25f, 8, 16), (shells, 0.2f, 2, 6));
            Fill(Place.Checkpoint, (ammo, 0.9f, 15, 30), (shells, 0.6f, 4, 10), (shotgun, 0.3f, 1, 1),
                (smg, 0.2f, 1, 1), (bandage, 0.25f, 1, 1));
        }

        /// <summary>The outer places. They hold what the middle of the town does not.</summary>
        internal static void CreateOuterLootTables(ItemConfig ammo, ItemConfig shells, ItemConfig rifleAmmo,
            ItemConfig bandage, ItemConfig firstAid, ItemConfig food, ItemConfig water, ItemConfig cloth,
            ItemConfig wood, ItemConfig scrap, ItemConfig shotgun, ItemConfig smg, ItemConfig rifle,
            ItemConfig assault, ItemConfig machete)
        {
            Fill(Place.GasStation, (food, 0.5f, 1, 2), (water, 0.6f, 1, 2), (scrap, 0.6f, 1, 3), (cloth, 0.3f, 1, 2));
            Fill(Place.Police, (ammo, 0.8f, 12, 24), (shells, 0.5f, 4, 8), (shotgun, 0.3f, 1, 1), (smg, 0.2f, 1, 1),
                (bandage, 0.3f, 1, 1));
            Fill(Place.Farm, (food, 0.5f, 1, 2), (wood, 0.7f, 2, 4), (machete, 0.3f, 1, 1), (rifle, 0.2f, 1, 1),
                (rifleAmmo, 0.4f, 4, 8), (water, 0.3f, 1, 1));
            Fill(Place.Camp, (rifleAmmo, 0.9f, 10, 20), (assault, 0.25f, 1, 1), (rifle, 0.25f, 1, 1),
                (firstAid, 0.5f, 1, 1), (food, 0.3f, 1, 1), (scrap, 0.4f, 1, 3));
            Fill(Place.School, (food, 0.4f, 1, 1), (water, 0.4f, 1, 1), (cloth, 0.6f, 1, 3), (bandage, 0.35f, 1, 1),
                (firstAid, 0.15f, 1, 1), (wood, 0.4f, 1, 2));
        }

        private static void Fill(Place place, params (ItemConfig Item, float Chance, int Min, int Max)[] entries)
        {
            var table = LoadOrCreate<LootTable>(LootTablePath(place), ("RestockSeconds", 600f));
            if (table.Entries.Count > 0) return;
            foreach ((ItemConfig item, float chance, int min, int max) in entries)
            {
                AddLoot(table, item, chance, min, max);
            }
        }

        private static string LootTablePath(Place place) => $"{Root}/Configs/{place}Loot.asset";

        private static Vector3[] ToPositions(System.Collections.Generic.IReadOnlyList<Spot> spots) =>
            spots.Select(spot => new Vector3(spot.X, 0f, spot.Z)).ToArray();

        private static Transform CreateGround()
        {
            Transform town = new GameObject("Town").transform;
            const float size = TownLayout.HalfSize * 2f + 2f;
            Material grass = CreateMaterial("Grass", new Color(0.2f, 0.24f, 0.16f));
            Material road = CreateMaterial("Road", new Color(0.16f, 0.16f, 0.17f));
            Shape(PrimitiveType.Cube, town, "Ground", Vector3.down * 0.5f, new Vector3(size, 1f, size), grass, true)
                .isStatic = true;
            Shape(PrimitiveType.Cube, town, "Road North-South", Vector3.zero, new Vector3(8f, 0.04f, size), road, false)
                .isStatic = true;
            // Slightly lower, so the crossing does not flicker.
            Shape(PrimitiveType.Cube, town, "Road East-West", Vector3.zero, new Vector3(size, 0.03f, 8f), road, false)
                .isStatic = true;
            return town;
        }

        private static void CreateBlock(Transform parent, Block block)
        {
            GameObject shape = Shape(PrimitiveType.Cube, parent, block.Kind.ToString(),
                new Vector3(block.X, block.Height / 2f, block.Z),
                new Vector3(block.Width, block.Height, block.Depth), MaterialOf(block.Kind), true);
            shape.isStatic = true;
            if (block.Kind != BlockKind.Tree) return;

            Shape(PrimitiveType.Sphere, parent, "Leaves", new Vector3(block.X, block.Height + 0.6f, block.Z),
                new Vector3(2.8f, 2.4f, 2.8f), CreateMaterial("Leaves", new Color(0.13f, 0.2f, 0.1f)), false)
                .isStatic = true;
        }

        /// <summary>An invisible slope over the steps, which walks better than edges do.</summary>
        private static void CreateSlope(Transform parent, Flight flight)
        {
            const float thickness = 0.2f;
            var direction = new Vector3(flight.DirectionX, 0f, flight.DirectionZ);
            Vector3 way = direction * Flight.Length + Vector3.up * TownLayout.RoofTop;
            Quaternion rotation = Quaternion.LookRotation(way);
            var slope = new GameObject("Slope").AddComponent<BoxCollider>();
            slope.transform.SetParent(parent, false);
            slope.transform.SetPositionAndRotation(
                new Vector3(flight.X, 0f, flight.Z) + way / 2f - rotation * Vector3.up * (thickness / 2f), rotation);
            slope.size = new Vector3(Flight.Width, thickness, way.magnitude);
        }

        private static Material MaterialOf(BlockKind kind)
        {
            switch (kind)
            {
                case BlockKind.Wall: return CreateMaterial("HouseWall", new Color(0.45f, 0.42f, 0.38f));
                case BlockKind.Fence: return CreateMaterial("Fence", new Color(0.25f, 0.25f, 0.27f));
                case BlockKind.Barrier: return CreateMaterial("Barrier", new Color(0.5f, 0.45f, 0.3f));
                case BlockKind.Shelf: return CreateMaterial("Shelf", new Color(0.35f, 0.38f, 0.42f));
                case BlockKind.Crate: return CreateMaterial("Crate", new Color(0.4f, 0.28f, 0.16f));
                case BlockKind.Car: return CreateMaterial("Car", new Color(0.35f, 0.15f, 0.12f));
                case BlockKind.Stairs: return CreateMaterial("Stairs", new Color(0.36f, 0.36f, 0.38f));
                case BlockKind.Tree: return CreateMaterial("Trunk", new Color(0.22f, 0.16f, 0.1f));
                default: throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
            }
        }

        private static void CreateLootBox(Transform parent, Place place, Spot spot, float ground)
        {
            GameObject box = Shape(PrimitiveType.Cube, parent, $"{place} Loot",
                new Vector3(spot.X, ground + LootHeight / 2f, spot.Z),
                new Vector3(TownLayout.LootWidth, LootHeight, TownLayout.LootDepth),
                CreateMaterial("Loot", Color.white), true);
            var container = box.AddComponent<LootContainer>();
            Set(container, "table", AssetDatabase.LoadAssetAtPath<LootTable>(LootTablePath(place)));
            Set(container, "body", box.GetComponent<Renderer>());
        }

        private static void CreateRoof(Transform parent, Block roof, Transform viewer, bool isSolid)
        {
            // One without stairs is not solid, so that nothing below it, such as a crate, gets a low ceiling.
            GameObject shape = Shape(PrimitiveType.Cube, parent, "Roof",
                new Vector3(roof.X, roof.Height + TownLayout.RoofThickness / 2f, roof.Z),
                new Vector3(roof.Width, TownLayout.RoofThickness, roof.Depth),
                CreateMaterial("Roof", new Color(0.24f, 0.2f, 0.19f)), isSolid);
            Set(shape.AddComponent<BuildingRoof>(), "viewer", viewer);
        }
    }
}
