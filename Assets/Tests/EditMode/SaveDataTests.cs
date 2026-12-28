using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class SaveDataTests
    {
        [Test]
        public void TakeTeammate_SameNameTwice_GivesEachSaveOnce()
        {
            var data = new SaveData();
            data.team.Add(new PlayerSave { name = "Survivor", level = 2 });
            data.team.Add(new PlayerSave { name = "Mai", level = 3 });
            data.team.Add(new PlayerSave { name = "Survivor", level = 4 });

            Assert.That(data.TakeTeammate("survivor").level, Is.EqualTo(2));
            Assert.That(data.TakeTeammate("Survivor").level, Is.EqualTo(4));
            Assert.That(data.TakeTeammate("Survivor"), Is.Null);
            Assert.That(data.team.Count, Is.EqualTo(1), "who is absent stays");
        }
    }
}
