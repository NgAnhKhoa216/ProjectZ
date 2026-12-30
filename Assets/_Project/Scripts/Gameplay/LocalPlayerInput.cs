using System;
using System.Collections.Generic;
using ProjectZ.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectZ.Gameplay
{
    /// <summary>What is open next to the game. Only one at a time.</summary>
    public enum GamePanel
    {
        None,
        Crafting,
        Bag,
        Map,
        Health,
        Storage,
        Book
    }

    /// <summary>Turns keyboard and mouse into a <see cref="PlayerIntent"/> for the local player.</summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        /// <summary>Slots that a number key uses.</summary>
        public const int NumberKeys = 8;

        /// <summary>The story of how somebody came here, and then the part in which they get up.</summary>
        public const float ArrivalSeconds = 18f, WakeSeconds = 4.5f;

        private const float TapSeconds = 0.35f;
        private const float ZoomPerSecond = 0.6f;
        private const float SecondsBetweenGuards = 2f;

        [SerializeField] private Camera viewCamera;
        [SerializeField] private GameSession session;

        private readonly List<InputAction> actions = new List<InputAction>();
        private readonly InputAction[] numbers = new InputAction[NumberKeys];
        private PlayerCharacter character;
        private InputAction move;
        private InputAction point;
        private InputAction fire;
        private InputAction reload;
        private InputAction aim;
        private InputAction zoomIn;
        private InputAction zoomOut;
        private InputAction restart;
        private InputAction menu;
        private InputAction bag;
        private InputAction map;
        private InputAction health;
        private InputAction book;
        private bool hasArrived;
        private bool wasPaused;
        private int? requestedUse;
        private int? requestedDiscard;
        private BodyPart? requestedPart;
        private int? requestedStore;
        private int? requestedTake;
        private bool wasBoxOpen;
        private float lastSearch;
        private int[] countsBefore = Array.Empty<int>();
        private InputAction sprint;
        private InputAction interact;
        private InputAction openCrafting;
        private InputAction discard;
        private InputAction crouch;
        private InputAction jump;
        private bool isCrouching;
        private bool isWalking;
        private float walkPressedAt;
        private InputAction walk;
        private bool isLightOn;
        private float untilGuard;
        private InputAction nextWeapon;
        private InputAction scrollWeapon;

        private bool requestedCraft;
        private InputAction nextRecipe;
        private InputAction craft;
        private InputAction build;

        /// <summary>The panel has its own keys. Number keys always mean inventory slots.</summary>
        public bool IsCraftingOpen => Panel == GamePanel.Crafting;

        public GamePanel Panel { get; private set; }

        /// <summary>Whether a slot of the bag got something in the last search.</summary>
        public bool IsNew(int slot) => slot < character.Inventory.Slots.Count && character.Inventory.Slots[slot].Count > (slot < countsBefore.Length ? countsBefore[slot] : 0);

        public int SelectedRecipe { get; private set; }

        /// <summary>Seconds until a new player can move.</summary>
        public float ArrivalLeft { get; private set; }

        public BuildMode BuildMode { get; private set; }

        /// <summary>From the middle of the screen, with 1 at the upper edge.</summary>
        public Vector2 PointerFromMiddle =>
            (point.ReadValue<Vector2>() - new Vector2(Screen.width, Screen.height) / 2f) / (Screen.height / 2f);

        /// <summary>Set on a guest's computer, where the host simulates the character. Null does it here.</summary>
        public Action<PlayerIntent, float> IntentHandler { get; set; }

        private void Awake()
        {
            character = GetComponent<PlayerCharacter>();
            // OnGUI only draws the crosshair, and layout would cost time and memory in every frame.
            useGUILayout = false;
            BuildMode = new BuildMode(character);
            move = Add("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            point = Add("Point", InputActionType.Value, "<Mouse>/position");
            fire = Add("Fire", InputActionType.Button, "<Mouse>/leftButton");
            reload = Add("Reload", InputActionType.Button, "<Keyboard>/r");
            aim = Add("Aim", InputActionType.Button, "<Mouse>/rightButton");
            zoomIn = Add("Zoom In", InputActionType.Button, "<Keyboard>/equals");
            zoomOut = Add("Zoom Out", InputActionType.Button, "<Keyboard>/minus");

            // Not R: a reload tapped at the moment of death would skip the death screen.
            restart = Add("Restart", InputActionType.Button, "<Keyboard>/enter");
            menu = Add("Menu", InputActionType.Button, "<Keyboard>/escape");
            bag = Add("Bag", InputActionType.Button, "<Keyboard>/i");
            map = Add("Map", InputActionType.Button, "<Keyboard>/m");
            health = Add("Health", InputActionType.Button, "<Keyboard>/h");
            book = Add("Book", InputActionType.Button, "<Keyboard>/j");
            sprint = Add("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            interact = Add("Interact", InputActionType.Button, "<Keyboard>/e");
            openCrafting = Add("Crafting", InputActionType.Button, "<Keyboard>/t");
            // Not Ctrl: Ctrl+number switches editor windows in Play mode.
            discard = Add("Discard", InputActionType.Button, "<Keyboard>/x");
            crouch = Add("Crouch", InputActionType.Button, "<Keyboard>/c");
            walk = Add("Walk", InputActionType.Button, "<Keyboard>/leftCtrl");
            jump = Add("Jump", InputActionType.Button, "<Keyboard>/space");
            nextRecipe = Add("Next Recipe", InputActionType.Button, "<Keyboard>/tab");
            build = Add("Build", InputActionType.Button, "<Keyboard>/b");
            craft = Add("Craft", InputActionType.Button, "<Keyboard>/f");
            nextWeapon = Add("Next Weapon", InputActionType.Button, "<Keyboard>/q");
            scrollWeapon = Add("Scroll Weapon", InputActionType.Value, "<Mouse>/scroll/y");
            for (int i = 0; i < numbers.Length; i++)
            {
                numbers[i] = Add($"Number {i + 1}", InputActionType.Button, $"<Keyboard>/{i + 1}");
            }
        }

        private InputAction Add(string name, InputActionType type, string binding = null)
        {
            var action = new InputAction(name, type, binding);
            actions.Add(action);
            return action;
        }

        private void OnEnable()
        {
            foreach (InputAction action in actions) action.Enable();
            Crosshair.Show();
        }

        private void OnDisable()
        {
            foreach (InputAction action in actions) action.Disable();
            Crosshair.Hide();
            TypingToolGuard.Disable();
        }

        // Other programs get their typing tool back at once.
        private void OnApplicationFocus(bool hasFocus)
        {
            untilGuard = 0f;
            if (!hasFocus) TypingToolGuard.Disable();
            // Some desktops show the pointer again, and let the mouse go, after switching windows.
            else if (enabled && !session.IsPaused) Crosshair.Show();
        }

        private void OnGUI()
        {
            if (session.IsPaused) return;
            // In front of the HUD.
            GUI.depth = -1;
            Crosshair.Draw(point.ReadValue<Vector2>());
        }

        private void OnDestroy()
        {
            foreach (InputAction action in actions) action.Dispose();
        }

        private void Update()
        {
            untilGuard -= Time.unscaledDeltaTime;
            if (untilGuard <= 0f && Application.isFocused)
            {
                untilGuard = SecondsBetweenGuards;
                TypingToolGuard.Enable();
            }

            bool isInCar = character.Car != null;
            if ((character.Health.IsDead || character.IsDown || isInCar) && BuildMode.IsOpen) BuildMode.Close();
            if (session.IsOver)
            {
                if (session.IsPaused) session.SetPaused(false);
                FollowPause();
                if (restart.WasPressedThisFrame()) session.Restart();
                else if (menu.WasPressedThisFrame()) session.ReturnToMenu();
                return;
            }

            if (IsArriving()) return;
            if (menu.WasPressedThisFrame())
            {
                bool isAnythingOpen = Panel != GamePanel.None || BuildMode.IsOpen;
                if (isAnythingOpen && !session.IsPaused)
                {
                    Panel = GamePanel.None;
                    if (BuildMode.IsOpen) BuildMode.Close();
                }
                else
                {
                    session.SetPaused(!session.IsPaused);
                }
            }

            FollowPause();
            if (session.IsPaused)
            {
                // In co-op the character stays in the game, so it has to be told to stand still.
                if (!session.IsSolo) StandStill();
                return;
            }

            float zoom = (zoomOut.IsPressed() ? 1f : 0f) - (zoomIn.IsPressed() ? 1f : 0f);
            if (zoom != 0f) GameSettings.SetView(GameSettings.View + zoom * ZoomPerSecond * Time.unscaledDeltaTime);
            if (openCrafting.WasPressedThisFrame()) Toggle(GamePanel.Crafting);
            if (bag.WasPressedThisFrame()) Toggle(GamePanel.Bag);
            if (map.WasPressedThisFrame()) Toggle(GamePanel.Map);
            if (health.WasPressedThisFrame()) Toggle(GamePanel.Health);
            if (book.WasPressedThisFrame()) Toggle(GamePanel.Book);

            // The host opens and closes the box, and this follows.
            bool isBoxOpen = character.OpenBox != null;
            if (isBoxOpen && !wasBoxOpen) Panel = GamePanel.Storage;
            else if (!isBoxOpen && Panel == GamePanel.Storage) Panel = GamePanel.None;
            wasBoxOpen = isBoxOpen;
            FollowSearch();

            // Building shares its place and some keys with the panels.
            if (build.WasPressedThisFrame() && !character.IsDown && !isInCar) BuildMode.Toggle();
            if (build.WasPressedThisFrame() && BuildMode.IsOpen) Panel = GamePanel.None;
            else if (Panel != GamePanel.None && BuildMode.IsOpen) BuildMode.Close();
            BuildOrder? order = BuildMode.IsOpen ? ReadBuildOrder() : null;

            // The same key crafts and takes down while one of the panels is open.
            bool hasPanel = IsCraftingOpen || BuildMode.IsOpen;
            if (craft.WasPressedThisFrame() && !hasPanel) isLightOn = !isLightOn;

            if (crouch.WasPressedThisFrame()) isCrouching = !isCrouching;
            if (jump.WasPressedThisFrame()) isCrouching = false;
            // A tap switches it, and holding works as well.
            if (walk.WasPressedThisFrame())
            {
                isWalking = !isWalking;
                walkPressedAt = Time.unscaledTime;
            }
            else if (walk.WasReleasedThisFrame() && Time.unscaledTime - walkPressedAt > TapSeconds)
            {
                isWalking = false;
            }

            if (sprint.IsPressed()) isCrouching = isWalking = false;

            // Scrolling up goes up in the list.
            if (IsCraftingOpen) SelectRecipe(nextRecipe.WasPressedThisFrame() ? 1 : -ReadScroll());

            int? number = ReadNumber();
            bool discarding = discard.IsPressed();
            int? used = discarding ? requestedUse : number ?? requestedUse;
            int? discarded = discarding ? number ?? requestedDiscard : requestedDiscard;
            BodyPart? treated = requestedPart;
            requestedUse = requestedDiscard = null;
            requestedPart = null;
            int? stored = requestedStore, taken = requestedTake;
            requestedStore = requestedTake = null;
            bool crafted = requestedCraft;
            requestedCraft = false;

            // There the mouse is for the panel.
            bool isMouseFree = !BuildMode.IsOpen && Panel == GamePanel.None;

            Vector2 stick = move.ReadValue<Vector2>();
            Quaternion cameraYaw = Quaternion.Euler(0f, viewCamera.transform.eulerAngles.y, 0f);
            Vector3 worldMove = cameraYaw * new Vector3(stick.x, 0f, stick.y);

            var intent = new PlayerIntent
            {
                // A car has its own forward.
                Move = isInCar ? new Vector3(stick.x, 0f, stick.y) : worldMove,
                AimPoint = ReadAimPoint(),
                Sprint = sprint.IsPressed(),
                // Held down in a car, it is the handbrake.
                Crouch = isInCar ? jump.IsPressed() : isCrouching,
                Walk = isWalking,
                Light = isLightOn,
                Aim = aim.IsPressed() && isMouseFree,
                Jump = jump.WasPressedThisFrame(),
                Fire = fire.IsPressed() && isMouseFree,
                Reload = reload.WasPressedThisFrame() && !BuildMode.IsOpen,
                Interact = interact.WasPressedThisFrame(),
                UseSlot = used,
                TreatPart = treated,
                StoreSlot = stored,
                TakeSlot = taken,
                CloseBox = isBoxOpen && Panel != GamePanel.Storage,
                DiscardSlot = discarded,
                Craft = IsCraftingOpen && (craft.WasPressedThisFrame() || crafted) ? SelectedRecipe : (int?)null,
                Build = order,
                SwitchWeapon = isMouseFree ? ReadSwitchWeapon() : 0
            };
            Send(intent);
        }

        /// <summary>At the start of a new game the character lies there, and only the story can be skipped.</summary>
        private bool IsArriving()
        {
            if (!hasArrived && session.Arrival != 0)
            {
                hasArrived = true;
                ArrivalLeft = ArrivalSeconds;
            }

            if (ArrivalLeft <= 0f) return false;
            ArrivalLeft = Mathf.Max(0f, ArrivalLeft - Time.deltaTime);
            bool isSkipped = jump.WasPressedThisFrame() || interact.WasPressedThisFrame() || menu.WasPressedThisFrame() || fire.WasPressedThisFrame();
            if (isSkipped) ArrivalLeft = Mathf.Min(ArrivalLeft, WakeSeconds);
            character.Waking = Mathf.Clamp01(ArrivalLeft / WakeSeconds);
            StandStill();
            return true;
        }

        /// <summary>After a search the bag opens, to throw away what is not worth its place.</summary>
        private void FollowSearch()
        {
            // The end itself is never seen: the progress goes back to 0 at once. On a guest's computer it comes in steps.
            const float nearlyDone = 0.8f;
            bool isSearching = character.SearchProgress > 0f && !character.IsTreating;
            if (isSearching && lastSearch <= 0f) Remember();
            else if (Panel == GamePanel.None && !isSearching && lastSearch >= nearlyDone && !(character.ReachableLoot is PlayerCharacter)) Panel = GamePanel.Bag;
            lastSearch = isSearching ? character.SearchProgress : 0f;
            // Later it is not new any more.
            if (!isSearching && Panel != GamePanel.Bag) Remember();

            void Remember()
            {
                IReadOnlyList<ItemStack<ItemConfig>> slots = character.Inventory.Slots;
                if (countsBefore.Length != slots.Count) countsBefore = new int[slots.Count];
                for (int i = 0; i < slots.Count; i++) countsBefore[i] = slots[i].Count;
            }
        }

        /// <summary>Moves in the list, over bags that are too small or still too large.</summary>
        private void SelectRecipe(int step)
        {
            int count = character.Recipes.Count;
            if (count == 0) return;
            if (step != 0) SelectedRecipe = (SelectedRecipe + step + count) % count;
            // Also without a step, because the chosen bag may just have been crafted.
            int direction = step < 0 ? -1 : 1;
            for (int i = 0; i < count && !character.CanLearn(SelectedRecipe); i++)
            {
                SelectedRecipe = (SelectedRecipe + direction + count) % count;
            }
        }

        /// <summary>Uses a slot in the next frame, as its number key would.</summary>
        public void RequestUse(int slot) => requestedUse = slot;

        /// <summary>Moves a slot of the bag into the open storage box in the next frame.</summary>
        public void RequestStore(int slot) => requestedStore = slot;

        /// <summary>Moves a slot of the open storage box into the bag in the next frame.</summary>
        public void RequestTake(int slot) => requestedTake = slot;

        /// <summary>Uses a slot on a part of the body in the next frame.</summary>
        public void RequestTreat(int slot, BodyPart part)
        {
            requestedUse = slot;
            requestedPart = part;
        }

        /// <summary>Throws the content of a slot away in the next frame.</summary>
        public void RequestDiscard(int slot) => requestedDiscard = slot;

        /// <summary>Goes straight to another panel, as its key would.</summary>
        public void Open(GamePanel panel) => Panel = panel;

        public void ChooseRecipe(int index) => SelectedRecipe = index;

        /// <summary>Crafts the chosen recipe in the next frame.</summary>
        public void RequestCraft() => requestedCraft = true;

        private void Toggle(GamePanel panel) => Panel = Panel == panel ? GamePanel.None : panel;

        private void Send(in PlayerIntent intent)
        {
            if (IntentHandler != null) IntentHandler(intent, Time.deltaTime);
            else character.Simulate(intent, Time.deltaTime);
        }

        private void StandStill() => Send(new PlayerIntent
        {
            AimPoint = character.ShotOrigin + character.transform.forward,
            Crouch = isCrouching,
            Light = isLightOn
        });

        /// <summary>The pause menu needs the normal pointer.</summary>
        private void FollowPause()
        {
            if (wasPaused == session.IsPaused) return;
            wasPaused = session.IsPaused;
            if (wasPaused) Crosshair.Hide();
            else Crosshair.Show();
        }

        private BuildOrder? ReadBuildOrder()
        {
            if (nextRecipe.WasPressedThisFrame()) BuildMode.SelectNext();
            if (reload.WasPressedThisFrame()) BuildMode.Turn(1);
            BuildMode.Turn(ReadScroll());

            BuildMode.Aim(ReadCursorAt(0f));
            if (craft.WasPressedThisFrame()) return BuildMode.TakeDown();
            return fire.WasPressedThisFrame() ? BuildMode.Click() : null;
        }

        private int ReadSwitchWeapon()
        {
            return nextWeapon.WasPressedThisFrame() ? 1 : ReadScroll();
        }

        private int ReadScroll()
        {
            float scroll = scrollWeapon.ReadValue<float>();
            return scroll > 0f ? 1 : scroll < 0f ? -1 : 0;
        }

        private int? ReadNumber()
        {
            for (int i = 0; i < numbers.Length; i++)
            {
                if (numbers[i].WasPressedThisFrame()) return i;
            }

            return null;
        }

        /// <summary>
        /// On the plane shots travel in, so what is under the cursor is what gets hit. Shots only leave
        /// that plane for a creature or for ground on another level, for example below a roof.
        /// </summary>
        private Vector3 ReadAimPoint()
        {
            const float otherLevel = 0.5f;
            const float farAway = 100f;
            float feet = character.transform.position.y;
            Ray ray = viewCamera.ScreenPointToRay(point.ReadValue<Vector2>());
            // A crawling one lies below the plane of the shots, and is hard to point at.
            const float crawlerRadius = 0.3f;
            const int characters = 1 << 2;
            if (Physics.SphereCast(ray, crawlerRadius, out RaycastHit low, farAway, characters, QueryTriggerInteraction.Ignore)
                && low.collider.GetComponentInParent<ZombieController>() is ZombieController crawler && crawler.Limbs.IsCrawling)
            {
                return low.collider.bounds.center;
            }

            if (Physics.Raycast(ray, out RaycastHit seen, farAway, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                var creature = seen.collider.GetComponentInParent<ZombieController>();
                if (creature != null && Mathf.Abs(creature.transform.position.y - feet) > otherLevel)
                {
                    return seen.collider.bounds.center;
                }
            }

            float shotHeight = character.ShotOrigin.y - feet;
            Vector3 level = ReadCursorAt(character.ShotOrigin.y);
            // From there on, because a hidden roof can be in the way further up.
            bool isLower = Physics.Raycast(level, ray.direction, out RaycastHit ground, farAway,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && ground.point.y < feet - otherLevel;
            return isLower ? ReadCursorAt(ground.point.y + shotHeight) : level;
        }

        private Vector3 ReadCursorAt(float height)
        {
            Ray ray = viewCamera.ScreenPointToRay(point.ReadValue<Vector2>());
            var plane = new Plane(Vector3.up, Vector3.up * height);
            return plane.Raycast(ray, out float distance)
                ? ray.GetPoint(distance)
                : character.transform.position + character.transform.forward;
        }
    }
}
