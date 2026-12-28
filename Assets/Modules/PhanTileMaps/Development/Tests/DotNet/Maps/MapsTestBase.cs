using NUnit.Framework;
using Phan.PhanCore.Net;
using Phan.PhanEntities.Net;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class TestMapTemplate : PhanTileMapTemplate { }

    public class TestMap : PhanTileMap
    {
        public TestMap() { }
        public TestMap(TestMapTemplate template) : base(template) { }
    }

    public class TestActor : PhanData { }

    public abstract class MapsTestBase : TileMapsTestBase
    {
        protected const uint FloraID = 2;

        protected PhanTemplateDatabase<TestMapTemplate> Museum { get; private set; }
        protected PhanTemplateDatabase<TestMapTemplate> Hotel { get; private set; }
        protected PhanTileMapDatabase<TestMap, TestMapTemplate> Maps { get; private set; }

        [SetUp]
        public void SetUpMaps()
        {
            PhanEventHub.Clear();

            Museum = new("museum");
            Museum.Set(new TestMapTemplate());
            Museum.Set(new TestMapTemplate());

            Hotel = new("hotel", "campaign.3");
            Hotel.Set(new TestMapTemplate());

            PhanTileGrid museum = Museum.Template.Grid;
            PhanTileGrid flora = Museum.Get(FloraID).Grid;

            museum.SetTiles(Tiles.Get);
            museum.AddLevel(40, 40, 2);
            museum.AddLevel(20, 20, 2);
            museum.Levels[0].SetTile(0, 1, 1, Floor);

            flora.SetBefore(museum);
            flora.Levels[0].SetTile(1, 7, 7, Wall);

            Hotel.Template.Grid.SetTiles(Tiles.Get);
            Hotel.Template.Grid.AddLevel(8, 8, 1);

            Maps = CreateMaps(Museum, Hotel);
        }

        [TearDown]
        public void TearDownMaps() => PhanEventHub.Clear();

        protected static PhanTileMapDatabase<TestMap, TestMapTemplate> CreateMaps(params PhanTemplateDatabase<TestMapTemplate>[] templates)
        {
            PhanTileMapDatabase<TestMap, TestMapTemplate> maps = new("map");

            foreach (var item in templates) maps.AddTemplates(item);

            return maps;
        }
    }
}
