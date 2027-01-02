using System;
using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.TownPlan;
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
        Book
    }

    /// <summary>Turns keyboard and mouse into a <see cref="PlayerIntent"/> for the local player.</summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        /// <summary>Slots that a number key uses.</summary>
        public const int NumberKeys = 8;

        /// <summary>The scene in which somebody gets up, after the film of how they came here.</summary>
        public const float SceneSeconds = ArrivalScene.Seconds;

        /// <summary>Of the films, in the order of ArrivalKind.</summary>
        private static readonly float[] FilmSeconds = { 27f, 27f, 34f };
        private ArrivalKind arrival;

        /// <summary>Of the film and the scene together.</summary>
        public float ArrivalSeconds => FilmSeconds[(int)arrival] + SceneSeconds;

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
        private InputAction skipLesson;
        private InputAction block;
        private InputAction menu;
        private InputAction bag;
        private InputAction map;
        private InputAction health;
        private InputAction book;
        private InputAction throwItem;
        private ItemConfig chosenThrow;
        private bool hasArrived;
        private bool wasPaused;
        private int? requestedUse;
        private int? requestedDiscard;
        private Skill? requestedSkill;
        private BodyPart? requestedPart;
        private int? requestedStore;
        private int? requestedTake;
        private (int From, int To)? requestedMove;
        private readonly RaycastHit[] pointedAt = new RaycastHit[16];
        private bool wasBoxOpen;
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

        /// <summary>What the open box is, such as "fridge". Empty while none is open.</summary>
        public string BoxName { get; private set; } = "";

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
            skipLesson = Add("Skip Lesson", InputActionType.Button, "<Keyboard>/k");
            restart = Add("Restart", InputActionType.Button, "<Keyboard>/enter");
            menu = Add("Menu", InputActionType.Button, "<Keyboard>/escape");
            bag = Add("Bag", InputActionType.Button, "<Keyboard>/i");
            map = Add("Map", InputActionType.Button, "<Keyboard>/m");
            health = Add("Health", InputActionType.Button, "<Keyboard>/h");
            throwItem = Add("Throw", InputActionType.Button, "<Keyboard>/v");
            book = Add("Book", InputActionType.Button, "<Keyboard>/g");
            book.AddBinding("<Keyboard>/j");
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
            block = Add("Block", InputActionType.Button, "<Keyboard>/z");
            block.AddBinding("<Mouse>/middleButton");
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
            if (isBoxOpen && !wasBoxOpen)
            {
                Panel = GamePanel.Bag;
                BoxName = NameOf(character.ReachableLoot);
            }
            else if (!isBoxOpen && wasBoxOpen && Panel == GamePanel.Bag)
            {
                Panel = GamePanel.None;
            }

            wasBoxOpen = isBoxOpen;

            // Building shares its place and some keys with the panels.
            if (build.WasPressedThisFrame() && !character.IsDown && !isInCar) BuildMode.Toggle();
            if (build.WasPressedThisFrame() && BuildMode.IsOpen) Panel = GamePanel.None;
            else if (Panel != GamePanel.None && BuildMode.IsOpen) BuildMode.Close();
            BuildOrder? order = BuildMode.IsOpen ? ReadBuildOrder() : null;

            // The same key crafts and takes down while one of the panels is open.
            bool hasPanel = IsCraftingOpen || BuildMode.IsOpen || isBoxOpen && Panel == GamePanel.Bag;
            if (craft.WasPressedThisFrame() && isBoxOpen && Panel == GamePanel.Bag) RequestTake(PlayerIntent.TakeAll);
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
            used ??= ReadThrow();
            int? discarded = discarding ? number ?? requestedDiscard : requestedDiscard;
            BodyPart? treated = requestedPart;
            requestedUse = requestedDiscard = null;
            requestedPart = null;
            int? stored = requestedStore, taken = requestedTake;
            requestedStore = requestedTake = null;
            (int From, int To)? moved = requestedMove;
            requestedMove = null;
            Skill? raised = requestedSkill;
            requestedSkill = null;
            bool crafted = requestedCraft;
            requestedCraft = false;

            // There the mouse is for the panel.
            bool isMouseFree = !BuildMode.IsOpen && Panel == GamePanel.None && !IsOverButton;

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
                Block = block.IsPressed() && isMouseFree && !isInCar,
                Jump = jump.WasPressedThisFrame(),
                Fire = fire.IsPressed() && isMouseFree,
                Reload = reload.WasPressedThisFrame() && !BuildMode.IsOpen,
                Interact = interact.WasPressedThisFrame(),
                UseSlot = used,
                TreatPart = treated,
                StoreSlot = stored,
                TakeSlot = taken,
                // The other tabs only cover it.
                CloseBox = isBoxOpen && Panel == GamePanel.None,
                MoveFrom = moved?.From,
                MoveTo = moved?.To,
                DiscardSlot = discarded,
                Craft = IsCraftingOpen && (craft.WasPressedThisFrame() || crafted) ? SelectedRecipe : (int?)null,
                Build = order,
                RaiseSkill = raised,
                SwitchWeapon = isMouseFree ? ReadSwitchWeapon() : 0
            };
            Send(intent);
        }

        /// <summary>Whether the key that skips the tutorial is down.</summary>
        public bool IsSkipping => skipLesson.IsPressed();

        /// <summary>The mouse is on a button that is shown during the game, so it does not strike.</summary>
        public bool IsOverButton { get; set; }

        /// <summary>The story begins in this frame, or the host has not said yet whether there is one.</summary>
        public bool IsArrivalDue => session.IsWaitingForHost || !hasArrived && session.Arrival != 0;

        /// <summary>At the start of a new game the character lies there, and only the story can be skipped.</summary>
        private bool IsArriving()
        {
            if (!hasArrived && session.Arrival != 0)
            {
                hasArrived = true;
                arrival = (ArrivalKind)Mathf.Clamp(session.Arrival - 1, 0, FilmSeconds.Length - 1);
                ArrivalLeft = ArrivalSeconds;
                session.Scenario = new Scenario(arrival);
                if (ArrivalStage.Current != null) ArrivalStage.Current.Prepare(arrival);
            }

            if (session.IsWaitingForHost)
            {
                if (menu.WasPressedThisFrame()) session.ReturnToMenu();
                StandStill();
                return true;
            }

            if (ArrivalLeft <= 0f) return false;
            ArrivalLeft = Mathf.Max(0f, ArrivalLeft - Time.deltaTime);
            bool isSkipped = jump.WasPressedThisFrame() || interact.WasPressedThisFrame() || menu.WasPressedThisFrame() || fire.WasPressedThisFrame();
            // Only the film. The scene also tells how the player is.
            if (isSkipped) ArrivalLeft = Mathf.Min(ArrivalLeft, SceneSeconds);
            if (ArrivalStage.Current != null)
            {
                // Also below the film, so that the view is there already.
                if (ArrivalLeft <= 0f) ArrivalStage.Current.End();
                else if (ArrivalLeft <= SceneSeconds) ArrivalStage.Current.Show(arrival, SceneSeconds - ArrivalLeft);
            }

            StandStill(ArrivalStage.Current != null ? ArrivalStage.Current.Way : character.transform.forward);
            return true;
        }

        private static string NameOf(IInteractable box)
        {
            string verb = box?.Verb ?? "";
            foreach (string start in new[] { "Search the ", "Open the " }) if (verb.StartsWith(start)) return verb.Substring(start.Length);
            return box is Carcass ? "carcass" : "box";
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

        /// <summary>
        /// Uses a slot of the bag or of the open box, as an ItemPlace, in the next frame, as its number key would. Something that is thrown only becomes the
        /// next one, because the pointer is on the bag and not on a zombie.
        /// </summary>
        public void RequestUse(int slot)
        {
            ItemConfig item = slot >= 0 && slot < character.Inventory.Slots.Count ? character.Inventory.Slots[slot].Item : null;
            if (item == null || item.Throws == ThrowKind.None)
            {
                requestedUse = slot;
                return;
            }

            chosenThrow = item;
            Panel = GamePanel.None;
        }

        /// <summary>What the throw key throws, or null: the chosen one, or else the first in the bag.</summary>
        public ItemConfig NextThrow => FindThrow() is int slot ? character.Inventory.Slots[slot].Item : null;

        private int? FindThrow()
        {
            int? first = null;
            for (int i = 0; i < character.Inventory.Slots.Count; i++)
            {
                ItemConfig item = character.Inventory.Slots[i].Item;
                if (item == null || item.Throws == ThrowKind.None) continue;
                if (item == chosenThrow) return i;
                first ??= i;
            }

            return first;
        }

        /// <summary>Shows where it would land while the key is held, and throws when it is let go.</summary>
        private int? ReadThrow()
        {
            if (Panel != GamePanel.None || BuildMode.IsOpen || !character.CanThrow || !(FindThrow() is int slot)) return null;
            if (throwItem.WasReleasedThisFrame()) return slot;
            if (!throwItem.IsPressed()) return null;
            if (Hazards.Current != null) Hazards.Current.ShowAim(character, character.Inventory.Slots[slot].Item, ReadAimPoint());
            return null;
        }

        /// <summary>Moves a slot of the bag into the open storage box in the next frame.</summary>
        public void RequestStore(int slot) => requestedStore = slot;

        /// <summary>Moves a slot of the open storage box into the bag in the next frame.</summary>
        public void RequestTake(int slot) => requestedTake = slot;

        /// <summary>Drags something from one ItemPlace to another in the next frame.</summary>
        public void RequestMove(int from, int to) => requestedMove = (from, to);

        /// <summary>Uses a slot on a part of the body in the next frame.</summary>
        public void RequestTreat(int slot, BodyPart part)
        {
            requestedUse = slot;
            requestedPart = part;
        }

        /// <summary>Throws the content of a slot away in the next frame.</summary>
        public void RequestDiscard(int slot) => requestedDiscard = slot;

        /// <summary>Uses a point on a skill in the next frame.</summary>
        public void RequestSkill(Skill skill) => requestedSkill = skill;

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

        private void StandStill() => StandStill(character.transform.forward);

        private void StandStill(Vector3 look) => Send(new PlayerIntent
        {
            AimPoint = character.ShotOrigin + look * 2f,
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

            Vector3 ground = ReadCursorAt(character.transform.position.y);
            for (int i = 0; i < 3; i++) ground = ReadCursorAt(TownView.GroundAt(ground.x, ground.z));
            BuildMode.Aim(ground);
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
            // All of them, because the first one is often the player, above all while lying down next to it.
            int count = Physics.SphereCastNonAlloc(ray, crawlerRadius, pointedAt, farAway, characters, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (pointedAt[i].collider.GetComponentInParent<ZombieController>() is ZombieController crawler && !crawler.Health.IsDead && crawler.Limbs.IsCrawling)
                {
                    return pointedAt[i].collider.bounds.center;
                }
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
            // Uphill and downhill the shots follow the land, as high above it as the character stands.
            float above = character.ShotOrigin.y - TownView.GroundAt(character.transform.position.x, character.transform.position.z);
            for (int i = 0; i < 3; i++) level = ReadCursorAt(TownView.GroundAt(level.x, level.z) + above);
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
