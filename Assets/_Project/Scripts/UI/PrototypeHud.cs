using ProjectZ.Gameplay;
using UnityEngine;

namespace ProjectZ.UI
{
    /// <summary>Health, ammo, kills and the death message.</summary>
    // shortcut: IMGUI needs no assets but allocates every frame, replace with UI Toolkit in Phase 6.
    public sealed class PrototypeHud : MonoBehaviour
    {
        private const float ReferenceHeight = 720f;

        [SerializeField] private GameSession session;
        [SerializeField] private PlayerCharacter player;

        private GUIStyle label;
        private GUIStyle title;

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 22 };
            title ??= new GUIStyle(GUI.skin.label) { fontSize = 44, alignment = TextAnchor.MiddleCenter };

            float scale = Screen.height / ReferenceHeight;
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUI.Label(new Rect(24f, 20f, 400f, 32f), $"Kills {session.Kills}", label);
            GUI.Label(new Rect(24f, ReferenceHeight - 84f, 400f, 32f),
                $"Health {Mathf.CeilToInt(player.Health.Current)} / {Mathf.CeilToInt(player.Health.Max)}", label);

            string ammo = player.Gun.IsReloading ? "Reloading" : $"{player.Gun.Rounds} / {player.Gun.MagazineSize}";
            GUI.Label(new Rect(24f, ReferenceHeight - 52f, 400f, 32f), $"{player.Weapon.DisplayName} {ammo}", label);

            if (session.IsOver)
            {
                GUI.Label(new Rect(0f, ReferenceHeight * 0.4f, width, 120f), "You died\nPress Enter to restart", title);
            }
        }
    }
}
