using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;
using Phan.PhanLocalization.Net;

namespace Phan.PhanEntities.Net.Tests
{
    public class PhanTextTests : EntitiesTestBase
    {
        private const string ContentID = "map.5";

        private string _root;

        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "PhanEntitiesTests", Guid.NewGuid().ToString("N"));

            PhanEventHub.Clear();
            PhanTextContextHub.Clear();

            WriteFile("static/config/localization.ini", "[Localization]\nFolder=locale\nLanguage=en\nFallback=true\nFallbackLanguage=en\n");
            WriteFile("static/locale/en.yaml",
                "city.template.1:\n  name: Village\n  info: \"{population} people\"\n  climate: Mild\n" +
                "city.template.2:\n  name: Capital\n  info: \"Capital with {population} people\"\n");
            WriteFile("map/locale/en.default.yaml", "$.city.1.name: Atlantis\n$.city.1.info: \"{population} divers\"\n");

            PhanConfigHub.Load(Path.Combine(_root, "static"), Path.Combine(_root, "dynamic"));
            PhanLocalizationHub.Load();
            PhanLocalizationHub.Mount(ContentID, Path.Combine(_root, "map"));
            PhanTextContextHub.Register<TestCity>("city").Add("population", "Number of inhabitants", item => item.Population);
        }

        [TearDown]
        public void TearDown()
        {
            PhanEventHub.Clear();
            PhanTextContextHub.Clear();
            PhanLocalizationHub.Clear();

            if (Directory.Exists(_root)) Directory.Delete(_root, true);
        }

        private void WriteFile(string name, string text)
        {
            string path = Path.Combine(_root, name);

            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text);
        }

        private TestCity AddMapCity(int count = 1)
        {
            PhanEntityDatabase<TestCity, TestCityTemplate> database = CreateCities(ContentID);
            TestCity city = null;

            for (int i = 0; i < count; i++) database.Set(city = new(Templates.Get(2)));

            return city;
        }

        #region Text

        [Test]
        public void GetText_OwnText_WinsOverTheTemplate()
        {
            TestCity city = AddMapCity();
            city.Population = 42;

            Assert.That(city.GetText("name"), Is.EqualTo("Atlantis"));
            Assert.That(city.GetText("info"), Is.EqualTo("42 divers"));
            AssertNoLogs();
        }

        [Test]
        public void GetText_NoOwnText_UsesTheVariantWithValuesOfTheEntity()
        {
            TestCity city = AddMapCity(2);
            city.Population = 42;

            Assert.That(city.GetText("name"), Is.EqualTo("Capital"));
            Assert.That(city.GetText("info"), Is.EqualTo("Capital with 42 people"));
            AssertNoLogs();
        }

        [Test]
        public void GetText_NoVariantText_UsesTheDefaultTemplate()
        {
            Assert.That(AddMapCity().GetText("climate"), Is.EqualTo("Mild"));
            Assert.That(Templates.Get(2).GetText("climate"), Is.EqualTo("Mild"));
            AssertNoLogs();
        }

        [Test]
        public void GetText_WithoutDatabase_UsesTheTemplate()
        {
            Assert.That(new TestCity(Templates.Get(2)).GetText("name"), Is.EqualTo("Capital"));
        }

        [Test]
        public void GetText_Missing_ReturnsOwnKeyAndWarns()
        {
            Assert.That(AddMapCity().GetText("motto"), Is.EqualTo("map.5.city.1.motto"));
            AssertLog(PhanLogLevel.WARNING, "Text(map.5.city.1.motto)");
        }

        [Test]
        public void TryGetText_Missing_ReturnsFalseWithoutLog()
        {
            Assert.That(AddMapCity().TryGetText("motto", out string text), Is.False);
            Assert.That(text, Is.Null);
            AssertNoLogs();
        }

        [Test]
        public void RemoveAll_OwnTexts_ShowsTheTemplateAgain()
        {
            TestCity city = AddMapCity();

            Assert.That(PhanLocalizationHub.RemoveAll(city.LocKey), Is.True);
            Assert.That(city.GetText("name"), Is.EqualTo("Capital"));
        }

        #endregion

        #region Events

        [Test]
        public void Events_CarryTheEntity()
        {
            List<TestCity> created_list = new();
            List<TestCity> deleted_list = new();
            TestCity city = AddCity();
            PhanEventHub.Subscribe<PhanEntityCreated<TestCity>>(item => created_list.Add(item.Entity));
            PhanEventHub.Subscribe<PhanEntityDeleted<TestCity>>(item => deleted_list.Add(item.Entity));

            PhanEventHub.Broadcast(new PhanEntityCreated<TestCity> { Entity = city });

            Assert.That(created_list, Is.EqualTo(new[] { city }));
            Assert.That(deleted_list, Is.Empty);

            PhanEventHub.Broadcast(new PhanEntityDeleted<TestCity> { Entity = city });

            Assert.That(created_list, Has.Count.EqualTo(1));
            Assert.That(deleted_list, Is.EqualTo(new[] { city }));
        }

        #endregion
    }
}
