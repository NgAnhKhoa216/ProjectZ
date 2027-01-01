using System;
using System.Collections.Generic;

namespace ProjectZ.TownPlan
{
    /// <summary>A straight piece of the edge of the land, by its ends. Behind it is water or wild country.</summary>
    public readonly struct Shore
    {
        public Shore(float fromX, float fromZ, float toX, float toZ, float outX, float outZ, bool isWater)
        {
            FromX = fromX;
            FromZ = fromZ;
            ToX = toX;
            ToZ = toZ;
            OutX = outX;
            OutZ = outZ;
            IsWater = isWater;
        }

        public float FromX { get; }
        public float FromZ { get; }
        public float ToX { get; }
        public float ToZ { get; }

        /// <summary>Which way is out. One of the two is 1 or -1, the other 0.</summary>
        public float OutX { get; }
        public float OutZ { get; }
        public bool IsWater { get; }
    }

    /// <summary>What the country looks like, as a map of letters. One letter is a square of 20 x 20 m.</summary>
    public static class TownLand
    {
        public const float CellSize = 20f;

        /// <summary>From the middle to the east and west edge of the map, and to the north and south edge.</summary>
        public const float HalfWidth = 300f, HalfDepth = 400f;

        /// <summary>
        /// The first row is the north. Nobody gets to . (wild country) and ~ (water). On land f is forest,
        /// m meadow, t town, w a field and s sand.
        /// </summary>
        private static readonly string[] Rows =
        {
            "......fffffffffffffffffff.....",
            "....fffmmmmmmmmmmmmmmmmfff....",
            "....ffmtttttttttttttttttmf....",
            "...ffmtttttttttttttttttttmf...",
            "...ffmttttttttttttttttttttmf..",
            "...ffmtttttttttttttttttttmff..",
            "....ffmttttttttttttttttttmff..",
            "....fffmmttttttttttttttmmfff..",
            ".....fffmmffmmtmffmmmmmmff....",
            ".....ffffmmfffffffffmmfff.....",
            ".....fffmmfffffffffffmf.......",
            "....ffmmmmmmmmmmmmmmfffff.....",
            "...fffmmmffffmmmffffmmmfff....",
            "...ffmtttttttttttttttttmmfss..",
            "..ffmttttttttttttttttttmmmmss~",
            "..smttttttttttttttttttttttmss~",
            "~~sttttttttttttttttttttttttss~",
            "~~~smttttttttttttttttttttttts~",
            "~~~smttttttttttttttttttttttts~",
            "~~~sttttttttttttttttttttttttt~",
            "~~~sttttttttttttttttttttttttt~",
            "~~ssmttttttttttttttttttttttts~",
            "~ssmmttttttttttttttttttttttss~",
            ".ffmmttttttttttttttttttttttss~",
            ".ffmtttttttttttttttttttttttss~",
            "..ffmtttttttttttttttttttttmss~",
            "...ffmtttttttttttttttttmmfss..",
            "....fwwwmmmwwmmmmwwwmmff......",
            "....fwwwmmmmmmmmmmwwwmff......",
            ".....fwwmmmmmmmmmmwwwmmf......",
            ".....fffmmmwmmtmmmmwwmmff.....",
            ".....fffmmmfmmtmmfmmmmmmff....",
            "....fffmttttttttttttttmmfff...",
            "....ffmtttttttttttttttttmff...",
            "...ffmttttttttttttttttttmmf...",
            "...ffmttttttttttttttttttmmf...",
            "...ffmtttttttttttttttttmmff...",
            "....ffmttttttttttttttttmmf....",
            "....fffmmmmmmmmmmmmmmmmfff....",
            "......ffffffffffffffffff......"
        };

        public static int Columns => Rows[0].Length;
        public static int RowCount => Rows.Length;

        /// <summary>The letter of a place. Beyond the map everything is wild.</summary>
        public static char At(float x, float z) =>
            Letter((int)Math.Floor((x + HalfWidth) / CellSize), (int)Math.Floor((HalfDepth - z) / CellSize));

        /// <summary>From the west and from the north.</summary>
        public static char Letter(int column, int row) =>
            row < 0 || column < 0 || row >= Rows.Length || column >= Rows[row].Length ? '.' : Rows[row][column];

        public static bool IsLand(char letter) => letter != '.' && letter != '~';

        /// <summary>Whether a place and everything this near to it is land.</summary>
        public static bool IsLand(float x, float z, float margin = 0f) =>
            IsLand(At(x - margin, z - margin)) && IsLand(At(x + margin, z - margin))
            && IsLand(At(x - margin, z + margin)) && IsLand(At(x + margin, z + margin));

        /// <summary>The middle of a square.</summary>
        public static (float X, float Z) Middle(int column, int row) =>
            ((column + 0.5f) * CellSize - HalfWidth, HalfDepth - (row + 0.5f) * CellSize);

        /// <summary>The land as few rectangles: middle, width and depth.</summary>
        public static IEnumerable<(float X, float Z, float Width, float Depth)> Pieces
        {
            get
            {
                for (int row = 0; row < RowCount; row++)
                {
                    for (int column = 0; column < Columns; column++)
                    {
                        if (!IsLand(Letter(column, row))) continue;
                        int from = column;
                        while (IsLand(Letter(column + 1, row))) column++;
                        (float west, float z) = Middle(from, row);
                        (float east, _) = Middle(column, row);
                        yield return ((west + east) / 2f, z, east - west + CellSize, CellSize);
                    }
                }
            }
        }

        /// <summary>The edge all around, one piece for each side of a square.</summary>
        public static IEnumerable<Shore> Shores
        {
            get
            {
                const float half = CellSize / 2f;
                for (int row = 0; row < RowCount; row++)
                {
                    for (int column = 0; column < Columns; column++)
                    {
                        if (!IsLand(Letter(column, row))) continue;
                        (float x, float z) = Middle(column, row);
                        foreach ((int right, int down) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            char beyond = Letter(column + right, row + down);
                            if (IsLand(beyond)) continue;
                            float middleX = x + right * half, middleZ = z - down * half;
                            float alongX = down != 0 ? half : 0f, alongZ = right != 0 ? half : 0f;
                            yield return new Shore(middleX - alongX, middleZ - alongZ, middleX + alongX, middleZ + alongZ, right, -down, beyond == '~');
                        }
                    }
                }
            }
        }
    }
}
