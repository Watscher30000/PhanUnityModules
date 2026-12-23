using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;

namespace Phan.PhanLocalization.Net.Tests
{
    public class PhanTextFormatterTests
    {
        private static readonly Dictionary<string, string> Words = new()
        {
            ["apple.one"] = "apple",
            ["apple.other"] = "apples",
            ["is.one"] = "is",
            ["is.other"] = "are",
            ["$.name"] = "Earth {count}",
            ["menu.start"] = "Start"
        };

        private TestStorage _storage;

        [SetUp]
        public void SetUp()
        {
            PhanTextContextHub.Clear();

            PhanTextContextHub.Register<TestEntity>("entity").Add("name", "Name", item => item.Name);
            PhanTextContextHub.Register<TestPlayer>("player").Add("gold", "Gold", item => item.Gold);
            PhanTextContextHub.Register<TestCity>("city")
                .Add("population", "Inhabitants", item => item.Population)
                .Add("owner", "Owner", item => item.Owner);
            PhanTextContextHub.Register<TestStorage>("storage")
                .Add("count", "Stored items", item => item.Count)
                .Add("city", "City", item => item.City);

            _storage = new() { Count = 4, City = new() { Name = "Atlantis", Population = 1, Owner = new() { Name = "{count}", Gold = 1.5f } } };
        }

        [TearDown]
        public void TearDown() => PhanTextContextHub.Clear();

        private static string FindWord(string key, object count)
        {
            if (count != null) key += ("." + PhanPluralRule.GetForm("en", count));

            return Words.GetValueOrDefault(key);
        }

        private static string Format(string text, object context, string culture = "en") => PhanTextFormatter.Format(text, context, new CultureInfo(culture), FindWord);

        [TestCase(1, "1 apple is stored.")]
        [TestCase(4, "4 apples are stored.")]
        [TestCase(0, "0 apples are stored.")]
        public void Format_Words_FollowTheNumber(int count, string expected)
        {
            _storage.Count = count;

            Assert.That(Format("{count} {apple:count} {is:count} stored.", _storage), Is.EqualTo(expected));
        }

        [Test]
        public void Format_Chain_ReadsValuesOfOtherObjects()
        {
            Assert.That(Format("{city.name}: {city.population} {apple:city.population}", _storage), Is.EqualTo("Atlantis: 1 apple"));
        }

        [TestCase("en", "1.5")]
        [TestCase("de", "1,5")]
        public void Format_Numbers_UseTheCulture(string culture, string expected)
        {
            Assert.That(Format("{city.owner.gold}", _storage, culture), Is.EqualTo(expected));
        }

        [Test]
        public void Format_OtherText_IsInserted()
        {
            Assert.That(Format("{menu.start}!", _storage), Is.EqualTo("Start!"));
            Assert.That(Format("{menu.start}!", null), Is.EqualTo("Start!"));
        }

        [Test]
        public void Format_InsertedValuesAndTexts_AreNotFormattedAgain()
        {
            Assert.That(Format("{city.owner.name} {$.name}", _storage), Is.EqualTo("{count} Earth {count}"));
        }

        [Test]
        public void Format_ContextValue_WinsOverText()
        {
            PhanTextContextHub.Register<TestStorage>("storage").Add("menu", "City", item => item.City);
            PhanTextContextHub.Register<TestCity>("city").Add("start", "Start", item => "Value");

            Assert.That(Format("{menu.start}", _storage), Is.EqualTo("Value"));
        }

        [Test]
        public void Format_NullValue_IsEmpty()
        {
            _storage.City.Owner = null;

            Assert.That(Format("[{city.owner}]", _storage), Is.EqualTo("[]"));
        }

        [TestCase("{cuont}")]
        [TestCase("{city.owner.nmae}")]
        [TestCase("{pear:count}")]
        [TestCase("{apple:cuont}")]
        [TestCase("{apple:}")]
        [TestCase("{:count}")]
        [TestCase("{:}")]
        [TestCase("{}")]
        [TestCase("{ count }")]
        public void Format_UnknownPlaceholder_StaysVisible(string text)
        {
            Assert.That(Format($"a {text} b", _storage), Is.EqualTo($"a {text} b"));
        }

        [Test]
        public void Format_WithoutContext_KeepsPlaceholders()
        {
            Assert.That(Format("{count} {apple:count}", null), Is.EqualTo("{count} {apple:count}"));
        }

        [TestCase("", "")]
        [TestCase("Plain", "Plain")]
        [TestCase("{", "{")]
        [TestCase("}", "}")]
        [TestCase("{count", "{count")]
        [TestCase("}{count}{count}{", "}44{")]
        [TestCase("{a {count} b}", "{a 4 b}")]
        public void Format_LooseBraces_AreKept(string text, string expected)
        {
            Assert.That(Format(text, _storage), Is.EqualTo(expected));
        }
    }
}
