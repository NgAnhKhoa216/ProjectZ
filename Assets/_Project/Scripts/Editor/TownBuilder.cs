using ProjectZ.TownPlan;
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
    /// <summary>Makes the Town scene, in which <see cref="TownView"/> builds the town, and the loot tables.</summary>
    internal static class TownBuilder
    {
        internal const string ScenePath = Root + "/Scenes/Town.unity";
        internal const string SpawnConfigPath = Root + "/Configs/TownSpawns.asset";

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
                var existing = GameObject.Find("Town");
                if (existing == null || existing.GetComponent<TownView>() == null)
                {
                    Debug.LogWarning("The map has grown. Run Project Z > Rebuild Town to get the new one.");
                }
                else
                {
                    FillTown(existing.GetComponent<TownView>());
                    if (Property(new SerializedObject(existing.GetComponent<TownView>()), "plan").intValue != SaveData.CurrentTownPlan)
                    {
                        Debug.LogWarning("The town has new buildings. Run Project Z > Rebuild Town to get their doors and zombies.");
                    }
                }

                CompleteOpenScene();
                AnimalBuilder.AddHomesToScene();
                StoryBuilder.AddToScene();
                SaveOpenScene(ScenePath);
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var layout = new TownLayout();
            CreateGrass();
            CreateLighting();
            // Everything that stands around is made from the plan when the game starts.
            var town = new GameObject("Town").AddComponent<TownView>();
            var navMesh = new SerializedObject(town.gameObject.AddComponent<ArenaNavMesh>());
            Property(navMesh, "bounds").boundsValue = new Bounds(Vector3.up * 10f, new Vector3(TownLand.HalfWidth * 2f + 10f, 60f, TownLand.HalfDepth * 2f + 10f));
            navMesh.ApplyModifiedPropertiesWithoutUndo();

            PlayerCharacter player = CreateGame(
                SpawnConfigPath, ToPositions(layout.SpawnPoints), ToPositions(layout.StartingZombies));
            Set(town, "viewer", player.transform);
            var built = new SerializedObject(town);
            Property(built, "plan").intValue = SaveData.CurrentTownPlan;
            built.ApplyModifiedPropertiesWithoutUndo();
            FillTown(town);
            CompleteOpenScene();
            AddDoors(layout.AllDoors);
            AnimalBuilder.AddHomesToScene();
            StoryBuilder.AddToScene();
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

        /// <summary>Little in each, because every room has some.</summary>
        internal static void CreateFurnitureLootTables(ItemConfig ammo, ItemConfig shells, ItemConfig rifleAmmo, ItemConfig bandage,
            ItemConfig firstAid, ItemConfig food, ItemConfig water, ItemConfig cloth, ItemConfig wood, ItemConfig scrap, ItemConfig shotgun,
            ItemConfig machete, ItemConfig pistol, ItemConfig disinfectant, ItemConfig pills, ItemConfig splint, ItemConfig fuel)
        {
            Fill(Place.Fridge, (food, 0.35f, 1, 1), (water, 0.35f, 1, 1));
            Fill(Place.Closet, (cloth, 0.55f, 1, 2), (bandage, 0.06f, 1, 1), (ammo, 0.05f, 4, 8));
            Fill(Place.Medicine, (bandage, 0.3f, 1, 1), (pills, 0.22f, 1, 1), (disinfectant, 0.22f, 1, 1), (splint, 0.06f, 1, 1), (firstAid, 0.04f, 1, 1), (cloth, 0.15f, 1, 1));
            Fill(Place.Drawers, (scrap, 0.2f, 1, 1), (cloth, 0.16f, 1, 1), (ammo, 0.1f, 4, 10), (shells, 0.05f, 2, 4), (pills, 0.07f, 1, 1), (bandage, 0.08f, 1, 1), (pistol, 0.012f, 1, 1));
            Fill(Place.Tools, (scrap, 0.45f, 1, 2), (wood, 0.28f, 1, 2), (fuel, 0.05f, 1, 1), (shells, 0.04f, 2, 4), (machete, 0.015f, 1, 1));
            // Tables from before this: more to eat in a fridge, and no bullets between the clothes.
            Change(Place.Fridge, food, 0.35f, 0.55f);
            Change(Place.Fridge, water, 0.35f, 0.5f);
            Change(Place.Closet, ammo, 0.05f, 0f);
            Change(Place.Closet, cloth, 0.55f, 0.75f);

            Fill(Place.Lockers, (ammo, 0.25f, 5, 12), (rifleAmmo, 0.1f, 3, 6), (cloth, 0.3f, 1, 2), (bandage, 0.15f, 1, 1), (food, 0.1f, 1, 1), (pistol, 0.03f, 1, 1), (shotgun, 0.015f, 1, 1));
        }

        /// <summary>A number that somebody has changed by hand stays.</summary>
        private static void Change(Place place, ItemConfig item, float from, float to)
        {
            var table = new SerializedObject(AssetDatabase.LoadAssetAtPath<LootTable>(LootTablePath(place)));
            SerializedProperty entries = Property(table, "entries");
            for (int i = 0; i < entries.arraySize; i++)
            {
                SerializedProperty entry = entries.GetArrayElementAtIndex(i), chance = entry.FindPropertyRelative("chance");
                if (entry.FindPropertyRelative("item").objectReferenceValue == item && Mathf.Approximately(chance.floatValue, from)) chance.floatValue = to;
            }

            table.ApplyModifiedPropertiesWithoutUndo();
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
            spots.Select(spot => new Vector3(spot.X, spot.Y + TownView.Layout.GroundAt(spot.X, spot.Z), spot.Z)).ToArray();

        /// <summary>Gives the town the materials and the loot, which it cannot find by itself.</summary>
        private static void FillTown(TownView town)
        {
            Set(town, "materials", Enum.GetValues(typeof(Look)).Cast<Look>().Select(look => look == Look.None ? null : (UnityEngine.Object)MaterialOf(look)).ToArray());
            Material soft = CreateMaterial("SnowSoft", new Color(0.93f, 0.95f, 0.99f)), hard = CreateMaterial("SnowHard", new Color(0.93f, 0.95f, 0.99f));
            MakeTransparent(soft, 0f);
            soft.SetFloat("_Cull", (float)CullMode.Back);
            foreach (Material snow in new[] { soft, hard })
            {
                snow.SetFloat("_Smoothness", 0.12f);
                EditorUtility.SetDirty(snow);
            }

            // Below rain and glass.
            soft.renderQueue = (int)RenderQueue.Transparent - 50;
            Set(town, "softSnow", soft);
            Set(town, "hardSnow", hard);
            Set(town, "tables", Enum.GetValues(typeof(Place)).Cast<Place>().Select(place => (UnityEngine.Object)AssetDatabase.LoadAssetAtPath<LootTable>(LootTablePath(place))).ToArray());
        }

        /// <summary>The shapes and materials of the plants. GrassField does the rest while the game runs.</summary>
        private static void CreateGrass()
        {
            var field = new GameObject("Grass").AddComponent<GrassField>();
            var shapes = new UnityEngine.Object[GrassModel.Names.Length];
            var materials = new UnityEngine.Object[shapes.Length];
            for (int i = 0; i < shapes.Length; i++)
            {
                Mesh mesh = FigureBuilder.LoadOrCreateMesh(GrassModel.Names[i]);
                Fill(mesh, GrassModel.Of(i));
                // Lit like the ground below it, or every blade would have another colour.
                if (!GrassModel.Names[i].StartsWith("Bush")) mesh.normals = Enumerable.Repeat(Vector3.up, mesh.vertexCount).ToArray();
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

        private static Material MaterialOf(Look look)
        {
            (string texture, string hex, float metres) = TownLooks.Of(look);
            ColorUtility.TryParseHtmlString(hex, out Color color);
            Material material = CreateMaterial($"Town{look}", color);
            // Paint and windows shine, and everything else is dusty.
            bool isPaint = look == Look.CarRed || look == Look.CarBlue || look == Look.CarWhite || look == Look.ArmyGreen;
            material.SetFloat("_Smoothness", look == Look.Glass ? 0.82f : isPaint ? 0.42f : 0.08f);
            if (look == Look.WindowGlass) MakeTransparent(material, 0.32f);
            if (look == Look.Water) material.SetFloat("_Smoothness", 0.82f);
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

        /// <summary>Marks where the structure manager puts doors when the game starts.</summary>
        private static void AddDoors(System.Collections.Generic.IEnumerable<Doorway> doors)
        {
            var manager = GameObject.Find("Structures").GetComponent<StructureManager>();
            Set(manager, "doorPoints", doors.Select(door =>
            {
                Transform point = new GameObject("Door Point").transform;
                point.SetParent(manager.transform, false);
                point.SetPositionAndRotation(new Vector3(door.X, TownView.Layout.GroundAt(door.X, door.Z), door.Z),
                    Quaternion.Euler(0f, door.IsAlongX ? 0f : 90f, 0f));
                return (UnityEngine.Object)point;
            }).ToArray());
        }
    }
}
