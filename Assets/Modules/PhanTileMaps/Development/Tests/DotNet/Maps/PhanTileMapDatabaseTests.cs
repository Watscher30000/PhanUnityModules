using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;
using Phan.PhanEntities.Net;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class PhanTileMapDatabaseTests : MapsTestBase
    {
        private static MemoryStream Save(PhanTileMapDatabase<TestMap, TestMapTemplate> maps)
        {
            MemoryStream stream = new();

            Assert.That(maps.Write(stream), Is.True);
            stream.Position = 0;

            return stream;
        }

        [Test]
        public void Set_NumbersMapsOfAllDirectoriesTogether()
        {
            TestMap flora = new(Museum.Get(FloraID));
            TestMap hotel = new(Hotel.Template);

            Maps.Set(flora);
            Maps.Set(hotel);

            Assert.That((flora.ID, hotel.ID), Is.EqualTo((1u, 2u)));
            Assert.That(hotel.LocKey, Is.EqualTo("map.2"));
            AssertNoLogs();
        }

        [Test]
        public void Set_Null_ReturnsFalse()
        {
            Assert.That(Maps.Set(null), Is.False);
        }

        [Test]
        public void WriteRead_LinksMapsToTheirDirectory()
        {
            Maps.Set(new TestMap(Museum.Get(FloraID)));
            Maps.Set(new TestMap(Hotel.Template));

            PhanTileMapDatabase<TestMap, TestMapTemplate> loaded = CreateMaps(Museum, Hotel);

            Assert.That(loaded.Read(Save(Maps)), Is.True);
            Assert.That(loaded.Get(1).Template, Is.SameAs(Museum.Get(FloraID)));
            Assert.That(loaded.Get(2).Template, Is.SameAs(Hotel.Template));
            AssertNoLogs();
        }

        [Test]
        public void WriteRead_WithGrid_RestoresTheSession()
        {
            TestMap map = new(Museum.Get(FloraID));

            Maps.Set(map);
            map.Grid.Levels[0].SetTile(1, 7, 7, Bridge);

            PhanTileMapDatabase<TestMap, TestMapTemplate> loaded = CreateMaps(Museum, Hotel);
            loaded.Read(Save(Maps));

            TestMap session = loaded.Get(1);
            session.Grid.SetBefore(session.Template.Grid);

            Assert.That(session.Grid.Read(Save(map.Grid)), Is.True);
            Assert.That(session.Grid.Levels[0].GetTile(1, 7, 7), Is.EqualTo(Bridge));

            session.Grid.Clear();
            Assert.That(session.Grid.Levels[0].GetTile(1, 7, 7), Is.EqualTo(Wall));
        }

        [Test]
        public void Read_MissingVariant_UsesTheDefaultTemplate()
        {
            Maps.Set(new TestMap(Museum.Get(FloraID)));

            using MemoryStream stream = Save(Maps);
            PhanTileMapDatabase<TestMap, TestMapTemplate> loaded = CreateMaps(Museum, Hotel);

            Museum.Delete(FloraID);

            Assert.That(loaded.Read(stream), Is.True);
            Assert.That(loaded.Get(1).Template, Is.SameAs(Museum.Template));
            AssertLog(PhanLogLevel.WARNING, "map.1", "museum.template.2");
        }

        [Test]
        public void Read_MissingDirectory_KeepsTheKeyWithoutTemplate()
        {
            Maps.Set(new TestMap(Hotel.Template));

            PhanTileMapDatabase<TestMap, TestMapTemplate> loaded = CreateMaps(Museum);

            Assert.That(loaded.Read(Save(Maps)), Is.True);
            Assert.That(loaded.Get(1).Template, Is.Null);
            Assert.That(loaded.Get(1).TemplateID, Is.EqualTo(1));
            Assert.That(loaded.Get(1).TemplateKey, Is.EqualTo("campaign.3.hotel.template."));
            AssertLog(PhanLogLevel.ERROR, "map.1", "campaign.3.hotel.template.");
        }

        [Test]
        public void Write_MissingDirectory_LinksAgainOnceItIsBack()
        {
            Maps.Set(new TestMap(Hotel.Template));

            PhanTileMapDatabase<TestMap, TestMapTemplate> without = CreateMaps(Museum);
            PhanTileMapDatabase<TestMap, TestMapTemplate> with = CreateMaps(Museum, Hotel);

            without.Read(Save(Maps));
            with.Read(Save(without));

            Assert.That(with.Get(1).Template, Is.SameAs(Hotel.Template));
        }

        [Test]
        public void AddTemplates_SameKey_ReplacesTheDatabase()
        {
            PhanTemplateDatabase<TestMapTemplate> museum = new("museum");

            Maps.AddTemplates(museum);

            Assert.That(Maps.TemplateDict, Has.Count.EqualTo(2));
            Assert.That(Maps.TemplateDict["museum.template."], Is.SameAs(museum));
        }
    }
}
