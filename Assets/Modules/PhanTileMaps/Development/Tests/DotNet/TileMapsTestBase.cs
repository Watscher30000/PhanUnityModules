using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Phan.PhanCore.Net;
using Phan.PhanEntities.Net;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class TestTile : PhanTile
    {
        public int Damage;
    }

    public abstract class TileMapsTestBase
    {
        protected const uint Floor = 1;
        protected const uint Wall = 2;
        protected const uint Bridge = 3;
        protected const uint Water = 4;
        protected const byte WallHeight = 5;

        private List<string> _lines;

        protected PhanTemplateDatabase<TestTile> Tiles { get; private set; }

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

            Tiles = new("tile");
            Tiles.Set(new TestTile());
            Tiles.Set(new TestTile { Height = WallHeight, Flags = PhanTileFlags.BLOCKS_SIGHT });
            Tiles.Set(new TestTile { Height = 1, Flags = PhanTileFlags.ON_LIQUID });
            Tiles.Set(new TestTile());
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

        protected PhanTileGrid CreateGrid(int size_x = 70, int size_y = 45, int tile_layers = 2, int data_layers = 1)
        {
            PhanTileGrid grid = new();

            grid.SetTiles(Tiles.Get);
            grid.AddLevel(size_x, size_y, tile_layers, data_layers);

            return grid;
        }

        protected static PhanTileGrid CreateNext(PhanTileGrid before)
        {
            PhanTileGrid grid = new();

            grid.SetBefore(before);

            return grid;
        }

        protected static MemoryStream Save(PhanTileGrid grid)
        {
            MemoryStream stream = new();

            Assert.That(grid.Write(stream), Is.True);
            stream.Position = 0;

            return stream;
        }

        protected static PhanTileGrid Load(MemoryStream stream, PhanTileGrid before = null)
        {
            PhanTileGrid grid = (before == null ? new() : CreateNext(before));

            Assert.That(grid.Read(stream), Is.True);
            Assert.That(stream.Position, Is.EqualTo(stream.Length));

            return grid;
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
