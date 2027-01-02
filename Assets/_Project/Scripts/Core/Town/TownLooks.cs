using System;

namespace ProjectZ.TownPlan
{
    /// <summary>The colour and texture of every look: muted, a little dirty, nothing bright.</summary>
    public static class TownLooks
    {
        /// <summary>Texture file or null, colour as hex, and the metres that one repeat covers.</summary>
        public static (string Texture, string Color, float Metres) Of(Look look)
        {
            switch (look)
            {
                case Look.Grass: return ("Grass", "#7b7d5a", 6f);
                case Look.Dirt: return ("Concrete", "#6e5f47", 4f);
                case Look.Asphalt: return ("Asphalt", "#6b6b6c", 5f);
                case Look.AsphaltWorn: return ("Asphalt", "#7d7a74", 4f);
                case Look.Sidewalk: return ("Sidewalk", "#a39d90", 1.8f);
                case Look.RoadLine: return ("Concrete", "#b39a45", 2f);
                case Look.BrickRed: return ("Brick", "#a05e4b", 1.6f);
                case Look.BrickTan: return ("Brick", "#b89a75", 1.6f);
                case Look.SidingWhite: return ("Siding", "#d2cec0", 2f);
                case Look.SidingGreen: return ("Siding", "#74876a", 2f);
                case Look.SidingBlue: return ("Siding", "#7c8f98", 2f);
                case Look.BarnRed: return ("Planks", "#7c4034", 2f);
                case Look.Concrete: return ("Concrete", "#908c84", 3f);
                case Look.Plaster: return ("Plaster", "#b5ab98", 3f);
                case Look.ShinglesBrown: return ("Shingles", "#7a5a4a", 2.4f);
                case Look.ShinglesDark: return ("Shingles", "#58595c", 2.4f);
                case Look.RoofTar: return ("Concrete", "#55524f", 5f);
                case Look.MetalSheet: return ("Metal", "#7f8583", 3f);
                case Look.FloorWood: return ("FloorWood", "#8a6a4b", 2f);
                case Look.FloorTile: return ("FloorTile", "#a5a294", 3f);
                case Look.Planks: return ("Planks", "#927049", 1.4f);
                case Look.Trim: return (null, "#c9c4b4", 1f);
                case Look.DarkMetal: return (null, "#43474a", 1f);
                case Look.Rubber: return (null, "#242425", 1f);
                case Look.Glass: return (null, "#2f3d45", 1f);
                case Look.Bark: return ("Planks", "#5d4835", 1f);
                case Look.Leaves: return (null, "#4c5f37", 1f);
                case Look.LeavesDry: return (null, "#7b7443", 1f);
                case Look.CarRed: return ("Plaster", "#8a3f36", 3f);
                case Look.CarBlue: return ("Plaster", "#4d6478", 3f);
                case Look.CarWhite: return ("Plaster", "#b9b6aa", 3f);
                case Look.CarRust: return ("Plaster", "#7d5238", 3f);
                case Look.Hydrant: return (null, "#a03a2c", 1f);
                case Look.Goods: return (null, "#b0a27c", 1f);
                case Look.WindowGlass: return (null, "#9fc0c8", 1f);
                case Look.Cardboard: return (null, "#8f6f48", 1f);
                case Look.ArmyGreen: return ("Plaster", "#56623f", 4f);
                case Look.BirchBark: return (null, "#c4c0b2", 1f);
                case Look.DeadWood: return ("Planks", "#7a6f60", 1f);
                case Look.LeavesLight: return (null, "#667a3c", 1f);
                case Look.LeavesGold: return (null, "#a08a3a", 1f);
                case Look.Needles: return (null, "#33482f", 1f);
                case Look.Stone: return ("Concrete", "#7f7d76", 2f);
                case Look.GrassBlade: return (null, "#5f7038", 1f);
                case Look.GrassDry: return (null, "#87864c", 1f);
                case Look.Flower: return (null, "#d9cf9c", 1f);
                case Look.Water: return (null, "#35545f", 1f);
                case Look.Sand: return ("Concrete", "#b8a47a", 6f);
                case Look.Blood: return (null, "#4a0f0c", 1f);
                case Look.Signs: return ("Signs", "#ffffff", 1f);
                case Look.SidingYellow: return ("Siding", "#cdb271", 2f);
                case Look.SidingRose: return ("Siding", "#b07f72", 2f);
                case Look.SidingGrey: return ("Siding", "#868b8c", 2f);
                case Look.SidingNavy: return ("Siding", "#465667", 2f);
                case Look.BrickDark: return ("Brick", "#74493f", 1.6f);
                case Look.BrickPainted: return ("Brick", "#cfc8b8", 1.6f);
                case Look.Cream: return ("Plaster", "#d8c8a2", 3f);
                case Look.Terracotta: return ("Plaster", "#b8795a", 3f);
                case Look.Logs: return ("Planks", "#6d4b31", 1.9f);
                case Look.ShinglesRed: return ("Shingles", "#7f4034", 2.4f);
                case Look.ShinglesGreen: return ("Shingles", "#4d5f4e", 2.4f);
                case Look.ShinglesBlue: return ("Shingles", "#4c5a69", 2.4f);
                case Look.Tiles: return ("Shingles", "#a8603f", 1.5f);
                default: throw new ArgumentOutOfRangeException(nameof(look), look, null);
            }
        }
    }
}
