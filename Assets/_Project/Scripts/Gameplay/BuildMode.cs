using ProjectZ.Core.Lan;
using UnityEngine;

namespace ProjectZ.Gameplay
{
    /// <summary>
    /// The local player's build mode: what is chosen, where it would go, and a coloured preview.
    /// It only makes orders. Whether they succeed is up to the StructureManager.
    /// </summary>
    public sealed class BuildMode
    {
        private static readonly Color Allowed = new Color(0.35f, 0.75f, 0.35f);
        private static readonly Color Refused = new Color(0.75f, 0.25f, 0.2f);

        private readonly PlayerCharacter player;
        private Structure preview;
        private byte previewType;
        private byte turn;
        private Vector3 place;

        public BuildMode(PlayerCharacter player) => this.player = player;

        public bool IsOpen { get; private set; }

        /// <summary>Place of the chosen piece in StructureManager.Types.</summary>
        public byte Selected { get; private set; }

        /// <summary>The structure under the cursor, or null.</summary>
        public Structure Target { get; private set; }

        /// <summary>Whether the chosen piece could be placed under the cursor and paid for.</summary>
        public bool CanPlace { get; private set; }

        private StructureManager Structures => player.Structures;

        public void Toggle()
        {
            if (IsOpen) Close();
            else if (Structures != null && Structures.Types.Count > 0) IsOpen = true;
        }

        public void Close()
        {
            IsOpen = false;
            Target = null;
            if (preview != null) Object.Destroy(preview.gameObject);
            preview = null;
        }

        public void SelectNext() => Selected = (byte)((Selected + 1) % Structures.Types.Count);

        /// <summary>Turns the piece by a number of steps, negative for the other way.</summary>
        public void Turn(int steps) =>
            turn = (byte)((turn + steps % StructureManager.Turns + StructureManager.Turns) % StructureManager.Turns);

        /// <summary>Follows the cursor. Call every frame while open.</summary>
        /// <param name="ground">The point on the ground under the cursor.</param>
        public void Aim(Vector3 ground)
        {
            place = StructureManager.OnGround(StructureManager.Snap(ground.x), StructureManager.Snap(ground.z));
            Target = Structures.FindAt(player, ground);
            CanPlace = Target == null && Structures.Types[Selected].CanAfford(player.Inventory)
                && Structures.CanPlace(player, Selected, place.x, place.z, turn);
            ShowPreview();
        }

        /// <summary>The order for a click, or null when a click would do nothing.</summary>
        public BuildOrder? Click()
        {
            if (Target != null) return BuildOrder.Repair(Target.Id);
            return CanPlace ? BuildOrder.Place(Selected, place.x, place.z, turn) : (BuildOrder?)null;
        }

        public BuildOrder? TakeDown() => Target == null ? (BuildOrder?)null : BuildOrder.TakeDown(Target.Id);

        private void ShowPreview()
        {
            if (preview != null && previewType != Selected)
            {
                Object.Destroy(preview.gameObject);
                preview = null;
            }

            if (preview == null)
            {
                preview = Object.Instantiate(Structures.Types[Selected].Prefab);
                preview.name = "Build Preview";
                previewType = Selected;
                // It must not block anything, least of all its own placement.
                foreach (Collider part in preview.GetComponentsInChildren<Collider>()) part.enabled = false;
            }

            preview.gameObject.SetActive(Target == null);
            preview.transform.SetPositionAndRotation(place, StructureManager.RotationOf(turn));
            preview.Tint(CanPlace ? Allowed : Refused);
        }
    }
}
