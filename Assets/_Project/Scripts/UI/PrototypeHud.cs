using System.Collections.Generic;
using ProjectZ.Gameplay;
using UnityEngine;

namespace ProjectZ.UI
{
    /// <summary>Vitals, weapon, inventory, crafting, level and the death message.</summary>
    // shortcut: IMGUI needs no assets but allocates every frame, replace with UI Toolkit in Phase 6.
    public sealed class PrototypeHud : MonoBehaviour
    {
        private const float ReferenceHeight = 720f;
        private const float NoticeSeconds = 2.5f;
        private const int MinSlotFontSize = 9;

        [SerializeField] private GameSession session;
        [SerializeField] private PlayerCharacter player;

        private LocalPlayerInput input;
        private float bagFullUntil;
        private GUIStyle label;
        private GUIStyle title;
        private GUIStyle prompt;
        private GUIStyle slot;
        private GUIStyle row;

        private void Awake()
        {
            input = player.GetComponent<LocalPlayerInput>();
            player.BagFull += () => bagFullUntil = Time.time + NoticeSeconds;
        }

        private void OnGUI()
        {
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 22 };
            title ??= new GUIStyle(GUI.skin.label) { fontSize = 44, alignment = TextAnchor.MiddleCenter };
            prompt ??= new GUIStyle(GUI.skin.label) { fontSize = 24, alignment = TextAnchor.MiddleCenter };
            slot ??= new GUIStyle(GUI.skin.box) { fontSize = 15 };
            row ??= new GUIStyle(GUI.skin.label) { fontSize = 17 };

            float scale = Screen.height / ReferenceHeight;
            float width = Screen.width / scale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            GUI.Label(new Rect(24f, 20f, 500f, 32f), $"Level {player.Experience.Level}   " +
                $"{player.Experience.Points} / {player.Experience.PointsToNextLevel} XP   Kills {session.Kills}", label);
            int minutes = Mathf.FloorToInt(session.Clock.Hour * 60f);
            GUI.Label(new Rect(24f, 50f, 500f, 32f),
                $"Day {session.Clock.Day}   {minutes / 60:00}:{minutes % 60:00}{(session.Clock.IsNight ? "   Night" : "")}",
                label);
            DrawTeammates();
            string[] lines =
            {
                $"Health {Mathf.CeilToInt(player.Health.Current)} / {Mathf.CeilToInt(player.Health.Max)}",
                $"Stamina {Mathf.CeilToInt(player.Stamina.Current)}" +
                $"{(player.Stamina.IsExhausted ? "  Exhausted" : "")}" +
                $"{(player.IsCrouching ? "   Crouching" : "")}",
                $"Hunger {Mathf.CeilToInt(player.Hunger.Current)}{(player.Hunger.IsEmpty ? "  Starving" : "")}",
                $"Thirst {Mathf.CeilToInt(player.Thirst.Current)}{(player.Thirst.IsEmpty ? "  Dehydrated" : "")}",
                DescribeWeapon(player.Weapons),
                DescribeOwned(player.Weapons)
            };
            for (int i = 0; i < lines.Length; i++)
            {
                GUI.Label(new Rect(24f, ReferenceHeight - 280f + i * 30f, 700f, 32f), lines[i], label);
            }

            DrawInventory(width);
            if (input.IsCraftingOpen && !session.IsOver) DrawCrafting(width);

            if (Time.time < bagFullUntil && !session.IsOver)
            {
                GUI.color = new Color(1f, 0.65f, 0.3f);
                GUI.Label(new Rect(0f, ReferenceHeight * 0.68f, width, 40f), "Bag is full", prompt);
                GUI.color = Color.white;
            }

            if (session.IsOver)
            {
                string restart = session.IsReplica ? "Waiting for the host to restart" : "Enter to restart";
                GUI.Label(new Rect(0f, ReferenceHeight * 0.4f, width, 120f),
                    $"You died\n{restart}, Esc for the menu", title);
            }
            else if (player.Health.IsDead)
            {
                GUI.Label(new Rect(0f, ReferenceHeight * 0.4f, width, 120f), "You died\nYour team fights on", title);
            }
            else if (player.ReachableLoot != null)
            {
                GUI.Label(new Rect(0f, ReferenceHeight * 0.6f, width, 40f), "E  Search", prompt);
            }
        }

        private static string DescribeWeapon(PlayerWeapons weapons)
        {
            OwnedWeapon current = weapons.Current;
            string name = current.Config.DisplayName;
            if (current.Melee != null)
            {
                return current.Melee.CanBreak ? $"{name}  {current.Melee.HitsLeft} hits left" : name;
            }

            string rounds = current.Gun.IsReloading ? "Reloading" : current.Gun.Rounds.ToString();
            return $"{name} {rounds} / {weapons.SpareRounds?.ToString() ?? "unlimited"}";
        }

        private static string DescribeOwned(PlayerWeapons weapons)
        {
            var names = new List<string>();
            foreach (OwnedWeapon weapon in weapons.Owned)
            {
                string name = weapon.Config.DisplayName;
                names.Add(weapon == weapons.Current ? $"[{name}]" : name);
            }

            return $"Q  {string.Join("  ", names)}";
        }

        private void DrawCrafting(float width)
        {
            const float panelWidth = 460f;
            const float rowHeight = 34f;
            float left = width - panelWidth - 24f;
            GUI.Box(new Rect(left, 20f, panelWidth, 52f + player.Recipes.Count * rowHeight),
                "Crafting   Tab next, F craft, E close", slot);
            for (int i = 0; i < player.Recipes.Count; i++)
            {
                RecipeConfig recipe = player.Recipes[i];
                var cost = new List<string>();
                foreach (RecipeConfig.Ingredient part in recipe.Ingredients)
                {
                    cost.Add($"{player.Inventory.Count(part.item)}/{part.count} {part.item.DisplayName}");
                }

                GUI.color = recipe.HasIngredients(player.Inventory) ? Color.white : Color.gray;
                GUI.Label(new Rect(left + 14f, 58f + i * rowHeight, panelWidth - 28f, rowHeight),
                    $"{(i == input.SelectedRecipe ? ">" : "  ")} {recipe.Result.DisplayName} x{recipe.ResultCount}   " +
                    string.Join(", ", cost), row);
            }

            GUI.color = Color.white;
        }

        private void DrawTeammates()
        {
            float top = 90f;
            foreach (PlayerCharacter other in session.Players)
            {
                if (other == player) continue;
                string health = other.Health.IsDead ? "Dead" : $"{Mathf.CeilToInt(other.Health.Current)}";
                GUI.Label(new Rect(24f, top, 500f, 28f), $"{other.DisplayName}   {health}", row);
                top += 26f;
            }
        }

        /// <summary>A box whose text gets smaller until it fits the width.</summary>
        private void DrawFitted(Rect box, string text)
        {
            var content = new GUIContent(text);
            int normalSize = slot.fontSize;
            while (slot.fontSize > MinSlotFontSize && slot.CalcSize(content).x > box.width) slot.fontSize--;
            GUI.Box(box, content, slot);
            slot.fontSize = normalSize;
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
                    : $"{i + 1}   x{slots[i].Count}\n{slots[i].Item.DisplayName}";
                DrawFitted(new Rect(left + i * slotWidth, ReferenceHeight - 76f, slotWidth - 6f, 56f), text);
            }
        }
    }
}
