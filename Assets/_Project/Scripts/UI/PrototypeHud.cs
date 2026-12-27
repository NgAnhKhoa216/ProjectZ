using ProjectZ.Gameplay;
using UnityEngine;

namespace ProjectZ.UI
{
    /// <summary>Vitals, ammo, inventory, kills and the death message.</summary>
    // shortcut: IMGUI needs no assets but allocates every frame, replace with UI Toolkit in Phase 6.
    public sealed class PrototypeHud : MonoBehaviour
    {
        private const float ReferenceHeight = 720f;

        [SerializeField] private GameSession session;
        [SerializeField] private PlayerCharacter player;

        private GUIStyle label;
        private GUIStyle title;
        private GUIStyle prompt;
        private GUIStyle slot;

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 22 };
            title ??= new GUIStyle(GUI.skin.label) { fontSize = 44, alignment = TextAnchor.MiddleCenter };
            prompt ??= new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            slot ??= new GUIStyle(GUI.skin.box) { fontSize = 15 };

            float scale = Screen.height / ReferenceHeight;
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUI.Label(new Rect(24f, 20f, 400f, 32f), $"Kills {session.Kills}", label);
            string rounds = player.Gun.IsReloading ? "Reloading" : player.Gun.Rounds.ToString();
            string spare = player.SpareRounds?.ToString() ?? "unlimited";
            string[] lines =
            {
                $"Health {Mathf.CeilToInt(player.Health.Current)}",
                $"Stamina {Mathf.CeilToInt(player.Stamina.Current)}{(player.Stamina.IsExhausted ? "  Exhausted" : "")}",
                $"Hunger {Mathf.CeilToInt(player.Hunger.Current)}{(player.Hunger.IsEmpty ? "  Starving" : "")}",
                $"Thirst {Mathf.CeilToInt(player.Thirst.Current)}{(player.Thirst.IsEmpty ? "  Dehydrated" : "")}",
                $"{player.Weapon.DisplayName} {rounds} / {spare}"
            };
            for (int i = 0; i < lines.Length; i++)
            {
                GUI.Label(new Rect(24f, ReferenceHeight - 250f + i * 30f, 500f, 32f), lines[i], label);
            }

            DrawInventory(width);

            if (session.IsOver)
            {
                GUI.Label(new Rect(0f, ReferenceHeight * 0.4f, width, 120f), "You died\nPress Enter to restart", title);
            }
            else if (player.ReachableLoot != null)
            {
                GUI.Label(new Rect(0f, ReferenceHeight * 0.6f, width, 40f), "E  Search", prompt);
            }
        }

        private void DrawInventory(float width)
        {
            const float slotWidth = 120f;
            var slots = player.Inventory.Slots;
            float left = (width - slots.Count * slotWidth) / 2f;
            for (int i = 0; i < slots.Count; i++)
            {
                string text = slots[i].IsEmpty
                    ? $"{i + 1}\n-"
                    : $"{i + 1}\n{slots[i].Item.DisplayName} x{slots[i].Count}";
                GUI.Box(new Rect(left + i * slotWidth, ReferenceHeight - 76f, slotWidth - 6f, 56f), text, slot);
            }
        }
    }
}
