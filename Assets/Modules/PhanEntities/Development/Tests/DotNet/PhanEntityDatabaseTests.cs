using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanEntities.Net.Tests
{
    public class PhanEntityDatabaseTests : EntitiesTestBase
    {
        private TestCity AddVariantCity()
        {
            TestCity city = new(Templates.Get(2));

            Cities.Set(city);

            return city;
        }

        #region Template

        [Test]
        public void Constructor_LinksTheTemplate()
        {
            TestCity city = new(Templates.Get(2));

            Assert.That(city.Template, Is.SameAs(Templates.Get(2)));
            Assert.That(city.TemplateID, Is.EqualTo(2));
            Assert.That(city.Population, Is.EqualTo(VariantPopulation));
        }

        [Test]
        public void SetTemplate_Null_ResetsTemplate()
        {
            TestCity city = new(Templates.Template);

            city.SetTemplate(null);

            Assert.That(city.Template, Is.Null);
            Assert.That(city.TemplateID, Is.EqualTo(PhanData.NULL_ID));
        }

        [Test]
        public void WriteRead_LinksTheSameTemplateObjects()
        {
            AddCity();
            AddVariantCity();

            ReloadCities();

            Assert.That(Cities.Get(1).Template, Is.SameAs(Templates.Template));
            Assert.That(Cities.Get(2).Template, Is.SameAs(Templates.Get(2)));
            AssertNoLogs();
        }

        [Test]
        public void WriteRead_MissingVariant_UsesDefaultTemplateAndWarns()
        {
            TestCity city = AddVariantCity();
            city.Population = 42;
            Templates.Delete(2);

            ReloadCities();

            Assert.That(Cities.Get(1).Template, Is.SameAs(Templates.Template));
            Assert.That(Cities.Get(1).TemplateID, Is.EqualTo(PhanData.FIRST_ID));
            Assert.That(Cities.Get(1).Population, Is.EqualTo(42));
            AssertLog(PhanLogLevel.WARNING, "Entry(city.1)", "Template(2)");
        }

        #endregion

        #region Duplicate

        [Test]
        public void Duplicate_CopiesValuesAndTemplateButNotTheID()
        {
            TestCity city = AddVariantCity();
            city.Population = 42;

            TestCity copy = PhanData.Duplicate(city);

            Assert.That(copy.ID, Is.EqualTo(PhanData.NULL_ID));
            Assert.That(copy.Database, Is.Null);
            Assert.That(copy.Population, Is.EqualTo(42));
            Assert.That(copy.Template, Is.SameAs(city.Template));
            Assert.That(copy.TemplateID, Is.EqualTo(2));
        }

        [Test]
        public void Duplicate_Set_KeepsTheOriginal()
        {
            TestCity city = AddCity();
            TestCity copy = PhanData.Duplicate(city);

            Cities.Set(copy);

            Assert.That(copy.ID, Is.EqualTo(2));
            Assert.That(Cities.Get(1), Is.SameAs(city));
            AssertNoLogs();
        }

        [Test]
        public void Duplicate_SetTemplate_ChangesOnlyTheCopy()
        {
            TestCity city = AddCity();
            TestCity copy = PhanData.Duplicate(city);

            copy.SetTemplate(Templates.Get(2));

            Assert.That(copy.TemplateID, Is.EqualTo(2));
            Assert.That(city.TemplateID, Is.EqualTo(PhanData.FIRST_ID));
            Assert.That(city.Template, Is.SameAs(Templates.Template));
        }

        [Test]
        public void Duplicate_Preset_CreatesEntityInOtherDatabase()
        {
            PhanEntityDatabase<TestCity, TestCityTemplate> presets = CreateCities("map.5");
            TestCity preset = new(Templates.Get(2)) { Population = 42 };
            presets.Set(preset);
            AddCity();

            TestCity city = PhanData.Duplicate(preset);
            Cities.Set(city);

            Assert.That(city.LocKey, Is.EqualTo("city.2"));
            Assert.That(city.Population, Is.EqualTo(42));
            Assert.That(city.Template, Is.SameAs(Templates.Get(2)));
            Assert.That(preset.LocKey, Is.EqualTo("map.5.city.1"));
        }

        #endregion
    }
}
