using System.Collections.Generic;
using NUnit.Framework;

namespace Phan.PhanCore.Net.Tests
{
    public class PhanVersionTests
    {
        private List<string> _logs;

        [SetUp]
        public void SetUp()
        {
            PhanConfigHub.Clear();
            PhanLogHub.BootUp();

            _logs = new();
            PhanLogHub.LogEvent += OnLog;
        }

        [TearDown]
        public void TearDown()
        {
            PhanLogHub.LogEvent -= OnLog;
            PhanLogHub.ShutDown();
        }

        private void OnLog(PhanLogLevel level, string line) => _logs.Add(line);

        [Test]
        public void Constructor_SetsParts()
        {
            PhanVersion version = new(1, 2, 3);

            Assert.That(version.Major, Is.EqualTo(1u));
            Assert.That(version.Minor, Is.EqualTo(2u));
            Assert.That(version.Patch, Is.EqualTo(3u));
        }

        [Test]
        public void Zero_IsDefault()
        {
            Assert.That(PhanVersion.Zero, Is.EqualTo(default(PhanVersion)));
            Assert.That(PhanVersion.Zero.ToString(), Is.EqualTo("0.0.0"));
        }

        [TestCase("1.2.3", 1u, 2u, 3u)]
        [TestCase("6000.4", 6000u, 4u, 0u)]
        [TestCase("6000", 6000u, 0u, 0u)]
        [TestCase("1.2.3.4.5", 1u, 2u, 3u)]
        [TestCase("1.2.3.beta", 1u, 2u, 3u)]
        [TestCase(" 1 . 2 . 3 ", 1u, 2u, 3u)]
        [TestCase("0.0.0", 0u, 0u, 0u)]
        [TestCase("4294967295.0.0", 4294967295u, 0u, 0u)]
        public void TryParse_ValidText_ReturnsVersion(string text, uint major, uint minor, uint patch)
        {
            Assert.That(PhanVersion.TryParse(text, out PhanVersion version), Is.True);
            Assert.That(version, Is.EqualTo(new PhanVersion(major, minor, patch)));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("1..3")]
        [TestCase("1.2.")]
        [TestCase(".1")]
        [TestCase("a.b.c")]
        [TestCase("-1.0.0")]
        [TestCase("+1.0.0")]
        [TestCase("1 0.0.0")]
        [TestCase("1,0.0")]
        [TestCase("4294967296.0.0")]
        public void TryParse_InvalidText_ReturnsFalseAndZero(string text)
        {
            Assert.That(PhanVersion.TryParse(text, out PhanVersion version), Is.False);
            Assert.That(version, Is.EqualTo(PhanVersion.Zero));
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void Parse_ValidText_ReturnsVersionWithoutLog()
        {
            Assert.That(PhanVersion.Parse("2.5.1"), Is.EqualTo(new PhanVersion(2, 5, 1)));
            Assert.That(_logs, Is.Empty);
        }

        [Test]
        public void Parse_InvalidText_ReturnsZeroAndLogsError()
        {
            Assert.That(PhanVersion.Parse("1.x.3"), Is.EqualTo(PhanVersion.Zero));
            Assert.That(_logs, Has.Exactly(1).Contains("[ERROR] PhanVersion: Version(1.x.3) is invalid: Returning Zero"));
        }

        [Test]
        public void ToString_WritesThreeParts()
        {
            Assert.That(new PhanVersion(6000, 4, 0).ToString(), Is.EqualTo("6000.4.0"));
        }

        [Test]
        public void ToString_ThenParse_RoundTrips()
        {
            PhanVersion version = new(12, 0, 345);

            Assert.That(PhanVersion.Parse(version.ToString()), Is.EqualTo(version));
        }

        [TestCase("1.0.0", "2.0.0")]
        [TestCase("1.2.0", "1.3.0")]
        [TestCase("1.2.3", "1.2.4")]
        [TestCase("1.9.5", "1.10.0")]
        [TestCase("1.99.99", "2.0.0")]
        public void CompareTo_OrdersByMajorMinorPatch(string lower_text, string higher_text)
        {
            PhanVersion lower = PhanVersion.Parse(lower_text);
            PhanVersion higher = PhanVersion.Parse(higher_text);

            Assert.That(lower.CompareTo(higher), Is.Negative);
            Assert.That(higher.CompareTo(lower), Is.Positive);
            Assert.That(lower.CompareTo(lower), Is.Zero);
        }

        [Test]
        public void CompareTo_LargeValues_DoNotOverflow()
        {
            PhanVersion lower = new(0, 0, 0);
            PhanVersion higher = new(uint.MaxValue, 0, 0);

            Assert.That(lower.CompareTo(higher), Is.Negative);
            Assert.That(higher.CompareTo(lower), Is.Positive);
        }

        [Test]
        public void Operators_MatchComparison()
        {
            PhanVersion lower = new(1, 2, 3);
            PhanVersion higher = new(1, 3, 0);
            PhanVersion same = new(1, 2, 3);

            Assert.That(lower == same, Is.True);
            Assert.That(lower != higher, Is.True);
            Assert.That(lower < higher, Is.True);
            Assert.That(higher > lower, Is.True);
            Assert.That(lower <= same, Is.True);
            Assert.That(lower >= same, Is.True);
            Assert.That(higher <= lower, Is.False);
            Assert.That(lower >= higher, Is.False);
        }

        [Test]
        public void Equals_SameParts_IsEqualWithSameHash()
        {
            PhanVersion first = new(3, 1, 4);
            PhanVersion second = PhanVersion.Parse("3.1.4");

            Assert.That(first.Equals(second), Is.True);
            Assert.That(first.Equals((object)second), Is.True);
            Assert.That(first.GetHashCode(), Is.EqualTo(second.GetHashCode()));
        }

        [Test]
        public void Equals_OtherObject_IsFalse()
        {
            Assert.That(new PhanVersion(1, 0, 0).Equals("1.0.0"), Is.False);
            Assert.That(new PhanVersion(1, 0, 0).Equals(null), Is.False);
        }

        [Test]
        public void Version_WorksAsDictionaryKey()
        {
            Dictionary<PhanVersion, string> dictionary = new() { { new PhanVersion(1, 2, 3), "found" } };

            Assert.That(dictionary[PhanVersion.Parse("1.2.3")], Is.EqualTo("found"));
        }

        [TestCase("1.4.2", "1.2.0", true)]
        [TestCase("1.2.0", "1.2.0", true)]
        [TestCase("1.1.9", "1.2.0", false)]
        [TestCase("2.0.0", "1.2.0", false)]
        [TestCase("1.9.9", "2.0.0", false)]
        [TestCase("0.2.0", "0.1.0", true)]
        public void IsCompatible_FollowsSimpleRule(string installed_text, string required_text, bool expected)
        {
            PhanVersion installed = PhanVersion.Parse(installed_text);
            PhanVersion required = PhanVersion.Parse(required_text);

            Assert.That(installed.IsCompatible(required), Is.EqualTo(expected));
        }
    }
}
