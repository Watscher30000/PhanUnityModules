using NUnit.Framework;

namespace Phan.PhanEntities.Net.Tests
{
    public class PhanValueReferenceTests : EntitiesTestBase
    {
        [Test]
        public void Default_IsNull()
        {
            PhanValueReference<TestCity> reference = default;

            Assert.That(reference.ID, Is.EqualTo(PhanData.NULL_ID));
            Assert.That(reference.IsNull, Is.True);
        }

        [Test]
        public void Set_Data_HoldsDataAndID()
        {
            TestCity city = AddCity();
            PhanValueReference<TestCity> reference = new(city);

            Assert.That(reference.ID, Is.EqualTo(1));
            Assert.That(reference.Data, Is.SameAs(city));

            reference.Set((TestCity)null);

            Assert.That(reference.ID, Is.EqualTo(PhanData.NULL_ID));
            Assert.That(reference.IsNull, Is.True);
        }

        [Test]
        public void Set_ID_RemovesOldData()
        {
            PhanValueReference<TestCity> reference = new(AddCity());

            reference.Set(2);

            Assert.That(reference.ID, Is.EqualTo(2));
            Assert.That(reference.IsNull, Is.True);
        }

        [Test]
        public void Reset_KeepsTheID()
        {
            PhanValueReference<TestCity> reference = new(AddCity());

            reference.Reset();

            Assert.That(reference.ID, Is.EqualTo(1));
            Assert.That(reference.IsNull, Is.True);
        }

        [Test]
        public void TryGetReference_FillsTheReference()
        {
            TestCity city = AddCity();
            PhanValueReference<TestCity> reference = new(1);

            Assert.That(Cities.TryGetReference(ref reference, out TestCity entry), Is.True);

            Assert.That(entry, Is.SameAs(city));
            Assert.That(reference.Data, Is.SameAs(city));
        }

        [Test]
        public void TryGetReference_Missing_ReturnsFalseWithoutLog()
        {
            PhanValueReference<TestCity> reference = new(5);

            Assert.That(Cities.TryGetReference(ref reference, out TestCity entry), Is.False);

            Assert.That(entry, Is.Null);
            Assert.That(reference.ID, Is.EqualTo(5));
            AssertNoLogs();
        }

        [Test]
        public void TryGetReference_ForceLookup_SearchesAgain()
        {
            PhanValueReference<TestCity> reference = new(AddCity());
            Cities.Delete(1);
            TestCity city = AddCity();

            Cities.TryGetReference(ref reference, out TestCity entry);
            Assert.That(entry, Is.Not.SameAs(city));

            Cities.TryGetReference(ref reference, out entry, true);
            Assert.That(entry, Is.SameAs(city));
            Assert.That(reference.Data, Is.SameAs(city));
        }

        [Test]
        public void WriteRead_SavesTheIDAndFillsOnDemand()
        {
            AddCities(2);
            Cities.Get(1).Neighbour.Set(Cities.Get(2));

            ReloadCities();
            TestCity city = Cities.Get(1);

            Assert.That(city.Neighbour.ID, Is.EqualTo(2));
            Assert.That(city.Neighbour.IsNull, Is.True);
            Assert.That(Cities.TryGetReference(ref city.Neighbour, out TestCity neighbour), Is.True);
            Assert.That(neighbour, Is.SameAs(Cities.Get(2)));
            Assert.That(city.Neighbour.Data, Is.SameAs(neighbour));
        }
    }
}
