using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectZ.Gameplay
{
    /// <summary>Turns keyboard and mouse into a <see cref="PlayerIntent"/> for the local player.</summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        private const float SecondsBetweenGuards = 2f;

        [SerializeField] private Camera viewCamera;
        [SerializeField] private GameSession session;

        private readonly List<InputAction> actions = new List<InputAction>();
        private readonly InputAction[] numbers = new InputAction[8];
        private PlayerCharacter character;
        private InputAction move;
        private InputAction point;
        private InputAction fire;
        private InputAction reload;
        private InputAction restart;
        private InputAction backToMenu;
        private InputAction sprint;
        private InputAction interact;
        private InputAction discard;
        private InputAction crouch;
        private InputAction jump;
        private bool isCrouching;
        private bool isLightOn = true;
        private float untilGuard;
        private InputAction nextWeapon;
        private InputAction scrollWeapon;

        private InputAction nextRecipe;
        private InputAction craft;
        private InputAction build;

        /// <summary>The panel has its own keys. Number keys always mean inventory slots.</summary>
        public bool IsCraftingOpen { get; private set; }

        public int SelectedRecipe { get; private set; }

        public BuildMode BuildMode { get; private set; }

        /// <summary>Set on a guest's computer, where the host simulates the character. Null does it here.</summary>
        public Action<PlayerIntent, float> IntentHandler { get; set; }

        private void Awake()
        {
            character = GetComponent<PlayerCharacter>();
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

            // Not R: a reload tapped at the moment of death would skip the death screen.
            restart = Add("Restart", InputActionType.Button, "<Keyboard>/enter");
            backToMenu = Add("Back To Menu", InputActionType.Button, "<Keyboard>/escape");
            sprint = Add("Sprint", InputActionType.Button, "<Keyboard>/leftShift");
            interact = Add("Interact", InputActionType.Button, "<Keyboard>/e");
            // Not Ctrl: Ctrl+number switches editor windows in Play mode.
            discard = Add("Discard", InputActionType.Button, "<Keyboard>/x");
            crouch = Add("Crouch", InputActionType.Button, "<Keyboard>/c");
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
            else if (enabled) Crosshair.Show();
        }

        private void OnGUI()
        {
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

            if (character.Health.IsDead && BuildMode.IsOpen) BuildMode.Close();
            if (session.IsOver)
            {
                if (restart.WasPressedThisFrame()) session.Restart();
                else if (backToMenu.WasPressedThisFrame()) session.ReturnToMenu();
                return;
            }

            // One key: it searches a box in reach, and opens or closes crafting otherwise.
            bool interacting = interact.WasPressedThisFrame();
            bool searching = interacting && !IsCraftingOpen && character.ReachableLoot != null;
            if (interacting && !searching) IsCraftingOpen = !IsCraftingOpen;

            // The two panels share their place and some keys.
            if (build.WasPressedThisFrame()) BuildMode.Toggle();
            if (build.WasPressedThisFrame() && BuildMode.IsOpen) IsCraftingOpen = false;
            else if (IsCraftingOpen && BuildMode.IsOpen) BuildMode.Close();
            BuildOrder? order = BuildMode.IsOpen ? ReadBuildOrder() : null;

            // The same key crafts and takes down while one of the panels is open.
            bool hasPanel = IsCraftingOpen || BuildMode.IsOpen;
            if (craft.WasPressedThisFrame() && !hasPanel) isLightOn = !isLightOn;

            if (crouch.WasPressedThisFrame()) isCrouching = !isCrouching;
            if (sprint.IsPressed()) isCrouching = false;

            if (IsCraftingOpen && nextRecipe.WasPressedThisFrame() && character.Recipes.Count > 0)
            {
                SelectedRecipe = (SelectedRecipe + 1) % character.Recipes.Count;
            }

            int? number = ReadNumber();
            bool discarding = discard.IsPressed();

            Vector2 stick = move.ReadValue<Vector2>();
            Quaternion cameraYaw = Quaternion.Euler(0f, viewCamera.transform.eulerAngles.y, 0f);
            Vector3 worldMove = cameraYaw * new Vector3(stick.x, 0f, stick.y);

            var intent = new PlayerIntent
            {
                Move = worldMove,
                AimPoint = ReadAimPoint(),
                Sprint = sprint.IsPressed(),
                Crouch = isCrouching,
                Light = isLightOn,
                Jump = jump.WasPressedThisFrame(),
                Fire = fire.IsPressed() && !BuildMode.IsOpen,
                Reload = reload.WasPressedThisFrame() && !BuildMode.IsOpen,
                Interact = searching,
                UseSlot = discarding ? null : number,
                DiscardSlot = discarding ? number : null,
                Craft = IsCraftingOpen && craft.WasPressedThisFrame() ? SelectedRecipe : (int?)null,
                Build = order,
                // The wheel turns the piece in build mode.
                SwitchWeapon = BuildMode.IsOpen ? 0 : ReadSwitchWeapon()
            };
            if (IntentHandler != null) IntentHandler(intent, Time.deltaTime);
            else character.Simulate(intent, Time.deltaTime);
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
