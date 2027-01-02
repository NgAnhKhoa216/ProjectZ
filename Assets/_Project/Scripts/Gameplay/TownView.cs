using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using ProjectZ.Core;
using ProjectZ.TownPlan;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// Builds the whole town from its plan when the scene starts, before anything looks for it. The scene
    /// only has to know the materials and the loot, so the map can be large and its file stays small.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class TownView : MonoBehaviour
    {
        /// <summary>Ignore Raycast. Characters, window glass and cars are on it.</summary>
        private const int CharacterLayer = 2;
        private const float BorderHeight = 34f;

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        private static TownLayout layout;

        [Tooltip("One for each Look, in the order of the enum.")]
        [SerializeField] private Material[] materials = new Material[0];

        [Tooltip("One for each Place, in the order of the enum.")]
        [SerializeField] private LootTable[] tables = new LootTable[0];

        [Tooltip("The plan that doors and zombies of this scene were placed for. Rebuild Town sets it.")]
        [SerializeField] private int plan;

        [Tooltip("Roofs and floors hide for this one.")]
        [SerializeField] private Transform viewer;

        [Tooltip("Snow on the ground and on roofs, which comes slowly, and snow on trees.")]
        [SerializeField] private Material softSnow;
        [SerializeField] private Material hardSnow;

        private readonly List<Renderer> soft = new List<Renderer>();
        private readonly List<Renderer> hard = new List<Renderer>();
        private float shownSnow = -1f;
        private bool hasSnow;

        // Shapes that are used many times.
        private readonly Dictionary<string, (Mesh Mesh, Material[] Materials)> shared = new Dictionary<string, (Mesh, Material[])>();
        private readonly Dictionary<string, Mesh> treeSnow = new Dictionary<string, Mesh>();
        private readonly List<Mesh> made = new List<Mesh>();

        private static TownView current;

        /// <summary>Replaces the plain leaves of a door by those of the building it belongs to. One that a player built stays as it is.</summary>
        /// <param name="place">Of the door.</param>
        /// <param name="left">The left hinge, with a leaf.</param>
        /// <param name="right">The right hinge, with a leaf.</param>
        /// <param name="shape">Of the door. One between rooms is narrower.</param>
        /// <returns>What kind it is, or null when it belongs to no building.</returns>
        public static OpeningStyle? DressDoor(Vector3 place, Transform left, Transform right, BoxCollider shape)
        {
            const float near = 0.2f, play = 0.02f;
            if (current == null) return null;
            foreach (Doorway doorway in Layout.AllDoors)
            {
                if (Mathf.Abs(doorway.X - place.x) > near || Mathf.Abs(doorway.Z - place.z) > near) continue;
                bool isSingle = doorway.Style == OpeningStyle.Room;
                float width = (isSingle ? doorway.Width : doorway.Width / 2f) - play, height = shape.size.y;
                int look = (int)(Mathf.Abs(doorway.X) + Mathf.Abs(doorway.Z)) % 5;
                string key = $"Leaf {doorway.Style} {width:0.00} {look}";
                if (!current.shared.TryGetValue(key, out (Mesh Mesh, Material[] Materials) leaf))
                {
                    current.shared.Add(key, leaf = current.Join(OpeningModel.OfLeaf(doorway.Style, width, height, look), Vector3.zero));
                }

                foreach (Transform hinge in new[] { left, right })
                {
                    foreach (Renderer old in hinge.GetComponentsInChildren<Renderer>()) old.enabled = false;
                    bool isLeft = hinge == left;
                    hinge.localPosition = new Vector3((isLeft ? -0.5f : 0.5f) * doorway.Width, hinge.localPosition.y, hinge.localPosition.z);
                    if (isSingle && !isLeft) continue;
                    // The right one is the same, seen from behind.
                    Transform part = Child(hinge, "Look", Vector3.zero);
                    part.localRotation = Quaternion.Euler(0f, isLeft ? 0f : 180f, 0f);
                    Put(part, leaf.Mesh, leaf.Materials);
                }

                shape.size = new Vector3(doorway.Width, height, shape.size.z);
                return doorway.Style;
            }

            return null;
        }

        /// <summary>How high the land is at a place. In the small arena it is flat.</summary>
        public static float GroundAt(float x, float z) => current == null ? 0f : Layout.GroundAt(x, z);

        public static bool IsLevelAt(Vector3 place, float radius) =>
            current == null || Layout.IsLevel(place.x - radius, place.x + radius, place.z - radius, place.z + radius);

        /// <summary>How something that stands there leans, so that it follows the hill.</summary>
        /// <param name="place">Its middle.</param>
        /// <param name="yaw">Where it looks, in degrees.</param>
        /// <param name="width">From side to side.</param>
        /// <param name="length">From end to end.</param>
        public static Quaternion LeanAt(Vector3 place, float yaw, float width, float length)
        {
            if (current == null) return Quaternion.identity;
            Quaternion facing = Quaternion.Euler(0f, yaw, 0f);
            Vector3 ahead = facing * Vector3.forward * (length / 2f), aside = facing * Vector3.right * (width / 2f);
            float pitch = Mathf.Atan2(GroundAt(place.x - ahead.x, place.z - ahead.z) - GroundAt(place.x + ahead.x, place.z + ahead.z), length);
            float roll = Mathf.Atan2(GroundAt(place.x + aside.x, place.z + aside.z) - GroundAt(place.x - aside.x, place.z - aside.z), width);
            return Quaternion.Euler(pitch * Mathf.Rad2Deg, 0f, roll * Mathf.Rad2Deg);
        }

        /// <summary>How somebody or something lies there: along the hill, or level on a floor.</summary>
        public static Quaternion LieAt(Vector3 place, float yaw)
        {
            const float above = 0.6f, width = 0.6f, length = 1.8f;
            return Mathf.Abs(place.y - GroundAt(place.x, place.z)) > above ? Quaternion.identity : LeanAt(place, yaw, width, length);
        }

        /// <summary>The plan, which is the same on every computer.</summary>
        public static TownLayout Layout => layout ??= new TownLayout();

        /// <summary>Whether the town is the open scene, and not the small arena.</summary>
        public static bool IsOpen => ArenaNavMesh.World != null && ArenaNavMesh.World.GetComponent<TownView>() != null;

        private void Awake()
        {
            current = this;
            var watch = Stopwatch.StartNew();
            // A scene from before an update has neither the new tables nor the snow. The town still stands without them.
            hasSnow = softSnow != null && hardSnow != null;
            bool isComplete = hasSnow && System.Enum.GetValues(typeof(Place)).Cast<Place>().All(place => TableOf(place) != null);
            if (!isComplete) Debug.LogError("The Town scene is older than the game, so some loot or the snow is missing. Run Project Z > Set Up Prototype.", this);
            if (plan != SaveData.CurrentTownPlan) Debug.LogError("The Town scene was made for older buildings, so its doors and zombies are in the wrong places. Run Project Z > Rebuild Town.", this);
            // Its own copy, because its colour changes.
            if (hasSnow) softSnow = new Material(softSnow);
            Build();
            Debug.Log($"The town was built in {watch.ElapsedMilliseconds} ms.");
        }

        // They belong to no file, so nothing else would free them.
        private void OnDestroy()
        {
            foreach (Mesh mesh in made) Destroy(mesh);
            if (hasSnow) Destroy(softSnow);
        }

        private LootTable TableOf(Place place) => (int)place < tables.Length ? tables[(int)place] : null;

        /// <summary>Makes the town white.</summary>
        /// <param name="cover">From 0 to 1.</param>
        public void ShowSnow(float cover)
        {
            const float onTrees = 0.3f;
            if (!hasSnow) return;
            if (Mathf.Abs(cover - shownSnow) < 0.004f && cover > 0f == shownSnow > 0f) return;
            // Turned on and off only now and then, because there are many.
            if (cover > 0f != shownSnow > 0f || shownSnow < 0f) foreach (Renderer part in soft) part.enabled = cover > 0f;
            if (cover > onTrees != shownSnow > onTrees || shownSnow < 0f) foreach (Renderer part in hard) part.enabled = cover > onTrees;
            shownSnow = cover;
            Color color = softSnow.GetColor(BaseColor);
            color.a = Mathf.Clamp01(cover * 1.25f) * 0.96f;
            softSnow.SetColor(BaseColor, color);
        }

        private void AddSnow(Transform parent, Mesh mesh, bool isHard)
        {
            if (!hasSnow) return;
            Transform layer = Child(parent, "Snow", Vector3.zero);
            Put(layer, mesh, new[] { isHard ? hardSnow : softSnow });
            var look = layer.GetComponent<MeshRenderer>();
            look.shadowCastingMode = ShadowCastingMode.Off;
            look.enabled = false;
            (isHard ? hard : soft).Add(look);
        }

        private Mesh MeshOf(MeshShape shape) => Join(new TownModel.Model { { Look.Trim, shape } }, Vector3.zero).Item1;

        private void Build()
        {
            Transform town = transform;
            TownModel.Model[] land = Draping.OfGrass(Layout);
            Draping.Lay(TownModel.OfStreets(Layout), Layout, land);
            for (int i = 0; i < Draping.Parts; i++) Draping.Lay(TownModel.OfNature(Layout, i), Layout, land);
            for (int i = 0; i < Draping.Parts; i++)
            {
                CreateGround(town, i);
                if (land[i] == null) continue;
                Show(Child(town, "Land", Vector3.zero), land[i], Vector3.zero);
                AddSnow(town, MeshOf(TownModel.SnowOnGround(land[i])), false);
            }

            Transform[] solids = Layout.Blocks.Select(block => CreateBlock(town, block)).ToArray();
            foreach ((Place holds, int block) in Layout.Searches) MakeSearchable(solids[block], Layout.Blocks[block], holds);
            foreach ((int wall, Block thing) in Layout.WallThings)
            {
                Transform look = Child(solids[wall], thing.Kind.ToString(), new Vector3(thing.X, thing.Bottom, thing.Z) - MiddleOf(Layout.Blocks[wall]));
                ShowShared(look, thing);
                look.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }

            foreach (Flight flight in Layout.Flights.Concat(Layout.InnerFlights)) CreateSlope(town, flight);
            foreach ((Place place, Spot spot) in Layout.Loot) CreateLootBox(town, place, spot);
            foreach (Pane pane in Layout.Panes) CreatePane(town, pane);
            foreach (Climb ladder in Layout.Ladders) CreateLadder(town, ladder);
            // Part of the town, because people walk on them.
            foreach (Block roof in Layout.WalkableRoofs) CreateRoof(town, roof, true);
            foreach (Block[] floor in Layout.Floors) CreateFloor(town, floor);

            Transform roofs = CreateRoot("Roofs");
            foreach (Block roof in Layout.Roofs) CreateRoof(roofs, roof, false);
            foreach (Block porch in Layout.Porches)
            {
                // Hides for whoever stands below it. The posts stop nobody.
                float ground = Layout.GroundAt(porch.X, porch.Z);
                Transform root = Child(roofs, "Porch", Vector3.up * ground);
                TownModel.Model cover = RoofModel.OfPorch(porch);
                Show(root, cover, Vector3.zero);
                AddSnow(root, MeshOf(TownModel.SnowOnTop(cover)), false);
                root.gameObject.AddComponent<BuildingRoof>().Setup(viewer, ground + porch.Height - Headroom.Needed);
                if (porch.WallLook != Look.None) Show(Child(roofs, "Porch Floor", Vector3.up * ground), RoofModel.OfPorchFloor(porch), Vector3.zero);
            }

            Transform wild = CreateRoot("Wild");
            foreach (Block block in Layout.Wild) ShowShared(Child(wild, block.Kind.ToString(), On(block.X, 0f, block.Z)), block);
            CreateBorder(CreateRoot("Border"));
            for (int i = 0; i < Layout.Cars.Count; i++) CreateCar(Layout.Cars[i], i);
        }

        /// <summary>Not below the town, because zombies do not walk there.</summary>
        private Transform CreateRoot(string title)
        {
            var root = new GameObject(title);
            SceneManager.MoveGameObjectToScene(root, gameObject.scene);
            return root.transform;
        }

        private static Transform Child(Transform parent, string title, Vector3 place)
        {
            Transform child = new GameObject(title).transform;
            child.SetParent(parent, false);
            child.localPosition = place;
            return child;
        }

        private static Transform CreateSolid(Transform parent, string title, Vector3 middle, Vector3 size)
        {
            Transform solid = Child(parent, title, middle);
            solid.gameObject.AddComponent<BoxCollider>().size = size;
            return solid;
        }

        /// <summary>From the plan, where every height counts from the ground, to the world.</summary>
        private static Vector3 On(float x, float y, float z) => new Vector3(x, y + Layout.GroundAt(x, z), z);

        /// <summary>What people, cars and shots touch.</summary>
        private void CreateGround(Transform parent, int part)
        {
            MeshShape shape = Draping.Walkable(Layout, part);
            if (shape.Triangles.Count == 0) return;
            var corners = new Vector3[shape.Positions.Count / 3];
            for (int i = 0; i < corners.Length; i++) corners[i] = new Vector3(shape.Positions[i * 3], shape.Positions[i * 3 + 1], shape.Positions[i * 3 + 2]);
            var mesh = new Mesh { vertices = corners };
            mesh.SetTriangles(shape.Triangles, 0);
            mesh.RecalculateBounds();
            made.Add(mesh);
            Child(parent, "Ground", Vector3.zero).gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        }

        private static Vector3 MiddleOf(Block block) => new Vector3(block.X, block.Bottom + block.Height / 2f, block.Z);

        private Transform CreateBlock(Transform parent, Block block)
        {
            Vector3 middle = MiddleOf(block);
            Transform solid = CreateSolid(parent, block.Kind.ToString(), middle + Vector3.up * Layout.GroundAt(block.X, block.Z), new Vector3(block.Width, block.Height, block.Depth));
            // Trees and lamps grow straight up on every hill.
            bool canLean = block.Bottom < 0.1f && block.Height < 2.3f && block.Kind != BlockKind.Tree && block.Kind != BlockKind.Wall;
            if (canLean && !Layout.IsLevel(block.X - block.Width / 2f, block.X + block.Width / 2f, block.Z - block.Depth / 2f, block.Z + block.Depth / 2f))
            {
                Quaternion lean = LeanAt(middle, 0f, block.Width, block.Depth);
                solid.localRotation = lean;
                // Around its foot and not around its middle.
                solid.localPosition += lean * Vector3.up * (block.Height / 2f) - Vector3.up * (block.Height / 2f);
            }

            if (block.Kind == BlockKind.Tree || ThingModel.Knows(block.Kind))
            {
                Transform look = Child(solid, "Look", Vector3.down * block.Height / 2f);
                ShowShared(look, block);
                if (block.Kind != BlockKind.DoubleBed && block.Kind != BlockKind.SingleBed && block.Kind != BlockKind.HospitalBed) return solid;
                // A sleeper lies along the bed itself, from the head to the feet, which look into the room.
                Quaternion turned = look.localRotation;
                solid.localRotation = turned * Quaternion.Euler(0f, 180f, 0f);
                look.localRotation = Quaternion.Euler(0f, 180f, 0f);
                if (block.Turn % 2 == 1) solid.GetComponent<BoxCollider>().size = new Vector3(block.Depth, block.Height, block.Width);
                solid.gameObject.AddComponent<Bed>();
                return solid;
            }

            Show(solid, TownModel.OfBlock(block), middle);
            if (block.Kind == BlockKind.Bed) solid.gameObject.AddComponent<Bed>();
            return solid;
        }

        private void MakeSearchable(Transform solid, Block block, Place holds)
        {
            LootTable table = TableOf(holds);
            if (table == null) return;
            GameObject opened = null;
            if (ThingModel.Knows(block.Kind))
            {
                bool isTurned = block.Turn % 2 == 1;
                float width = isTurned ? block.Depth : block.Width, depth = isTurned ? block.Width : block.Depth;
                string key = $"Opened {block.Kind} {width:0.00} {block.Height:0.0} {depth:0.00}";
                if (!shared.TryGetValue(key, out (Mesh Mesh, Material[] Materials) shape))
                {
                    shared.Add(key, shape = Join(ThingModel.OfOpened(block.Kind, width, depth, block.Height), Vector3.zero));
                }

                if (shape.Materials.Length > 0)
                {
                    Transform look = Child(solid, "Opened", Vector3.down * block.Height / 2f);
                    look.localRotation = Quaternion.Euler(0f, block.Turn * 90f, 0f);
                    Put(look, shape.Mesh, shape.Materials);
                    opened = look.gameObject;
                    opened.SetActive(false);
                }
            }

            solid.gameObject.AddComponent<LootContainer>().Setup(table, null, opened, $"Search the {ThingModel.NameOf(block.Kind)}");
        }

        /// <summary>Trees and furniture share a few shapes, which are turned.</summary>
        private void ShowShared(Transform look, Block block)
        {
            string key;
            System.Func<TownModel.Model> create;
            if (block.Kind == BlockKind.Tree)
            {
                TreeSpecies species = TreeModel.SpeciesAt(block.X, block.Z);
                int tree = TreeModel.VariantAt(block.X, block.Z);
                look.localRotation = Quaternion.Euler(0f, Mathf.Abs((int)(block.X * 37f + block.Z * 91f)) * 47 % 360, 0f);
                key = $"Tree {species} {tree}";
                create = () => TreeModel.Of(species, tree);
            }
            else
            {
                bool isTurned = block.Turn % 2 == 1;
                float width = isTurned ? block.Depth : block.Width, depth = isTurned ? block.Width : block.Depth, height = block.Height;
                int variant = ThingModel.VariantAt(block.X, block.Z);
                BlockKind kind = block.Kind;
                look.localRotation = Quaternion.Euler(0f, block.Turn * 90f, 0f);
                key = $"{kind} {width:0.00} {height:0.0} {depth:0.00} {variant}";
                create = () => ThingModel.Of(kind, width, depth, height, variant);
            }

            if (!shared.TryGetValue(key, out (Mesh Mesh, Material[] Materials) shape)) shared.Add(key, shape = Join(create(), Vector3.zero));
            Put(look, shape.Mesh, shape.Materials);
            if (block.Kind != BlockKind.Tree && !ThingModel.IsOutdoors(block.Kind)) return;
            if (!treeSnow.TryGetValue(key, out Mesh snow)) treeSnow.Add(key, snow = MeshOf(TownModel.SnowOnTop(create())));
            AddSnow(look, snow, true);
        }

        /// <param name="target">Gets the shape.</param>
        /// <param name="model">In positions of the world, or around the target.</param>
        /// <param name="origin">Of the target in those positions.</param>
        private void Show(Transform target, TownModel.Model model, Vector3 origin)
        {
            if (model.Count == 0) return;
            (Mesh mesh, Material[] looks) = Join(model, origin);
            Put(target, mesh, looks);
        }

        private static void Put(Transform target, Mesh mesh, Material[] looks)
        {
            target.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            target.gameObject.AddComponent<MeshRenderer>().sharedMaterials = looks;
        }

        /// <summary>One mesh with a part for each look.</summary>
        private (Mesh, Material[]) Join(TownModel.Model model, Vector3 origin)
        {
            int count = model.Values.Sum(shape => shape.Positions.Count) / 3;
            var corners = new Vector3[count];
            var uvs = new Vector2[count];
            // More corners than 16 bits can count need larger numbers.
            var mesh = new Mesh { indexFormat = count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16, subMeshCount = model.Count };
            var looks = new Material[model.Count];
            int first = 0;
            foreach (MeshShape shape in model.Values)
            {
                for (int i = 0; i < shape.Positions.Count / 3; i++)
                {
                    corners[first + i] = new Vector3(shape.Positions[i * 3], shape.Positions[i * 3 + 1], shape.Positions[i * 3 + 2]) - origin;
                    uvs[first + i] = new Vector2(shape.Uvs[i * 2], shape.Uvs[i * 2 + 1]);
                }

                first += shape.Positions.Count / 3;
            }

            mesh.vertices = corners;
            mesh.uv = uvs;
            first = 0;
            int part = 0;
            foreach (KeyValuePair<Look, MeshShape> shape in model)
            {
                mesh.SetTriangles(shape.Value.Triangles, part, true, first);
                looks[part++] = materials[(int)shape.Key];
                first += shape.Value.Positions.Count / 3;
            }

            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            made.Add(mesh);
            return (mesh, looks);
        }

        /// <summary>An invisible slope over the steps, which walks better than edges do.</summary>
        private static void CreateSlope(Transform parent, Flight flight)
        {
            const float thickness = 0.2f;
            var direction = new Vector3(flight.DirectionX, 0f, flight.DirectionZ);
            Vector3 way = direction * Flight.Length + Vector3.up * TownLayout.RoofTop;
            Quaternion rotation = Quaternion.LookRotation(way);
            Transform slope = CreateSolid(parent, "Slope", On(flight.X, flight.Y, flight.Z) + way / 2f - rotation * Vector3.up * (thickness / 2f),
                new Vector3(Flight.Width, thickness, way.magnitude));
            slope.localRotation = rotation;
        }

        /// <summary>Two places to begin: at its foot, and on the roof. Its look belongs to the streets.</summary>
        private static void CreateLadder(Transform parent, Climb ladder)
        {
            const float reach = 1.8f;
            Vector3 foot = On(ladder.X, 0f, ladder.Z);
            var direction = new Vector3(ladder.DirectionX, 0f, ladder.DirectionZ);
            foreach (bool isTop in new[] { false, true })
            {
                Transform end = Child(parent, "Ladder", foot + direction * (isTop ? 0.45f : -0.3f) + Vector3.up * ((isTop ? ladder.Height : 0f) + reach / 2f));
                end.localRotation = Quaternion.LookRotation(direction);
                var area = end.gameObject.AddComponent<BoxCollider>();
                area.isTrigger = true;
                area.size = new Vector3(0.9f, reach, 0.5f);
                end.gameObject.AddComponent<Ladder>().Setup(foot, direction, ladder.Height, isTop);
            }
        }

        private void CreateLootBox(Transform parent, Place place, Spot spot)
        {
            (float width, float height, float depth) = FurnitureModel.LootSize(place, spot);
            Transform box = CreateSolid(parent, $"{place} Loot", On(spot.X, spot.Y + height / 2f, spot.Z), new Vector3(width, height, depth));
            // Every second shelf is turned, so that they do not look like copies.
            bool isTurned = place == Place.MarketShelf ? (int)spot.Z % 2 == 0 : FurnitureModel.FacesNorth(Layout, spot);
            if (isTurned) box.localRotation = Quaternion.Euler(0f, 180f, 0f);
            Transform closed = ShowBox(false), opened = ShowBox(true);
            opened.gameObject.SetActive(false);
            // Its name stays the one of the place, because the story looks for that.
            LootTable table = TableOf(FurnitureModel.HeldBy(place, spot)) ?? TableOf(place);
            if (table != null) box.gameObject.AddComponent<LootContainer>().Setup(table, closed.gameObject, opened.gameObject);

            Transform ShowBox(bool isOpen)
            {
                string key = $"{place} {width:0.0} {height:0.0} {isOpen}";
                if (!shared.TryGetValue(key, out (Mesh Mesh, Material[] Materials) shape))
                {
                    shared.Add(key, shape = Join(FurnitureModel.OfLoot(place, width, height, depth, isOpen), Vector3.zero));
                }

                Transform look = Child(box, isOpen ? "Opened" : "Closed", Vector3.zero);
                Put(look, shape.Mesh, shape.Materials);
                return look;
            }
        }

        private void CreatePane(Transform parent, Pane pane)
        {
            Transform window = Child(parent, "Window", On(pane.X, pane.Y, pane.Z));
            window.localRotation = Quaternion.Euler(0f, pane.IsAlongX ? 0f : 90f, 0f);
            var reach = window.gameObject.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.size = new Vector3(pane.Width, TownLayout.PaneHeight, 0.3f);

            Transform intact = CreateSolid(window, "Glass", Vector3.zero, new Vector3(pane.Width, TownLayout.PaneHeight, 0.06f));
            // Shots look at this layer, and the eyes of zombies do not.
            intact.gameObject.layer = CharacterLayer;
            Show(intact, OpeningModel.OfPane(pane.Style, pane.Width), Vector3.zero);
            Transform broken = Child(window, "Shards", Vector3.zero);
            Show(broken, TownModel.OfBrokenPane(pane.Width, (int)(pane.X * 7f + pane.Z * 3f + pane.Y)), Vector3.zero);
            foreach (Renderer part in window.GetComponentsInChildren<Renderer>()) part.shadowCastingMode = ShadowCastingMode.Off;
            broken.gameObject.SetActive(false);
            window.gameObject.AddComponent<WindowPane>().Setup(intact.gameObject, broken.gameObject);
        }

        private void CreateRoof(Transform parent, Block roof, bool isSolid)
        {
            float ground = Layout.GroundAt(roof.X, roof.Z);
            Transform root = Child(parent, "Roof", Vector3.up * ground);
            TownModel.Model model = TownModel.OfRoof(roof);
            Show(root, model, Vector3.zero);
            // Before the roof looks for its parts, so that it hides with them.
            AddSnow(root, MeshOf(TownModel.SnowOnTop(model)), false);
            // One without stairs is not solid, so that nothing below it, such as a crate, gets a low ceiling.
            if (isSolid)
            {
                CreateSolid(root, "Surface", new Vector3(roof.X, roof.Height + TownLayout.RoofThickness / 2f, roof.Z),
                    new Vector3(roof.Width, TownLayout.RoofThickness, roof.Depth));
            }

            root.gameObject.AddComponent<BuildingRoof>().Setup(viewer, isSolid ? float.PositiveInfinity : ground + roof.Height - Headroom.Needed);
        }

        private void CreateFloor(Transform parent, Block[] pieces)
        {
            Transform root = Child(parent, "Floor", Vector3.up * Layout.GroundAt(pieces[0].X, pieces[0].Z));
            Show(root, TownModel.OfFloor(pieces, Layout.Details), Vector3.zero);
            foreach (Block piece in pieces) CreateSolid(root, "Piece", MiddleOf(piece), new Vector3(piece.Width, piece.Height, piece.Depth));
            root.gameObject.AddComponent<BuildingRoof>().Setup(viewer);
        }

        /// <summary>Invisible walls along the water and the rocks.</summary>
        private static void CreateBorder(Transform border)
        {
            const float thickness = 1f;
            foreach (Shore shore in TownLand.Shores)
            {
                var from = new Vector3(shore.FromX, 0f, shore.FromZ);
                var to = new Vector3(shore.ToX, 0f, shore.ToZ);
                var outward = new Vector3(shore.OutX, 0f, shore.OutZ);
                Vector3 along = to - from;
                CreateSolid(border, "Edge", (from + to) / 2f + outward * thickness / 2f + Vector3.up * BorderHeight / 2f,
                    new Vector3(Mathf.Abs(along.x) + Mathf.Abs(outward.x) * thickness, BorderHeight, Mathf.Abs(along.z) + Mathf.Abs(outward.z) * thickness));
            }
        }

        /// <summary>One that can be driven. It is not a part of the town, because it does not stay where it is.</summary>
        private void CreateCar(ParkedCar car, int number)
        {
            VehicleSpec spec = VehicleSpec.Of(car.Kind);
            float width = spec.Width, height = spec.Height, length = spec.Length;
            Transform root = CreateRoot("Car");
            // Its scripts start once it is complete.
            root.gameObject.SetActive(false);
            root.SetPositionAndRotation(On(car.X, 0f, car.Z), Quaternion.Euler(0f, car.Yaw, 0f));
            var reach = root.gameObject.AddComponent<BoxCollider>();
            reach.isTrigger = true;
            reach.center = Vector3.up * height / 2f;
            reach.size = new Vector3(width + 0.5f, height, length + 0.5f);
            root.gameObject.AddComponent<Rigidbody>().isKinematic = true;

            Transform body = Child(root, "Body", Vector3.zero);
            body.gameObject.layer = CharacterLayer;
            var solid = body.gameObject.AddComponent<BoxCollider>();
            solid.center = Vector3.up * (height / 2f + 0.05f);
            solid.size = new Vector3(width, height - 0.1f, length);
            // One object for each look, because broken windows get another colour.
            foreach (KeyValuePair<Look, MeshShape> part in VehicleModel.Of(car.Kind, car.Paint))
            {
                Show(Child(body, $"Car {part.Key}", Vector3.zero), new TownModel.Model { { part.Key, part.Value } }, Vector3.zero);
            }

            // Zombies walk around it while it stands.
            var hole = root.gameObject.AddComponent<NavMeshObstacle>();
            hole.shape = NavMeshObstacleShape.Box;
            hole.center = Vector3.up * height / 2f;
            hole.size = new Vector3(width, height, length);
            hole.carving = true;
            hole.carveOnlyStationary = true;

            var light = Child(root, "Headlight", new Vector3(0f, spec.IsOpen ? 0.9f : height * 0.42f, length / 2f + 0.15f)).gameObject.AddComponent<Light>();
            light.type = LightType.Spot;
            light.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            light.spotAngle = 78f;
            light.range = 30f;
            light.intensity = 130f;
            light.color = new Color(1f, 0.93f, 0.8f);
            light.shadows = LightShadows.Soft;

            root.gameObject.AddComponent<Vehicle>().Setup(number, car.Kind, car.Fuel, car.Health, light);
            root.gameObject.SetActive(true);
        }
    }
}
