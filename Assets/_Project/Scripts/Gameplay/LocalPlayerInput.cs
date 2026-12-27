using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectZ.Gameplay
{
    /// <summary>Turns keyboard and mouse into a <see cref="PlayerIntent"/> for the local player.</summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        [SerializeField] private Camera viewCamera;
        [SerializeField] private GameSession session;

        private PlayerCharacter character;
        private InputAction move;
        private InputAction point;
        private InputAction fire;
        private InputAction reload;
        private InputAction restart;

        private void Awake()
        {
            character = GetComponent<PlayerCharacter>();
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            point = new InputAction("Point", InputActionType.Value, "<Mouse>/position");
            fire = new InputAction("Fire", InputActionType.Button, "<Mouse>/leftButton");
            reload = new InputAction("Reload", InputActionType.Button, "<Keyboard>/r");

            // Not R: a reload tapped at the moment of death would skip the death screen.
            restart = new InputAction("Restart", InputActionType.Button, "<Keyboard>/enter");
        }

        private void OnEnable()
        {
            move.Enable();
            point.Enable();
            fire.Enable();
            reload.Enable();
            restart.Enable();
        }

        private void OnDisable()
        {
            move.Disable();
            point.Disable();
            fire.Disable();
            reload.Disable();
            restart.Disable();
        }

        private void OnDestroy()
        {
            move.Dispose();
            point.Dispose();
            fire.Dispose();
            reload.Dispose();
            restart.Dispose();
        }

        private void Update()
        {
            if (session.IsOver)
            {
                if (restart.WasPressedThisFrame()) session.Restart();
                return;
            }

            Vector2 stick = move.ReadValue<Vector2>();
            Quaternion cameraYaw = Quaternion.Euler(0f, viewCamera.transform.eulerAngles.y, 0f);
            Vector3 worldMove = cameraYaw * new Vector3(stick.x, 0f, stick.y);

            character.Simulate(
                new PlayerIntent(worldMove, ReadAimPoint(), fire.IsPressed(), reload.WasPressedThisFrame()),
                Time.deltaTime);
        }

        /// <summary>The cursor on the plane shots travel in, so what is under the cursor is what gets hit.</summary>
        private Vector3 ReadAimPoint()
        {
            Ray ray = viewCamera.ScreenPointToRay(point.ReadValue<Vector2>());
            var shotPlane = new Plane(Vector3.up, character.ShotOrigin);
            return shotPlane.Raycast(ray, out float distance)
                ? ray.GetPoint(distance)
                : character.transform.position + character.transform.forward;
        }
    }
}
