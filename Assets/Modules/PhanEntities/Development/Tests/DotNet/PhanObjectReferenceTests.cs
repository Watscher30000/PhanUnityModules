using System.IO;
using System.Text;
using NUnit.Framework;

namespace Phan.PhanEntities.Net.Tests
{
    public class PhanObjectReferenceTests : EntitiesTestBase
    {
        [Test]
        public void Set_SharedReference_ChangesEveryOwner()
        {
            TestCity city = AddCity();
            PhanObjectReference<TestCity> reference = new(AddCity());
            PhanObjectReference<TestCity> shared = reference;

            reference.Set(city);

            Assert.That(shared.ID, Is.EqualTo(1));
            Assert.That(shared.Data, Is.SameAs(city));
        }

        [Test]
        public void SetAndReset_ChangeTheData()
        {
            PhanObjectReference<TestCity> reference = new(AddCity());

            reference.Reset();
            Assert.That(reference.ID, Is.EqualTo(1));
            Assert.That(reference.IsNull, Is.True);

            reference.Set(2);
            Assert.That(reference.ID, Is.EqualTo(2));

            reference.Set((TestCity)null);
            Assert.That(reference.ID, Is.EqualTo(PhanData.NULL_ID));
        }

        [Test]
        public void Copy_IsASeparateLink()
        {
            TestCity city = AddCity();
            PhanObjectReference<TestCity> reference = new(city);

            PhanValueReference<TestCity> copy = reference.Copy();
            reference.Set(AddCity());

            Assert.That(copy.ID, Is.EqualTo(1));
            Assert.That(copy.Data, Is.SameAs(city));
        }

        [Test]
        public void TryGetReference_FillsTheReference()
        {
            TestCity city = AddCity();
            PhanObjectReference<TestCity> reference = new(1);

            Assert.That(Cities.TryGetReference(reference, out TestCity entry), Is.True);

            Assert.That(entry, Is.SameAs(city));
            Assert.That(reference.Data, Is.SameAs(city));
        }

        [Test]
        public void TryGetReference_NullOrMissing_ReturnsFalseWithoutLog()
        {
            Assert.That(Cities.TryGetReference(null, out TestCity entry), Is.False);
            Assert.That(entry, Is.Null);

            Assert.That(Cities.TryGetReference(new PhanObjectReference<TestCity>(5), out entry), Is.False);
            Assert.That(entry, Is.Null);
            AssertNoLogs();
        }

        [Test]
        public void TryGetReference_ForceLookup_SearchesAgain()
        {
            PhanObjectReference<TestCity> reference = new(AddCity());
            Cities.Delete(1);
            TestCity city = AddCity();

            Cities.TryGetReference(reference, out TestCity entry);
            Assert.That(entry, Is.Not.SameAs(city));

            Cities.TryGetReference(reference, out entry, true);
            Assert.That(entry, Is.SameAs(city));
            Assert.That(reference.Data, Is.SameAs(city));
        }

        [Test]
        public void WriteRead_KeepsTheID()
        {
            using MemoryStream stream = new();
            using BinaryWriter writer = new(stream, Encoding.UTF8, true);
            using BinaryReader reader = new(stream, Encoding.UTF8, true);
            PhanObjectReference<TestCity> reference = new(PhanData.NULL_ID);

            new PhanObjectReference<TestCity>(AddCity()).Write(writer);
            stream.Position = 0;
            reference.Read(reader);

            Assert.That(reference.ID, Is.EqualTo(1));
            Assert.That(reference.IsNull, Is.True);
        }
    }
}
