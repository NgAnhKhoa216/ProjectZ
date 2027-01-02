using NUnit.Framework;
using ProjectZ.Core;

namespace ProjectZ.Tests
{
    public sealed class ExploredTests
    {
        [Test]
        public void Visit_ShowsWhatIsNearAndNothingElse()
        {
            var explored = new Explored();
            explored.Visit(-205f, 311f, 30f);
            Assert.That(explored.Has(-205f, 311f), Is.True);
            Assert.That(explored.Has(-190f, 325f), Is.True);
            Assert.That(explored.Has(-150f, 311f), Is.False);
            int version = explored.Version;
            explored.Visit(-205f, 311f, 30f);
            Assert.That(explored.Version, Is.EqualTo(version));
        }

        [Test]
        public void Visit_BeyondTheEdge_IsIgnored()
        {
            var explored = new Explored();
            explored.Visit(5000f, -5000f, 30f);
            Assert.That(explored.Version, Is.EqualTo(0));
        }

        [Test]
        public void WriteAndRead_KeepsEverything_AndRejectsNonsense()
        {
            var explored = new Explored();
            explored.Visit(12f, -40f, 50f);
            var other = new Explored();
            other.Read(explored.Write());
            Assert.That(other.Write(), Is.EqualTo(explored.Write()));
            other.Read("not base64!");
            other.Read(null);
            other.Read("AAAA");
            Assert.That(other.Write(), Is.EqualTo(explored.Write()));
        }
    }
}
