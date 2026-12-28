using System.Collections.Generic;

namespace ProjectZ.Core.Lan
{
    /// <summary>
    /// Remembers where a guest predicted itself to be at each input. The host answers with an older
    /// position, so it has to be compared with the prediction of that same moment, not with now.
    /// </summary>
    public sealed class PredictionHistory
    {
        private const int Capacity = 128;

        private readonly Queue<(uint Sequence, float X, float Y, float Z)> entries =
            new Queue<(uint, float, float, float)>();

        public void Record(uint sequence, float x, float y, float z)
        {
            entries.Enqueue((sequence, x, y, z));
            if (entries.Count > Capacity) entries.Dequeue();
        }

        /// <summary>
        /// Compares the host's position after an input with the prediction, and forgets older entries.
        /// Returns false when that input is no longer known.
        /// </summary>
        public bool TryGetError(uint sequence, float hostX, float hostY, float hostZ, out float errorX,
            out float errorY, out float errorZ)
        {
            errorX = 0f;
            errorY = 0f;
            errorZ = 0f;
            while (entries.Count > 0 && entries.Peek().Sequence < sequence) entries.Dequeue();
            if (entries.Count == 0 || entries.Peek().Sequence != sequence) return false;

            (uint _, float x, float y, float z) = entries.Peek();
            errorX = hostX - x;
            errorY = hostY - y;
            errorZ = hostZ - z;
            return true;
        }

        /// <summary>Moves all remembered positions, after the current one was corrected.</summary>
        public void Shift(float x, float y, float z)
        {
            int count = entries.Count;
            for (int i = 0; i < count; i++)
            {
                (uint sequence, float oldX, float oldY, float oldZ) = entries.Dequeue();
                entries.Enqueue((sequence, oldX + x, oldY + y, oldZ + z));
            }
        }
    }
}
