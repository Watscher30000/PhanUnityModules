using System.IO;
using NUnit.Framework;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class PhanTileLayerTests
    {
        private const int DoorCell = 660;

        private static byte[] Write(PhanTileLayer<ushort> layer)
        {
            using MemoryStream stream = new();
            using BinaryWriter writer = new(stream);

            layer.Write(writer, (target, value) => target.Write(value));
            writer.Flush();

            return stream.ToArray();
        }

        private static PhanTileLayer<ushort> Read(byte[] bytes, int chunk_count, PhanTileLayer<ushort> before = null)
        {
            using BinaryReader reader = new(new MemoryStream(bytes));
            PhanTileLayer<ushort> layer = new(chunk_count, before);

            layer.Read(reader, source => source.ReadUInt16());
            Assert.That(reader.BaseStream.Position, Is.EqualTo(bytes.Length));

            return layer;
        }

        [Test]
        public void Get_UnusedChunk_ReturnsZero()
        {
            PhanTileLayer<ushort> layer = new(2);

            Assert.That(layer.Get(1, 5), Is.EqualTo(0));
            Assert.That(layer.GetValues(1), Is.Null);
        }

        [Test]
        public void Set_ReturnsWhetherTheValueChanged()
        {
            PhanTileLayer<ushort> layer = new(2);

            Assert.That(layer.Set(1, 5, 0), Is.False);
            Assert.That(layer.Chunks[1], Is.Null);
            Assert.That(layer.Set(1, 5, 9), Is.True);
            Assert.That(layer.Set(1, 5, 9), Is.False);
            Assert.That(layer.Get(1, 5), Is.EqualTo(9));
            Assert.That(layer.Chunks[0], Is.Null);
        }

        [Test]
        public void Set_WithBefore_CopiesOnlyTheChangedChunk()
        {
            PhanTileLayer<ushort> before = new(2);
            before.Set(0, 1, 7);
            before.Set(1, 1, 8);
            PhanTileLayer<ushort> layer = new(2, before);

            Assert.That(layer.GetValues(0), Is.SameAs(before.Chunks[0]));

            layer.Set(0, 2, 9);

            Assert.That(layer.Get(0, 1), Is.EqualTo(7));
            Assert.That(layer.Get(0, 2), Is.EqualTo(9));
            Assert.That(before.Get(0, 2), Is.EqualTo(0));
            Assert.That(layer.Chunks[1], Is.Null);
            Assert.That(layer.Get(1, 1), Is.EqualTo(8));
        }

        [Test]
        public void Clear_ReturnsToTheStepBefore()
        {
            PhanTileLayer<ushort> before = new(1);
            before.Set(0, 1, 7);
            PhanTileLayer<ushort> layer = new(1, before);
            layer.Set(0, 1, 9);

            layer.Clear();

            Assert.That(layer.Get(0, 1), Is.EqualTo(7));
        }

        [Test]
        public void Write_OneChangedCell_WritesThreeRuns()
        {
            PhanTileLayer<ushort> before = new(3);
            before.Set(2, DoorCell, 7);
            PhanTileLayer<ushort> layer = new(3, before);
            layer.Set(2, DoorCell, 9);

            Assert.That(Write(layer), Is.EqualTo(new byte[]
            {
                1, 0, 0, 0,
                2, 0, 0, 0,
                0x94, 0x02,
                0x01, 0x80, 9, 0,
                0x6B, 0x01
            }));
        }

        [Test]
        public void Write_WholeChunkWithOneValue_WritesOneRun()
        {
            PhanTileLayer<ushort> layer = new(1);

            for (int i = 0; i < PhanTileLevel.CHUNK_CELL_COUNT; i++) layer.Set(0, i, 3);

            byte[] bytes = Write(layer);

            Assert.That(bytes, Has.Length.EqualTo(12));
            Assert.That(Read(bytes, 1).Chunks[0], Is.EqualTo(layer.Chunks[0]));
        }

        [Test]
        public void WriteRead_AllCellsDifferent_KeepsValues()
        {
            PhanTileLayer<ushort> layer = new(1);

            for (int i = 0; i < PhanTileLevel.CHUNK_CELL_COUNT; i++) layer.Set(0, i, (ushort)(ushort.MaxValue - i));

            Assert.That(Read(Write(layer), 1).Chunks[0], Is.EqualTo(layer.Chunks[0]));
        }

        [Test]
        public void WriteRead_ErasedCell_StaysErased()
        {
            PhanTileLayer<ushort> before = new(1);
            before.Set(0, 5, 7);
            PhanTileLayer<ushort> layer = new(1, before);
            layer.Set(0, 5, 0);

            Assert.That(Read(Write(layer), 1, before).Get(0, 5), Is.EqualTo(0));
        }

        [Test]
        public void Read_UnchangedCells_FollowTheStepBefore()
        {
            PhanTileLayer<ushort> before = new(1);
            PhanTileLayer<ushort> layer = new(1, before);
            layer.Set(0, 5, 7);
            layer.Set(0, 6, 7);
            layer.Set(0, 6, 0);
            byte[] bytes = Write(layer);

            before.Set(0, 6, 4);
            before.Set(0, 8, 3);
            PhanTileLayer<ushort> loaded = Read(bytes, 1, before);

            Assert.That(loaded.Get(0, 5), Is.EqualTo(7));
            Assert.That(loaded.Get(0, 6), Is.EqualTo(4));
            Assert.That(loaded.Get(0, 8), Is.EqualTo(3));
        }
    }
}
