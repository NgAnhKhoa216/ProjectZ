using System;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.Gameplay;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using static ProjectZ.Editor.PrototypeSetup;

namespace ProjectZ.Editor
{
    /// <summary>Turns <see cref="TownLayout"/> into the Town scene and its loot tables.</summary>
    internal static class TownBuilder
    {
        internal const string ScenePath = Root + "/Scenes/Town.unity";
        internal const string SpawnConfigPath = Root + "/Configs/TownSpawns.asset";

        // Of the scene that is being built.
        private static readonly System.Collections.Generic.Dictionary<string, Transform> Shared =
            new System.Collections.Generic.Dictionary<string, Transform>();
        private static readonly System.Collections.Generic.Dictionary<(TreeSpecies, int), (Mesh, Material[])> Trees =
            new System.Collections.Generic.Dictionary<(TreeSpecies, int), (Mesh, Material[])>();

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
                StoryBuilder.AddToScene();
                AddStarts();
                SaveOpenScene(ScenePath);
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var layout = new TownLayout();
            Shared.Clear();
            Trees.Clear();
            CreateGrass(layout);
            CreateLighting();
            Transform town = CreateGround(layout);
            foreach (Block block in layout.Blocks) CreateBlock(town, block);
            foreach ((Place place, Spot spot) in layout.Loot) CreateLootBox(town, layout, place, spot);
            foreach (Flight flight in layout.Flights.Concat(layout.InnerFlights)) CreateSlope(town, flight);
            foreach (Pane pane in layout.Panes) CreatePane(town, pane);
            CreateBorder(TownLayout.HalfSize);

            // Added last: it scans the solid objects above.
            var navMesh = new SerializedObject(town.gameObject.AddComponent<ArenaNavMesh>());
            const float size = TownLayout.HalfSize * 2f + 10f;
            Property(navMesh, "bounds").boundsValue = new Bounds(Vector3.zero, new Vector3(size, 40f, size));
            navMesh.ApplyModifiedPropertiesWithoutUndo();

            PlayerCharacter player = CreateGame(
                SpawnConfigPath, ToPositions(layout.SpawnPoints), ToPositions(layout.StartingZombies));
            Transform roofs = new GameObject("Roofs").transform;
            foreach (Block roof in layout.Roofs) CreateRoof(roofs, roof, player.transform, false);
            // Part of the town, because it is walkable.
            foreach (Block roof in layout.WalkableRoofs) CreateRoof(town, roof, player.transform, true);
            foreach (Block[] floor in layout.Floors) CreateFloor(town, floor, player.transform);

            for (int i = 0; i < layout.Cars.Count; i++) CreateCar(layout.Cars[i], i);
            CompleteOpenScene();
            AddDoors(layout.Doors);
            AnimalBuilder.AddHomesToScene();
            StoryBuilder.AddToScene();
            AddStarts();
            SaveOpenScene(ScenePath);
            // The materials of the town.
            AssetDatabase.SaveAssets();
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
            Fill(Place.Apartment, (food, 0.45f, 1, 2), (water, 0.45f, 1, 2), (cloth, 0.6f, 1, 3), (bandage, 0.25f, 1, 1),
                (ammo, 0.3f, 6, 12), (shells, 0.15f, 2, 4), (scrap, 0.3f, 1, 2));
        }

        /// <summary>The districts outside the ring road, and fuel for the way there.</summary>
        internal static void CreateFarLootTables(ItemConfig ammo, ItemConfig shells, ItemConfig rifleAmmo, ItemConfig bandage,
            ItemConfig firstAid, ItemConfig food, ItemConfig water, ItemConfig cloth, ItemConfig wood, ItemConfig scrap,
            ItemConfig shotgun, ItemConfig smg, ItemConfig rifle, ItemConfig assault, ItemConfig machete,
            ItemConfig disinfectant, ItemConfig pills, ItemConfig splint, ItemConfig fuel)
        {
            Fill(Place.Hospital, (bandage, 0.8f, 1, 3), (firstAid, 0.4f, 1, 1), (disinfectant, 0.6f, 1, 2), (pills, 0.6f, 1, 2),
                (splint, 0.4f, 1, 1), (cloth, 0.4f, 1, 3), (water, 0.25f, 1, 1));
            Fill(Place.Church, (food, 0.5f, 1, 2), (water, 0.4f, 1, 2), (cloth, 0.7f, 2, 4), (wood, 0.5f, 1, 3), (bandage, 0.3f, 1, 1));
            Fill(Place.Factory, (scrap, 0.9f, 3, 6), (wood, 0.5f, 2, 4), (fuel, 0.35f, 1, 1), (machete, 0.1f, 1, 1), (shells, 0.2f, 2, 6));
            Fill(Place.Garage, (fuel, 0.7f, 1, 2), (scrap, 0.9f, 2, 5), (cloth, 0.3f, 1, 2));
            Fill(Place.Motel, (food, 0.35f, 1, 1), (water, 0.45f, 1, 2), (cloth, 0.7f, 1, 3), (ammo, 0.35f, 6, 12), (pills, 0.2f, 1, 1),
                (shotgun, 0.06f, 1, 1));
            Fill(Place.MarketShelf, (food, 0.55f, 1, 2), (water, 0.4f, 1, 2), (cloth, 0.12f, 1, 2), (bandage, 0.07f, 1, 1), (pills, 0.05f, 1, 1));
            Fill(Place.Diner, (food, 0.8f, 1, 3), (water, 0.7f, 1, 3), (cloth, 0.2f, 1, 2));
            Fill(Place.Military, (rifleAmmo, 0.9f, 15, 30), (ammo, 0.6f, 15, 30), (assault, 0.35f, 1, 1), (rifle, 0.2f, 1, 1),
                (smg, 0.2f, 1, 1), (firstAid, 0.5f, 1, 1), (food, 0.3f, 1, 2), (fuel, 0.25f, 1, 1));
            foreach ((Place place, float chance) in new[]
            {
                (Place.GasStation, 0.6f), (Place.Farm, 0.35f), (Place.Warehouse, 0.25f), (Place.Camp, 0.2f)
            })
            {
                AddLoot(AssetDatabase.LoadAssetAtPath<LootTable>(LootTablePath(place)), fuel, chance, 1, 1);
            }
        }

        /// <summary>Also into tables that exist already.</summary>
        internal static void AddMedicine(ItemConfig disinfectant, ItemConfig pills)
        {
            foreach ((Place place, float clean, float relief) in new[]
            {
                (Place.Clinic, 0.6f, 0.5f), (Place.Home, 0.1f, 0.12f), (Place.Apartment, 0.12f, 0.15f),
                (Place.School, 0.25f, 0.1f), (Place.Market, 0.08f, 0.15f), (Place.Camp, 0.2f, 0.2f),
                (Place.Police, 0.1f, 0.15f)
            })
            {
                var table = AssetDatabase.LoadAssetAtPath<LootTable>(LootTablePath(place));
                AddLoot(table, disinfectant, clean, 1, 1);
                AddLoot(table, pills, relief, 1, 2);
            }
        }

        /// <summary>What dead zombies carry. Most have next to nothing.</summary>
        internal static void CreatePockets(ItemConfig ammo, ItemConfig shells, ItemConfig bandage, ItemConfig firstAid,
            ItemConfig food, ItemConfig water, ItemConfig cloth, ItemConfig scrap, ItemConfig shotgun, ItemConfig smg,
            ItemConfig disinfectant, ItemConfig pills)
        {
            Fill($"{Root}/Configs/ZombiePockets.asset", (cloth, 0.3f, 1, 2), (food, 0.05f, 1, 1), (water, 0.05f, 1, 1), (pills, 0.05f, 1, 1),
                (ammo, 0.07f, 3, 8), (bandage, 0.05f, 1, 1), (scrap, 0.08f, 1, 1));
            Fill($"{Root}/Configs/CopPockets.asset", (ammo, 0.9f, 8, 18), (shells, 0.35f, 2, 6), (shotgun, 0.12f, 1, 1), (smg, 0.08f, 1, 1),
                (bandage, 0.25f, 1, 1), (cloth, 0.3f, 1, 2));
            Fill($"{Root}/Configs/MedicPockets.asset", (bandage, 0.7f, 1, 2), (pills, 0.6f, 1, 2), (disinfectant, 0.5f, 1, 1),
                (firstAid, 0.15f, 1, 1), (cloth, 0.3f, 1, 2));
        }

        private static void Fill(Place place, params (ItemConfig Item, float Chance, int Min, int Max)[] entries) =>
            Fill(LootTablePath(place), entries);

        private static void Fill(string path, params (ItemConfig Item, float Chance, int Min, int Max)[] entries)
        {
            var table = LoadOrCreate<LootTable>(path, ("RestockSeconds", 600f));
            if (table.Entries.Count > 0) return;
            foreach ((ItemConfig item, float chance, int min, int max) in entries)
            {
                AddLoot(table, item, chance, min, max);
            }
        }

        private static string LootTablePath(Place place) => $"{Root}/Configs/{place}Loot.asset";

        private static Vector3[] ToPositions(System.Collections.Generic.IReadOnlyList<Spot> spots) =>
            spots.Select(spot => new Vector3(spot.X, spot.Y, spot.Z)).ToArray();

        private static Transform CreateGround(TownLayout layout)
        {
            Transform town = new GameObject("Town").transform;
            const float size = TownLayout.HalfSize * 2f + 2f;
            CreateSolid(town, "Ground", Vector3.down * 0.5f, new Vector3(size, 1f, size));
            Show(town, "Streets", TownModel.OfStreets(layout));
            for (int i = 0; i < TownModel.NatureParts * TownModel.NatureParts; i++)
            {
                Show(town, $"Nature {i}", TownModel.OfNature(layout, i));
            }

            return town;
        }

        private static void CreateBlock(Transform parent, Block block)
        {
            Transform solid = CreateSolid(parent, block.Kind.ToString(), MiddleOf(block),
                new Vector3(block.Width, block.Height, block.Depth));
            if (block.Kind == BlockKind.Tree)
            {
                PlantTree(solid, block);
                return;
            }

            // Below the solid part, so that a hidden floor hides both.
            Show(solid, "Look", TownModel.OfBlock(block));
        }

        /// <summary>There are hundreds, so they share a few shapes with one renderer each. Each one is turned another way.</summary>
        private static void PlantTree(Transform solid, Block block)
        {
            int number = Mathf.Abs((int)(block.X * 37f + block.Z * 91f));
            Transform look = Child(solid, "Look", Vector3.down * block.Height / 2f);
            look.localRotation = Quaternion.Euler(0f, number * 47 % 360, 0f);
            TreeSpecies species = TreeModel.SpeciesAt(block.X, block.Z);
            int variant = TreeModel.VariantAt(block.X, block.Z);
            if (!Trees.TryGetValue((species, variant), out (Mesh Mesh, Material[] Materials) shape))
            {
                shape = Join($"Tree {species} {variant}", TreeModel.Of(species, variant));
                Trees.Add((species, variant), shape);
            }

            look.gameObject.AddComponent<MeshFilter>().sharedMesh = shape.Mesh;
            look.gameObject.AddComponent<MeshRenderer>().sharedMaterials = shape.Materials;
        }

        /// <summary>All looks in one mesh. The first one is the first material.</summary>
        private static (Mesh, Material[]) Join(string name, TownModel.Model model)
        {
            var parts = new CombineInstance[model.Count()];
            int index = 0;
            foreach (MeshShape shape in model.Select(part => part.Value))
            {
                var mesh = new Mesh();
                Fill(mesh, shape);
                parts[index++].mesh = mesh;
            }

            var whole = new Mesh { name = name };
            whole.CombineMeshes(parts, false, false);
            foreach (CombineInstance part in parts) UnityEngine.Object.DestroyImmediate(part.mesh);
            return (whole, model.Select(part => MaterialOf(part.Key)).ToArray());
        }

        /// <summary>Only where it may grow is stored. GrassField does the rest while the game runs.</summary>
        private static void CreateGrass(TownLayout layout)
        {
            var field = new GameObject("Grass").AddComponent<GrassField>();
            var shapes = new UnityEngine.Object[GrassModel.Names.Length];
            var materials = new UnityEngine.Object[shapes.Length];
            for (int i = 0; i < shapes.Length; i++)
            {
                Mesh mesh = FigureBuilder.LoadOrCreateMesh(GrassModel.Names[i]);
                Fill(mesh, GrassModel.Of(i));
                // Lit like the ground below it, or every blade would have another colour.
                if (GrassModel.Names[i] != "Bush") mesh.normals = Enumerable.Repeat(Vector3.up, mesh.vertexCount).ToArray();
                EditorUtility.SetDirty(mesh);
                shapes[i] = mesh;
                (string _, string hex, float _) = TownLooks.Of(GrassModel.Looks[i]);
                ColorUtility.TryParseHtmlString(hex, out Color color);
                Material material = CreateMaterial($"Plant{GrassModel.Names[i]}", color);
                material.SetFloat("_Smoothness", 0.05f);
                // Seen from both sides, and many at once.
                material.SetFloat("_Cull", 0f);
                material.enableInstancing = true;
                EditorUtility.SetDirty(material);
                materials[i] = material;
            }

            Set(field, "shapes", shapes);
            Set(field, "materials", materials);
            var serialized = new SerializedObject(field);
            byte[] free = layout.FindGrass();
            Property(serialized, "size").intValue = (int)(TownLayout.HalfSize * 2f);
            SerializedProperty list = Property(serialized, "free");
            list.arraySize = free.Length;
            for (int i = 0; i < free.Length; i++) list.GetArrayElementAtIndex(i).intValue = free[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Shows a shape that is used many times, but only stores it once.</summary>
        private static void ShowShared(string name, Transform parent, Func<TownModel.Model> create)
        {
            if (!Shared.TryGetValue(name, out Transform first))
            {
                Show(parent, name, create(), false);
                Shared.Add(name, parent);
                return;
            }

            foreach (Transform part in first) UnityEngine.Object.Instantiate(part.gameObject, parent, false).name = part.name;
        }

        /// <summary>One that can be driven. It is not a part of the town, because it does not stay where it is.</summary>
        private static void CreateCar(ParkedCar car, int number)
        {
            VehicleSpec spec = VehicleSpec.Of(car.Kind);
            float width = spec.Width, height = spec.Height, length = spec.Length;
            var root = new GameObject("Car");
            root.transform.SetPositionAndRotation(new Vector3(car.X, 0f, car.Z), Quaternion.Euler(0f, car.Yaw, 0f));
            var reach = root.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.up * height / 2f;
            reach.size = new Vector3(width + 0.5f, height, length + 0.5f);
            root.AddComponent<Rigidbody>().isKinematic = true;

            Transform body = Child(root.transform, "Body", Vector3.zero);
            body.gameObject.layer = CharacterLayer;
            var solid = body.gameObject.AddComponent<BoxCollider>();
            solid.center = Vector3.up * (height / 2f + 0.05f);
            solid.size = new Vector3(width, height - 0.1f, length);
            Show(body, "Car", VehicleModel.Of(car.Kind, car.Paint), false);

            // Zombies walk around it while it stands.
            var hole = root.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            hole.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            hole.center = Vector3.up * height / 2f;
            hole.size = new Vector3(width, height, length);
            hole.carving = true;
            hole.carveOnlyStationary = true;

            var light = Child(root.transform, "Headlight", new Vector3(0f, spec.IsOpen ? 0.9f : height * 0.42f, length / 2f + 0.15f)).gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            light.spotAngle = 78f;
            light.range = 30f;
            light.intensity = 130f;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.shadows = LightShadows.Soft;

            var vehicle = root.AddComponent<Vehicle>();
            Set(vehicle, "headlight", light);
            var serialized = new SerializedObject(vehicle);
            Property(serialized, "number").intValue = number;
            Property(serialized, "kind").intValue = (int)car.Kind;
            Property(serialized, "startFuel").floatValue = car.Fuel;
            Property(serialized, "startHealth").floatValue = car.Health;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Vector3 MiddleOf(Block block) =>
            new Vector3(block.X, block.Bottom + block.Height / 2f, block.Z);

        private static Transform CreateSolid(Transform parent, string name, Vector3 middle, Vector3 size)
        {
            Transform solid = Child(parent, name, middle);
            solid.gameObject.AddComponent<BoxCollider>().size = size;
            return solid;
        }

        /// <summary>
        /// Adds one object per look. Not marked as static: that would merge the meshes in a build, and the
        /// map has to read them.
        /// </summary>
        /// <param name="parent">The solid object it belongs to.</param>
        /// <param name="name">For the hierarchy.</param>
        /// <param name="model">The shapes.</param>
        /// <param name="isInWorld">Whether the shapes are in world positions, and not around the parent.</param>
        internal static void Show(Transform parent, string name, TownModel.Model model, bool isInWorld = true)
        {
            foreach ((Look look, MeshShape shape) in model.Select(part => (part.Key, part.Value)))
            {
                var mesh = new Mesh { name = $"{name} {look}" };
                Fill(mesh, shape);

                var part = new GameObject(mesh.name);
                part.transform.SetParent(parent, false);
                if (isInWorld) part.transform.position = Vector3.zero;
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                part.AddComponent<MeshRenderer>().sharedMaterial = MaterialOf(look);
            }
        }

        /// <summary>Copies a shape into a mesh, replacing what was in it.</summary>
        internal static void Fill(Mesh mesh, MeshShape shape)
        {
            var corners = new Vector3[shape.Positions.Count / 3];
            var uvs = new Vector2[corners.Length];
            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = new Vector3(shape.Positions[i * 3], shape.Positions[i * 3 + 1], shape.Positions[i * 3 + 2]);
                uvs[i] = new Vector2(shape.Uvs[i * 2], shape.Uvs[i * 2 + 1]);
            }

            mesh.Clear();
            // Larger shapes have more corners than 16 bits can count.
            mesh.indexFormat = IndexFormat.UInt32;
            mesh.vertices = corners;
            mesh.uv = uvs;
            mesh.triangles = shape.Triangles.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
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
                new Vector3(flight.X, flight.Y, flight.Z) + way / 2f - rotation * Vector3.up * (thickness / 2f), rotation);
            slope.size = new Vector3(Flight.Width, thickness, way.magnitude);
        }

        private static void CreatePane(Transform parent, Pane pane)
        {
            Transform window = Child(parent, "Window", new Vector3(pane.X, pane.Y, pane.Z));
            window.localRotation = Quaternion.Euler(0f, pane.IsAlongX ? 0f : 90f, 0f);
            var reach = window.gameObject.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.size = new Vector3(pane.Width, TownLayout.PaneHeight, 0.3f);

            Transform intact = Child(window, "Glass", Vector3.zero);
            // Shots look at this layer, and the eyes of zombies do not.
            intact.gameObject.layer = CharacterLayer;
            intact.gameObject.AddComponent<BoxCollider>().size = new Vector3(pane.Width, TownLayout.PaneHeight, 0.06f);
            Show(intact, "Glass", TownModel.OfPane(pane.Width), false);
            Transform broken = Child(window, "Shards", Vector3.zero);
            Show(broken, "Shards", TownModel.OfBrokenPane(pane.Width, (int)(pane.X * 7f + pane.Z * 3f + pane.Y)), false);
            foreach (Renderer part in window.GetComponentsInChildren<Renderer>())
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
            }

            broken.gameObject.SetActive(false);
            var view = window.gameObject.AddComponent<WindowPane>();
            Set(view, "intact", intact.gameObject);
            Set(view, "broken", broken.gameObject);
        }

        private static Material MaterialOf(Look look)
        {
            (string texture, string hex, float metres) = TownLooks.Of(look);
            ColorUtility.TryParseHtmlString(hex, out Color color);
            Material material = CreateMaterial($"Town{look}", color);
            material.SetFloat("_Smoothness", 0.08f);
            if (look == Look.WindowGlass) MakeTransparent(material, 0.32f);
            if (texture == null) return material;

            string path = $"{Root}/Textures/{texture}.png";
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (picture == null) throw new InvalidOperationException($"Texture not found: {path}");
            material.SetTexture("_BaseMap", picture);
            material.SetTextureScale("_BaseMap", Vector2.one / metres);
            return material;
        }

        /// <summary>What the inspector does when Surface Type is set to Transparent.</summary>
        internal static void MakeTransparent(Material material, float alpha)
        {
            Color color = material.GetColor("_BaseColor");
            color.a = alpha;
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            // Pieces are seen from both sides.
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.SetFloat("_Smoothness", 0.85f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }

        private static void CreateLootBox(Transform parent, TownLayout layout, Place place, Spot spot)
        {
            (float width, float height, float depth) = FurnitureModel.LootSize(place, spot);
            Transform box = CreateSolid(parent, $"{place} Loot", new Vector3(spot.X, spot.Y + height / 2f, spot.Z),
                new Vector3(width, height, depth));
            if (FurnitureModel.FacesNorth(layout, spot)) box.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Transform closed = Child(box, "Closed", Vector3.zero);
            Transform opened = Child(box, "Opened", Vector3.zero);
            if (place == Place.MarketShelf)
            {
                // Every second one is turned, so that they do not look like copies.
                if ((int)spot.Z % 2 == 0) box.localRotation = Quaternion.Euler(0f, 180f, 0f);
                ShowShared("Full Shelf", closed, () => FurnitureModel.OfLoot(place, width, height, depth, false));
                ShowShared("Empty Shelf", opened, () => FurnitureModel.OfLoot(place, width, height, depth, true));
            }
            else
            {
                Show(closed, "Closed", FurnitureModel.OfLoot(place, width, height, depth, false), false);
                Show(opened, "Opened", FurnitureModel.OfLoot(place, width, height, depth, true), false);
            }

            opened.gameObject.SetActive(false);

            var container = box.gameObject.AddComponent<LootContainer>();
            Set(container, "table", AssetDatabase.LoadAssetAtPath<LootTable>(LootTablePath(place)));
            Set(container, "closed", closed.gameObject);
            Set(container, "opened", opened.gameObject);
        }

        private static void CreateRoof(Transform parent, Block roof, Transform viewer, bool isSolid)
        {
            Transform root = CreateHidingRoot(parent, "Roof", viewer);
            Show(root, "Roof", TownModel.OfRoof(roof));
            // One without stairs is not solid, so that nothing below it, such as a crate, gets a low ceiling.
            if (!isSolid) return;
            CreateSolid(root, "Surface", new Vector3(roof.X, roof.Height + TownLayout.RoofThickness / 2f, roof.Z),
                new Vector3(roof.Width, TownLayout.RoofThickness, roof.Depth));
        }

        private static void CreateFloor(Transform parent, Block[] pieces, Transform viewer)
        {
            Transform root = CreateHidingRoot(parent, "Floor", viewer);
            Show(root, "Floor", TownModel.OfFloor(pieces));
            foreach (Block piece in pieces)
            {
                CreateSolid(root, "Piece", MiddleOf(piece), new Vector3(piece.Width, piece.Height, piece.Depth));
            }
        }

        private static Transform CreateHidingRoot(Transform parent, string name, Transform viewer)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            Set(root.AddComponent<BuildingRoof>(), "viewer", viewer);
            return root.transform;
        }

        /// <summary>The places where a new game can begin, once.</summary>
        private static void AddStarts()
        {
            var saver = GameObject.Find("Saves").GetComponent<GameSaver>();
            if (saver.transform.childCount > 0) return;
            Set(saver, "starts", ToPositions(new TownLayout().PlayerStarts)
                .Select(place => (UnityEngine.Object)Child(saver.transform, "Start", place)).ToArray());
        }

        /// <summary>Marks where the structure manager puts doors when the game starts.</summary>
        private static void AddDoors(System.Collections.Generic.IReadOnlyList<Doorway> doors)
        {
            var manager = GameObject.Find("Structures").GetComponent<StructureManager>();
            Set(manager, "doorPoints", doors.Select(door =>
            {
                Transform point = new GameObject("Door Point").transform;
                point.SetParent(manager.transform, false);
                point.SetPositionAndRotation(new Vector3(door.X, 0f, door.Z),
                    Quaternion.Euler(0f, door.IsAlongX ? 0f : 90f, 0f));
                return (UnityEngine.Object)point;
            }).ToArray());
        }
    }
}
