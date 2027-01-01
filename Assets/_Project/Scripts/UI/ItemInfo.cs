using System.Collections.Generic;
using ProjectZ.Core;
using ProjectZ.Gameplay;

namespace ProjectZ.UI
{
    /// <summary>What the bag says about an item. Everything is read from its numbers, so that it is never wrong.</summary>
    internal static class ItemInfo
    {
        public enum Group
        {
            All,
            Weapons,
            Supplies,
            Materials
        }

        public static string KindOf(ItemConfig item, ContentCatalog catalog)
        {
            if (item.Weapon != null) return "Weapon";
            if (item.Throws != ThrowKind.None) return "Thrown";
            if (item.Wears != Gear.None) return "Armour";
            if (item.BagSlots > 0) return "Bag";
            if (item.Treats != Treatment.None || item.PainReliefSeconds > 0f) return "Medicine";
            if (item.HungerRestored > 0f || item.ThirstRestored > 0f) return "Food";
            if (item.FuelRestored > 0f) return "Fuel";
            return IsAmmo(item, catalog) ? "Ammunition" : "Material";
        }

        public static Group GroupOf(ItemConfig item, ContentCatalog catalog)
        {
            switch (KindOf(item, catalog))
            {
                case "Weapon":
                case "Thrown":
                case "Armour":
                case "Ammunition":
                    return Group.Weapons;
                case "Medicine":
                case "Food":
                    return Group.Supplies;
                default:
                    return Group.Materials;
            }
        }

        /// <summary>What the button does with it, or null when it is of no use by itself.</summary>
        public static string ActionOf(ItemConfig item)
        {
            if (item.Weapon != null) return "Equip";
            if (item.Throws != ThrowKind.None) return "Throw next (V)";
            if (item.Wears != Gear.None) return "Put on";
            if (item.Treats != Treatment.None) return "Treat a wound";
            if (item.HungerRestored > 0f) return "Eat";
            if (item.ThirstRestored > 0f) return "Drink";
            if (item.PainReliefSeconds > 0f) return "Take";
            if (item.FuelRestored > 0f) return "Fill a car or saw";
            return item.CarRepair > 0f ? "Repair a car" : null;
        }

        public static string TextOf(ItemConfig item, ContentCatalog catalog)
        {
            if (item.Weapon != null) return item.Weapon.IsMotor ? "Hold the button to cut. It drinks fuel." : item.Weapon.Kind == WeaponKind.Gun ? "Takes one of the two weapon slots. Q changes." : "Quiet. The right button is a strong blow.";
            switch (item.Throws)
            {
                case ThrowKind.Grenade: return "Goes off after two seconds. It does not ask who is standing there.";
                case ThrowKind.Molotov: return "Breaks, and the ground burns for a quarter of a minute.";
                case ThrowKind.Gas: return "A green cloud that chokes them and slows them down.";
            }

            if (item.Wears != Gear.None) return "Keeps a part of every bite away from the skin.";
            if (item.BagSlots > 0) return "More room for everything else.";
            if (item.Treats != Treatment.None) return item.TreatsWholeBody ? "Treats every wound at once. Stand still for it." : "For one wound. Click the wound on the health page to choose.";
            if (item.PainReliefSeconds > 0f && item.HungerRestored <= 0f && item.ThirstRestored <= 0f) return "Run and aim as if nothing hurt, for a while. It also calms a cough.";
            if (item.HungerRestored > 0f || item.ThirstRestored > 0f) return "Use it before the bar is empty, not after.";
            if (item.FuelRestored > 0f) return "Stand next to a car and do not move until it is poured in.";
            if (IsAmmo(item, catalog)) return "Goes into the gun when you reload.";
            return item.CarRepair > 0f ? "For building, crafting, and engines." : "For building and crafting.";
        }

        public static IEnumerable<(string Name, string Value)> NumbersOf(ItemConfig item)
        {
            if (item.Weapon is WeaponConfig weapon)
            {
                yield return ("Damage", weapon.Pellets > 1 && weapon.Kind == WeaponKind.Gun ? $"{weapon.Damage:0} x {weapon.Pellets}" : $"{weapon.Damage:0}");
                yield return ("Range", $"{weapon.Range:0.#} m");
                yield return ("Heard", weapon.IsLoud ? $"{weapon.NoiseRange:0} m away" : "not at all");
                if (weapon.Ammo != null) yield return ("Uses", weapon.Ammo.DisplayName);
                else if (weapon.Kind == WeaponKind.Melee) yield return ("Lasts", weapon.MaxHits > 0 ? $"{weapon.MaxHits} hits" : "for ever");
            }

            if (item.HealthRestored > 0f) yield return ("Health", $"+{item.HealthRestored:0}");
            if (item.HungerRestored > 0f) yield return ("Food", $"+{item.HungerRestored:0}");
            if (item.ThirstRestored > 0f) yield return ("Water", $"+{item.ThirstRestored:0}");
            if (item.PainReliefSeconds > 0f) yield return ("Stops pain for", $"{item.PainReliefSeconds:0} s");
            if ((item.Treats & Treatment.Bandage) != 0) yield return ("Bleeding", "stops");
            if ((item.Treats & Treatment.Disinfect) != 0) yield return ("Infection", "stops");
            if ((item.Treats & Treatment.Splint) != 0) yield return ("Broken bone", "holds");
            if (item.FuelRestored > 0f) yield return ("Tank", $"+{item.FuelRestored * 100f:0}%");
            if (item.CarRepair > 0f) yield return ("Engine", $"+{item.CarRepair * 100f:0}%");
            if (item.Wears != Gear.None) yield return ("Protection", $"{(1f - Armor.DamageFactor(item.Wears)) * 100f:0}%");
            if (item.BagSlots > 0) yield return ("Slots", $"{item.BagSlots}");
        }

        private static bool IsAmmo(ItemConfig item, ContentCatalog catalog)
        {
            for (byte id = 1; catalog.WeaponAt(id) != null; id++) if (catalog.WeaponAt(id).Ammo == item) return true;
            return false;
        }
    }
}
