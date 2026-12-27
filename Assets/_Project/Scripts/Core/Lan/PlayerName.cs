using System.Text;

namespace ProjectZ.Core.Lan
{
    /// <summary>Makes a typed or received name safe to show.</summary>
    public static class PlayerName
    {
        public const int MaxLength = 16;
        public const string Fallback = "Survivor";

        /// <summary>Drops control characters and markup brackets, trims, and shortens.</summary>
        public static string Clean(string name)
        {
            var clean = new StringBuilder();
            foreach (char letter in name ?? "")
            {
                if (char.IsControl(letter) || char.IsSurrogate(letter) || letter == '<' || letter == '>') continue;
                clean.Append(letter);
            }

            string result = clean.ToString().Trim();
            if (result.Length > MaxLength) result = result.Substring(0, MaxLength).Trim();
            return result.Length == 0 ? Fallback : result;
        }
    }
}
