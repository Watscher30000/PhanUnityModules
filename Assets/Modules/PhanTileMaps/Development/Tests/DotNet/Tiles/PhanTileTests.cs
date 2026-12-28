using System.IO;
using NUnit.Framework;
using Phan.PhanEntities.Net;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class PhanTileTests : TileMapsTestBase
    {
        private const PhanTileFlags Flammable = (PhanTileFlags)0b0001_0000;

        [Test]
        public void NewTile_HasDefaultValues()
        {
            PhanTile tile = new();

            Assert.That(tile.Height, Is.EqualTo(0));
            Assert.That(tile.StepCost, Is.EqualTo(1));
            Assert.That(tile.Flags, Is.EqualTo(PhanTileFlags.NONE));
        }

        [Test]
        public void Has_NeedsAllGivenFlags()
        {
            PhanTile tile = new() { Flags = PhanTileFlags.BLOCKS_SIGHT | Flammable };

            Assert.That(tile.Has(PhanTileFlags.BLOCKS_SIGHT), Is.True);
            Assert.That(tile.Has(Flammable), Is.True);
            Assert.That(tile.Has(PhanTileFlags.BLOCKS_SIGHT | Flammable), Is.True);
            Assert.That(tile.Has(PhanTileFlags.ON_LIQUID), Is.False);
            Assert.That(tile.Has(PhanTileFlags.BLOCKS_SIGHT | PhanTileFlags.ON_LIQUID), Is.False);
        }

        [Test]
        public void WriteRead_KeepsAllValues()
        {
            PhanTemplateDatabase<TestTile> loaded = new("tile");
            using MemoryStream stream = new();

            Tiles.Set(new TestTile { Height = 7, StepCost = -1.5f, Flags = PhanTileFlags.ON_LIQUID | Flammable });
            Assert.That(Tiles.Write(stream), Is.True);
            stream.Position = 0;
            Assert.That(loaded.Read(stream), Is.True);

            PhanTile tile = loaded.Get(5);

            Assert.That(tile.Height, Is.EqualTo(7));
            Assert.That(tile.StepCost, Is.EqualTo(-1.5f));
            Assert.That(tile.Flags, Is.EqualTo(PhanTileFlags.ON_LIQUID | Flammable));
            AssertNoLogs();
        }

        [Test]
        public void Duplicate_CopiesAllValues()
        {
            TestTile copy = PhanData.Duplicate(new TestTile { Height = 7, StepCost = 3, Flags = Flammable });

            Assert.That(copy.ID, Is.EqualTo(PhanData.NULL_ID));
            Assert.That(copy.Height, Is.EqualTo(7));
            Assert.That(copy.StepCost, Is.EqualTo(3));
            Assert.That(copy.Flags, Is.EqualTo(Flammable));
        }
    }
}
