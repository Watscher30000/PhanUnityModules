using System.Collections.Generic;
using System.IO;
using NUnit.Framework;

namespace Phan.PhanTileMaps.Net.Tests
{
    public class PhanTilePositionTests
    {
        private static readonly PhanTilePosition Position = new(7, 2, 12, 40);

        [Test]
        public void Add_MovesOnlyTheCell()
        {
            Assert.That(Position + (3, -5), Is.EqualTo(new PhanTilePosition(7, 2, 15, 35)));
        }

        [Test]
        public void Subtract_MovesOnlyTheCell()
        {
            Assert.That(Position - (3, -5), Is.EqualTo(new PhanTilePosition(7, 2, 9, 45)));
        }

        [Test]
        public void AddAssign_ChangesThePosition()
        {
            PhanTilePosition position = Position;

            position += (1, 0);
            position -= (0, 1);

            Assert.That(position, Is.EqualTo(new PhanTilePosition(7, 2, 13, 39)));
            Assert.That(Position, Is.EqualTo(new PhanTilePosition(7, 2, 12, 40)));
        }

        [Test]
        public void SubtractPosition_ReturnsTheOffset()
        {
            PhanTilePosition target = new(7, 2, 10, 43);

            Assert.That(target - Position, Is.EqualTo((-2, 3)));
            Assert.That(Position + (target - Position), Is.EqualTo(target));
        }

        [Test]
        public void Cell_IsTheCellWithoutMapAndLevel()
        {
            Assert.That(Position.Cell, Is.EqualTo((12, 40)));
        }

        [Test]
        public void Equals_ComparesAllValues()
        {
            Assert.That(Position == new PhanTilePosition(7, 2, 12, 40), Is.True);
            Assert.That(Position != new PhanTilePosition(8, 2, 12, 40), Is.True);
            Assert.That(Position != new PhanTilePosition(7, 3, 12, 40), Is.True);
            Assert.That(Position != new PhanTilePosition(7, 2, 13, 40), Is.True);
            Assert.That(Position != new PhanTilePosition(7, 2, 12, 41), Is.True);
            Assert.That(Position.Equals((object)new PhanTilePosition(7, 2, 12, 40)), Is.True);
            Assert.That(Position.Equals("7"), Is.False);
        }

        [Test]
        public void Position_WorksAsKey()
        {
            Dictionary<PhanTilePosition, string> names = new() { [Position] = "exit" };

            Assert.That(names[new PhanTilePosition(7, 2, 12, 40)], Is.EqualTo("exit"));
            Assert.That(names.ContainsKey(new PhanTilePosition(7, 2, 40, 12)), Is.False);
        }

        [Test]
        public void WriteRead_KeepsAllValues()
        {
            using MemoryStream stream = new();
            PhanTilePosition loaded = default;

            Position.Write(new BinaryWriter(stream));
            stream.Position = 0;
            loaded.Read(new BinaryReader(stream));

            Assert.That(loaded, Is.EqualTo(Position));
            Assert.That(stream.Length, Is.EqualTo(16));
        }
    }
}
