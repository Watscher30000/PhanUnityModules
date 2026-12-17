using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanINISectionTests
    {
        [Test]
        public void Constructor_UppercasesKeyAndStartsEmpty()
        {
            PhanINISection section = new("Logging");

            Assert.That(section.Key, Is.EqualTo("LOGGING"));
            Assert.That(section.EntryDict, Is.Empty);
        }

        [Test]
        public void Constructor_WithLocation_SetsLastAndOriginLocation()
        {
            PhanINISection section = new("Logging", "Config/Core.ini", 3);

            Assert.That(section.FileName, Is.EqualTo("Config/Core.ini"));
            Assert.That(section.LineNumber, Is.EqualTo(3u));
            Assert.That(section.OriginFileName, Is.EqualTo("Config/Core.ini"));
            Assert.That(section.OriginLineNumber, Is.EqualTo(3u));
        }

        [Test]
        public void SetEntry_NewKey_AddsEntry()
        {
            PhanINISection section = new("A");

            section.SetEntry(new PhanINIEntry("Key", "1"));

            Assert.That(section.GetEntry("Key")?.Value, Is.EqualTo("1"));
        }

        [Test]
        public void SetEntry_ExistingKey_ReplacesValue()
        {
            PhanINISection section = new("A");

            section.SetEntry(new PhanINIEntry("Key", "1"));
            section.SetEntry(new PhanINIEntry("Key", "2"));

            Assert.That(section.GetEntry("Key")?.Value, Is.EqualTo("2"));
            Assert.That(section.EntryDict.Count, Is.EqualTo(1));
        }

        [Test]
        public void GetEntry_MissingKey_ReturnsNull()
        {
            PhanINISection section = new("A");

            Assert.That(section.GetEntry("Missing"), Is.Null);
        }

        [Test]
        public void DeleteEntry_ExistingKey_RemovesIt()
        {
            PhanINISection section = new("A");
            section.SetEntry(new PhanINIEntry("Key", "1"));

            section.DeleteEntry("Key");

            Assert.That(section.ContainsEntry("Key"), Is.False);
        }

        [Test]
        public void ContainsEntry_KeyInOtherCase_IsFound()
        {
            PhanINISection section = new("A");
            section.SetEntry(new PhanINIEntry("Level", "Info"));

            Assert.That(section.ContainsEntry("LEVEL"), Is.True);
        }
    }
}
