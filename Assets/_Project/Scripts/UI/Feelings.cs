using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Gameplay;

namespace ProjectZ.UI
{
    /// <summary>What a player feels, in words. The HUD shows them as labels, and the health screen in a line.</summary>
    internal static class Feelings
    {
        /// <param name="player">Whose.</param>
        /// <param name="words">Is cleared, and gets the words and whether each is dangerous.</param>
        public static void Describe(PlayerCharacter player, List<(string Text, bool IsBad)> words)
        {
            words.Clear();
            Wounds wounds = player.Wounds;
            if (wounds.IsBleeding) words.Add(("Bleeding", true));
            if (player.Hunger.IsEmpty) words.Add(("Starving", true));
            if (player.Thirst.IsEmpty) words.Add(("Dehydrated", true));
            else if (player.IsDry) words.Add(("Very thirsty", false));

            BodyHeat heat = player.Heat;
            if (heat.IsFreezing) words.Add(("Freezing", true));
            else if (heat.IsCold) words.Add(("Cold", false));
            if (heat.HasHeatStroke) words.Add(("Heat stroke", true));
            else if (heat.IsHot) words.Add(("Too hot", false));
            if (heat.IsWet) words.Add(("Wet", false));
            if (heat.HasFever || wounds.HasFever) words.Add(("Fever", true));
            else if (heat.IsSick) words.Add(("Coughing", false));

            if (!wounds.CanSprint) words.Add(("Cannot run", true));
            else if (wounds.SpeedFactor < 0.97f) words.Add(("Limping", false));
            if (wounds.SpreadDegrees > 0.5f) words.Add(("Shaky hands", false));
            if (wounds.StaminaFactor < 0.95f) words.Add(("Short of breath", false));
            if (wounds.PainReliefLeft > 0f) words.Add(("Painkillers work", false));
            if (player.Stamina.IsExhausted) words.Add(("Exhausted", false));
        }
    }
}
