using System;

namespace ProjectZ.Core
{
    /// <summary>Which parts of the land somebody has seen, in squares of 10 m, for the map.</summary>
    public sealed class Explored
    {
        public const float Cell = 10f;

        /// <summary>Squares from west to east and from south to north. The middle of the land is in the middle.</summary>
        public const int Columns = 64, Rows = 84;
        private readonly byte[] bits = new byte[Columns * Rows / 8];

        /// <summary>Goes up when something new was seen.</summary>
        public int Version { get; private set; }

        public bool Has(int column, int row)
        {
            if (column < 0 || row < 0 || column >= Columns || row >= Rows) return false;
            int at = row * Columns + column;
            return (bits[at / 8] & (1 << (at % 8))) != 0;
        }

        public bool Has(float x, float z) => Has(ColumnOf(x), RowOf(z));

        public static int ColumnOf(float x) => (int)Math.Floor(x / Cell) + Columns / 2;

        public static int RowOf(float z) => (int)Math.Floor(z / Cell) + Rows / 2;

        /// <summary>Somebody is at a place and sees what is around it.</summary>
        public void Visit(float x, float z, float radius)
        {
            bool isNew = false;
            for (int row = RowOf(z - radius); row <= RowOf(z + radius); row++)
            {
                for (int column = ColumnOf(x - radius); column <= ColumnOf(x + radius); column++)
                {
                    if (column < 0 || row < 0 || column >= Columns || row >= Rows || Has(column, row)) continue;
                    float awayX = (column - Columns / 2 + 0.5f) * Cell - x, awayZ = (row - Rows / 2 + 0.5f) * Cell - z;
                    if (awayX * awayX + awayZ * awayZ > radius * radius) continue;
                    int at = row * Columns + column;
                    bits[at / 8] |= (byte)(1 << (at % 8));
                    isNew = true;
                }
            }

            if (isNew) Version++;
        }

        /// <summary>For a saved game.</summary>
        public string Write() => Convert.ToBase64String(bits);

        /// <summary>Takes over what was saved. A text that does not fit changes nothing.</summary>
        public void Read(string text)
        {
            byte[] read;
            try
            {
                read = Convert.FromBase64String(text ?? "");
            }
            catch (FormatException)
            {
                return;
            }

            if (read.Length != bits.Length) return;
            Array.Copy(read, bits, bits.Length);
            Version++;
        }
    }
}
