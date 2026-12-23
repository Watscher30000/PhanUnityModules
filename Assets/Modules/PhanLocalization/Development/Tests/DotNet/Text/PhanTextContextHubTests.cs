using System;
using System.Text;
using NUnit.Framework;

namespace Phan.PhanLocalization.Net.Tests
{
    public class PhanTextContextHubTests
    {
        private static readonly string NL = Environment.NewLine;

        private TestCity _city;

        [SetUp]
        public void SetUp()
        {
            PhanTextContextHub.Clear();

            PhanTextContextHub.Register<TestEntity>("entity").Add("name", "Name of the entity", item => item.Name);
            PhanTextContextHub.Register<TestPlayer>("player").Add("gold", "Gold in the treasury", item => item.Gold);
            PhanTextContextHub.Register<TestCity>("city")
                .Add("population", "Number of inhabitants", item => item.Population)
                .Add("owner", "Player who owns the city", item => item.Owner);
            PhanTextContextHub.Register<TestStorage>("storage")
                .Add("count", "Number of stored items", item => item.Count)
                .Add("city", "City that owns the storage", item => item.City);

            _city = new() { Name = "Atlantis", Population = 7, Owner = new() { Name = "Bo", Gold = 1.5f } };
        }

        [TearDown]
        public void TearDown() => PhanTextContextHub.Clear();

        private static void AssertValue(object source, string path, object expected)
        {
            Assert.That(PhanTextContextHub.TryGetValue(source, path, out object value), Is.True, path);
            Assert.That(value, Is.EqualTo(expected));
        }

        [Test]
        public void TryGetValue_DirectValue_IsRead()
        {
            AssertValue(_city, "population", 7);
            AssertValue(new TestStorage { Count = 3 }, "count", 3);
        }

        [Test]
        public void TryGetValue_NameInOtherCase_IsRead() => AssertValue(_city, "Population", 7);

        [Test]
        public void TryGetValue_Chain_FollowsObjects()
        {
            TestStorage storage = new() { City = _city };

            AssertValue(storage, "city.name", "Atlantis");
            AssertValue(storage, "city.owner.name", "Bo");
            AssertValue(storage, "city.owner.gold", 1.5f);
        }

        [Test]
        public void TryGetValue_BaseClassValues_AreInherited()
        {
            AssertValue(_city, "name", "Atlantis");
            AssertValue(new TestCapital { Name = "Rome", Population = 9 }, "name", "Rome");
            AssertValue(new TestCapital { Name = "Rome", Population = 9 }, "population", 9);
        }

        [Test]
        public void TryGetValue_DerivedClass_CanReplaceBaseValue()
        {
            PhanTextContextHub.Register<TestCapital>("capital").Add("name", "Name with title", item => $"Capital {item.Name}");

            AssertValue(new TestCapital { Name = "Rome" }, "name", "Capital Rome");
            AssertValue(_city, "name", "Atlantis");
        }

        [Test]
        public void TryGetValue_NullAtTheEnd_IsFoundAsNull()
        {
            _city.Owner = null;

            AssertValue(_city, "owner", null);
        }

        [Test]
        public void TryGetValue_NullInsideChain_IsNotFound()
        {
            _city.Owner = null;

            Assert.That(PhanTextContextHub.TryGetValue(_city, "owner.name", out _), Is.False);
        }

        [TestCase("unknown")]
        [TestCase("owner.unknown")]
        [TestCase("population.name")]
        [TestCase("")]
        [TestCase(".")]
        [TestCase("owner.")]
        [TestCase(".owner")]
        public void TryGetValue_UnknownPath_IsNotFound(string path)
        {
            Assert.That(PhanTextContextHub.TryGetValue(_city, path, out object value), Is.False);
            Assert.That(value, Is.Null);
        }

        [Test]
        public void TryGetValue_NullOrUnregisteredSource_IsNotFound()
        {
            Assert.That(PhanTextContextHub.TryGetValue(null, "name", out _), Is.False);
            Assert.That(PhanTextContextHub.TryGetValue("text", "name", out _), Is.False);
        }

        [Test]
        public void Register_SameType_ReturnsExistingContext()
        {
            PhanTextContext<TestCity> context = PhanTextContextHub.Register<TestCity>("other");

            context.Add("mayor", "Name of the mayor", item => "Ann");

            Assert.That(context.Name, Is.EqualTo("city"));
            AssertValue(_city, "mayor", "Ann");
            AssertValue(_city, "population", 7);
        }

        [Test]
        public void Add_SameName_ReplacesValue()
        {
            PhanTextContextHub.Register<TestCity>("city").Add("POPULATION", "Rounded", item => 10);

            AssertValue(_city, "population", 10);
        }

        [Test]
        public void Clear_RemovesAllContexts()
        {
            PhanTextContextHub.Clear();

            Assert.That(PhanTextContextHub.TryGetValue(_city, "population", out _), Is.False);
        }

        [Test]
        public void Write_ListsContextsWithBaseTypesAndDescriptions()
        {
            StringBuilder builder = new();

            PhanTextContextHub.Write(builder);

            Assert.That(builder.ToString(), Is.EqualTo(string.Join(NL, new[]
            {
                "entity",
                "  name (String): Name of the entity",
                "",
                "player : entity",
                "  gold (Single): Gold in the treasury",
                "",
                "city : entity",
                "  population (Int32): Number of inhabitants",
                "  owner (player): Player who owns the city",
                "",
                "storage",
                "  count (Int32): Number of stored items",
                "  city (city): City that owns the storage",
                "",
                ""
            })));
        }
    }
}
