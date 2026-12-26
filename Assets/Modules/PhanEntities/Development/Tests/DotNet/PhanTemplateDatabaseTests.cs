using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanEntities.Net.Tests
{
    public class PhanTemplateDatabaseTests : EntitiesTestBase
    {
        [Test]
        public void Template_IsTheFirstEntry()
        {
            Assert.That(Templates.Template, Is.SameAs(Templates.Get(PhanData.FIRST_ID)));
            Assert.That(Templates.Template.LocKey, Is.EqualTo("city.template.1"));
            Assert.That(Templates.Get(2).LocKey, Is.EqualTo("city.template.2"));
        }

        [Test]
        public void Template_EmptyDatabase_ReturnsNullAndLogs()
        {
            Templates.Clear();

            Assert.That(Templates.Template, Is.Null);
            AssertLog(PhanLogLevel.ERROR, "Entry(city.template.1)");
        }

        [Test]
        public void Duplicate_MakesVariantWithItsOwnValues()
        {
            TestCityTemplate variant = PhanData.Duplicate(Templates.Template);

            Assert.That(variant.ID, Is.EqualTo(PhanData.NULL_ID));
            Assert.That(variant.Database, Is.Null);
            Assert.That(variant.Population, Is.EqualTo(TemplatePopulation));

            Templates.Set(variant);
            variant.Population = 1;

            Assert.That(variant.ID, Is.EqualTo(3));
            Assert.That(Templates.Template.Population, Is.EqualTo(TemplatePopulation));
        }

        [Test]
        public void WriteRead_KeepsTemplateAndVariants()
        {
            PhanTemplateDatabase<TestCityTemplate> templates = new(Name);
            using MemoryStream stream = Save(Templates);

            Assert.That(templates.Read(stream), Is.True);

            Assert.That(templates.DataDict, Has.Count.EqualTo(2));
            Assert.That(templates.Template.Population, Is.EqualTo(TemplatePopulation));
            Assert.That(templates.Get(2).Population, Is.EqualTo(VariantPopulation));
            Assert.That(templates.Get(2).LocKey, Is.EqualTo("city.template.2"));
            AssertNoLogs();
        }
    }
}
