using NUnit.Framework;
using Phan.PhanCore.Net;
using Phan.PhanEntities.Net;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class PhanTileMapTests : MapsTestBase
    {
        private TestMap _map;
        private TestActor _hero;
        private PhanTilePosition _door;

        [SetUp]
        public void SetUp()
        {
            _map = new(Museum.Get(FloraID));
            Maps.Set(_map);

            _hero = new();
            _door = new(_map.ID, 0, 5, 6);
        }

        [Test]
        public void NewMap_StartsWithTheCellsOfItsTemplate()
        {
            Assert.That(_map.Template, Is.SameAs(Museum.Get(FloraID)));
            Assert.That(_map.Grid.Before, Is.SameAs(Museum.Get(FloraID).Grid));
            Assert.That(_map.Grid.Levels[0].GetTile(0, 1, 1), Is.EqualTo(Floor));
            Assert.That(_map.Grid.Levels[0].GetTile(1, 7, 7), Is.EqualTo(Wall));
        }

        [Test]
        public void SetTile_ChangesOnlyThisSession()
        {
            TestMap other = new(Museum.Get(FloraID));

            _map.Grid.Levels[0].SetTile(1, 7, 7, Bridge);

            Assert.That(_map.Grid.Levels[0].GetTile(1, 7, 7), Is.EqualTo(Bridge));
            Assert.That(other.Grid.Levels[0].GetTile(1, 7, 7), Is.EqualTo(Wall));
            Assert.That(Museum.Get(FloraID).Grid.Levels[0].GetTile(1, 7, 7), Is.EqualTo(Wall));
        }

        [Test]
        public void GetOccupants_EmptyCell_ReturnsEmptyList()
        {
            Assert.That(_map.GetOccupants(_door), Is.Empty);
        }

        [Test]
        public void Enter_AddsOccupantToItsCellOnly()
        {
            TestActor thief = new();

            _map.Enter(_door, _hero);
            _map.Enter(_door, thief);

            Assert.That(_map.GetOccupants(_door), Is.EqualTo(new[] { _hero, thief }));
            Assert.That(_map.GetOccupants(_door + (1, 0)), Is.Empty);
            Assert.That(_map.GetOccupants(new(_map.ID, 1, 5, 6)), Is.Empty);
        }

        [Test]
        public void Enter_SeveralCells_CoversAllOfThem()
        {
            _map.Enter(_door, _hero);
            _map.Enter(_door + (1, 0), _hero);
            _map.Leave(_door, _hero);

            Assert.That(_map.GetOccupants(_door), Is.Empty);
            Assert.That(_map.GetOccupants(_door + (1, 0)), Is.EqualTo(new[] { _hero }));
        }

        [Test]
        public void Leave_ReturnsWhetherTheOccupantWasThere()
        {
            _map.Enter(_door, _hero);

            Assert.That(_map.Leave(_door, new TestActor()), Is.False);
            Assert.That(_map.Leave(_door + (0, 1), _hero), Is.False);
            Assert.That(_map.Leave(_door, _hero), Is.True);
            Assert.That(_map.Leave(_door, _hero), Is.False);
            Assert.That(_map.GetOccupants(_door), Is.Empty);
        }

        [Test]
        public void TemplateKey_NamesTheTemplateDatabase()
        {
            Assert.That(new TestMap().TemplateKey, Is.Empty);
            Assert.That(_map.TemplateKey, Is.EqualTo("museum.template."));
            Assert.That(new TestMap(Hotel.Template).TemplateKey, Is.EqualTo("campaign.3.hotel.template."));
        }

        [Test]
        public void Duplicate_CopiesTheTemplateButNoCells()
        {
            TestMap copy = PhanData.Duplicate(_map);

            Assert.That(copy.ID, Is.EqualTo(PhanData.NULL_ID));
            Assert.That(copy.Template, Is.SameAs(_map.Template));
            Assert.That(copy.TemplateKey, Is.EqualTo(_map.TemplateKey));
            Assert.That(copy.Grid.Levels, Is.Empty);
        }

        [Test]
        public void PhanTileChanged_ReachesSubscribers()
        {
            PhanTileChanged received = default;

            PhanEventHub.Subscribe<PhanTileChanged>(item => received = item);
            _map.Grid.Levels[0].SetTile(1, 5, 6, Bridge);
            Assert.That(received.Map, Is.Null);

            PhanEventHub.Broadcast(new PhanTileChanged { Map = _map, Position = _door });
            Assert.That(received.Map, Is.SameAs(_map));
            Assert.That(received.Position, Is.EqualTo(_door));
        }
    }
}
