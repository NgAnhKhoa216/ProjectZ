using System.Collections.Generic;
using System.IO;

namespace ProjectZ.Core
{
    /// <summary>
    /// A text file that a crash or a full disk cannot destroy: a new text replaces the old one only once
    /// it is completely written, and the one before stays as a backup.
    /// </summary>
    public sealed class SaveFile
    {
        private readonly string path;
        private readonly string backup;
        private readonly string unfinished;

        public SaveFile(string path)
        {
            this.path = path;
            backup = path + ".bak";
            unfinished = path + ".tmp";
        }

        public bool Exists => File.Exists(path) || File.Exists(backup);

        public void Write(string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(unfinished, text);
            if (File.Exists(path)) File.Replace(unfinished, path, backup);
            else File.Move(unfinished, path);
        }

        /// <summary>The newest text first, then the backup. Reads each only when it is asked for.</summary>
        public IEnumerable<string> Read()
        {
            if (File.Exists(path)) yield return File.ReadAllText(path);
            if (File.Exists(backup)) yield return File.ReadAllText(backup);
        }

        public void Delete()
        {
            // File.Delete does nothing when there is no such file.
            File.Delete(path);
            File.Delete(backup);
            File.Delete(unfinished);
        }
    }
}
