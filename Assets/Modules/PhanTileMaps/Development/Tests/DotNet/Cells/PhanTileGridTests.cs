using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class PhanTileGridTests : TileMapsTestBase
    {
        private PhanTileGrid _museum;
        private PhanTileGrid _flora;
        private PhanTileGrid _session;

        [SetUp]
        public void SetUp()
        {
            _museum = CreateGrid();
            _museum.SetShape(PhanTileShape.HEXAGON_FLAT);
            _museum.AddLevel(10, 10, 1);
            Scatter(_museum, 1);

            _flora = CreateNext(_museum);
            Scatter(_flora, 2);

            _session = CreateNext(_flora);
            Scatter(_session, 3);
        }

        private static void Scatter(PhanTileGrid grid, int seed)
        {
            System.Random random = new(seed);

            foreach (var level in grid.Levels)
            {
                for (int i = 0; i < 300; i++)
                {
                    int x = random.Next(level.SizeX);
                    int y = random.Next(level.SizeY);

                    level.SetGround(x, y, (byte)random.Next(256));
                    level.SetLiquid(x, y, (uint)random.Next(3), (byte)random.Next(256));

                    for (int j = 0; j < level.Tiles.Length; j++) level.SetTile(j, x, y, (uint)random.Next(65536));
                    for (int j = 0; j < level.Data.Length; j++) level.SetData(j, x, y, (byte)random.Next(3));
                }
            }
        }

        private static void AssertSame(PhanTileGrid actual, PhanTileGrid expected)
        {
            Assert.That(actual.Shape, Is.EqualTo(expected.Shape));
            Assert.That(actual.Levels, Has.Count.EqualTo(expected.Levels.Count));

            for (int i = 0; i < expected.Levels.Count; i++)
            {
                PhanTileLevel a = actual.Levels[i];
                PhanTileLevel b = expected.Levels[i];

                Assert.That((a.SizeX, a.SizeY, a.Tiles.Length, a.Data.Length), Is.EqualTo((b.SizeX, b.SizeY, b.Tiles.Length, b.Data.Length)));

                for (int y = 0; y < b.SizeY; y++)
                {
                    for (int x = 0; x < b.SizeX; x++)
                    {
                        bool same = (a.GetGround(x, y) == b.GetGround(x, y)
                            && a.GetLiquid(x, y) == b.GetLiquid(x, y)
                            && a.GetSurface(x, y) == b.GetSurface(x, y));

                        for (int j = 0; j < b.Tiles.Length; j++) same &= (a.GetTile(j, x, y) == b.GetTile(j, x, y));
                        for (int j = 0; j < b.Data.Length; j++) same &= (a.GetData(j, x, y) == b.GetData(j, x, y));

                        if (!same) Assert.Fail($"Level {i}, cell {x}, {y} is different");
                    }
                }
            }
        }

        [Test]
        public void SetBefore_TakesOverShapeTilesAndLevels()
        {
            PhanTileGrid grid = CreateNext(_museum);

            Assert.That(grid.Tiles, Is.SameAs(_museum.Tiles));
            Assert.That(grid.Before, Is.SameAs(_museum));
            AssertSame(grid, _museum);
        }

        [Test]
        public void SetTiles_AcceptsTheProjectsTileClass()
        {
            Assert.That(_session.Tiles(Wall), Is.SameAs(Tiles.Get(Wall)));
        }

        [Test]
        public void WriteRead_AllThreeSteps_KeepEveryCell()
        {
            PhanTileGrid museum = Load(Save(_museum));
            PhanTileGrid flora = Load(Save(_flora), museum);
            PhanTileGrid session = Load(Save(_session), flora);

            AssertSame(museum, _museum);
            AssertSame(flora, _flora);
            AssertSame(session, _session);
            AssertNoLogs();
        }

        [Test]
        public void Changes_DoNotReachTheStepBefore()
        {
            uint tile = _museum.Levels[0].GetTile(0, 3, 3);

            _session.Levels[0].SetTile(0, 3, 3, 1234);

            Assert.That(_flora.Levels[0].GetTile(0, 3, 3), Is.Not.EqualTo(1234));
            Assert.That(_museum.Levels[0].GetTile(0, 3, 3), Is.EqualTo(tile));
        }

        [Test]
        public void Clear_ResetsTheSessionToTheVariant()
        {
            _session.Clear();

            AssertSame(_session, _flora);
        }

        [Test]
        public void Read_ReplacesTheChangesBefore()
        {
            using MemoryStream stream = Save(CreateNext(_flora));

            Assert.That(_session.Read(stream), Is.True);

            AssertSame(_session, _flora);
        }

        [Test]
        public void Write_TwoSessionsOfOneMap_AreIndependent()
        {
            PhanTileGrid other = CreateNext(_flora);
            other.Levels[0].SetTile(0, 1, 1, 77);

            AssertSame(Load(Save(_session), _flora), _session);
            AssertSame(Load(Save(other), _flora), other);
        }

        [Test]
        public void HotEdit_SessionSavedBeforeTheEdit_GetsTheFix()
        {
            PhanTileGrid house = CreateGrid();
            PhanTileGrid session = CreateNext(house);
            session.Levels[0].SetTile(0, 5, 5, Wall);
            using MemoryStream stream = Save(session);

            house.Levels[0].SetTile(0, 6, 6, Floor);
            house.Levels[0].SetTile(1, 6, 6, Floor);

            Assert.That(session.Levels[0].GetTile(1, 6, 6), Is.EqualTo(Floor));
            Assert.That(session.Levels[0].GetTile(0, 6, 6), Is.EqualTo(0));
            Assert.That(Load(stream, house).Levels[0].GetTile(0, 6, 6), Is.EqualTo(Floor));
        }

        [Test]
        public void Read_TemplateGotMoreLevelsAndLayers_OldSessionStillLoads()
        {
            PhanTileGrid session = CreateNext(CreateGrid(40, 40, 1, 1));
            session.Levels[0].SetData(0, 2, 2, 5);
            using MemoryStream stream = Save(session);

            PhanTileGrid bigger = CreateGrid(40, 40, 2, 3);
            bigger.AddLevel(8, 8, 1);
            PhanTileGrid loaded = Load(stream, bigger);

            Assert.That(loaded.Levels, Has.Count.EqualTo(2));
            Assert.That(loaded.Levels[0].GetData(0, 2, 2), Is.EqualTo(5));
        }

        [Test]
        public void Read_CutFile_ReturnsFalseAndLogs()
        {
            byte[] bytes = Save(_session).ToArray();
            using MemoryStream stream = new(bytes, 0, bytes.Length / 2);

            Assert.That(CreateNext(_flora).Read(stream), Is.False);
            AssertLog(PhanLogLevel.ERROR, PhanTileGrid.READ_ERROR_LOG);
        }

        [Test]
        public void Write_ClosedStream_ReturnsFalseAndLogs()
        {
            MemoryStream stream = new();
            stream.Dispose();

            Assert.That(_session.Write(stream), Is.False);
            AssertLog(PhanLogLevel.ERROR, PhanTileGrid.WRITE_ERROR_LOG);
        }
    }
}
