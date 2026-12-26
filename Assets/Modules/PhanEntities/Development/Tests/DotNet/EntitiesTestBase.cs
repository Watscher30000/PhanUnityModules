using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanEntities.Net.Tests
{
    public abstract class EntitiesTestBase
    {
        protected const string Name = "city";
        protected const int TemplatePopulation = 100;
        protected const int VariantPopulation = 500;

        private List<string> _lines;

        protected PhanTemplateDatabase<TestCityTemplate> Templates { get; private set; }
        protected PhanEntityDatabase<TestCity, TestCityTemplate> Cities { get; private set; }

        [SetUp]
        public void SetUpBase()
        {
            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
            PhanConfigHub.Clear();

            _lines = new();
            PhanLogHub.LogEvent += OnLog;
            PhanLogHub.BootUp();
            _lines.Clear();

            Templates = new(Name);
            Templates.Set(new TestCityTemplate { Population = TemplatePopulation });
            Templates.Set(new TestCityTemplate { Population = VariantPopulation });

            Cities = CreateCities();
        }

        [TearDown]
        public void TearDownBase()
        {
            PhanLogHub.LogEvent -= OnLog;
            PhanLogHub.ShutDown();
            PhanLogHub.Clear();
            PhanConfigHub.Clear();
        }

        private void OnLog(PhanLogLevel level, string line) => _lines.Add($"{level} {line}");

        protected PhanEntityDatabase<TestCity, TestCityTemplate> CreateCities(string content_id = null) => new(Templates, Name, content_id);

        protected TestCity AddCity(uint id = PhanData.NULL_ID)
        {
            TestCity city = new(Templates.Template);

            city.SetID(id);
            Cities.Set(city);

            return city;
        }

        protected void AddCities(int count)
        {
            for (int i = 0; i < count; i++) AddCity();
        }

        protected static MemoryStream Save<T>(PhanDatabase<T> database) where T : PhanData, new()
        {
            MemoryStream stream = new();

            Assert.That(database.Write(stream), Is.True);
            stream.Position = 0;

            return stream;
        }

        protected void ReloadCities()
        {
            using MemoryStream stream = Save(Cities);

            Cities = CreateCities();
            Assert.That(Cities.Read(stream), Is.True);
            Assert.That(stream.Position, Is.EqualTo(stream.Length));
        }

        protected void AssertNoLogs() => Assert.That(_lines, Is.Empty);

        protected void AssertLog(PhanLogLevel level, params string[] parts)
        {
            Assert.That(_lines, Has.Count.EqualTo(1));
            Assert.That(_lines[0], Does.StartWith(level.ToString()));
            foreach (string item in parts) Assert.That(_lines[0], Does.Contain(item));

            _lines.Clear();
        }
    }
}
