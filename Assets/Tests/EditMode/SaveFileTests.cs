using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class SaveFileTests
    {
        private string folder;
        private string path;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "ProjectZ-" + Guid.NewGuid());
            path = Path.Combine(folder, "save.json");
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        [Test]
        public void Write_Twice_KeepsTheOneBeforeAsBackup()
        {
            var file = new SaveFile(path);
            file.Write("first");
            file.Write("second");
            file.Write("third");

            Assert.That(file.Read(), Is.EqualTo(new[] { "third", "second" }));
        }

        [Test]
        public void Write_AfterACrashWhileWriting_StillWorks()
        {
            var file = new SaveFile(path);
            file.Write("good");
            File.WriteAllText(path + ".tmp", "hal");

            Assert.That(file.Read().First(), Is.EqualTo("good"));
            file.Write("better");
            Assert.That(file.Read().First(), Is.EqualTo("better"));
        }

        [Test]
        public void Delete_RemovesTheBackupToo()
        {
            var file = new SaveFile(path);
            Assert.That(file.Exists, Is.False);
            file.Write("first");
            file.Write("second");
            Assert.That(file.Exists, Is.True);

            file.Delete();

            Assert.That(file.Exists, Is.False);
            Assert.That(Directory.GetFiles(folder), Is.Empty);
        }
    }
}
