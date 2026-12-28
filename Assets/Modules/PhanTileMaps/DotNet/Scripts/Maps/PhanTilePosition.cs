using System;
using System.IO;

namespace Phan.PhanTileMaps.Net
{
    public struct PhanTilePosition : IEquatable<PhanTilePosition>
    {
        public uint MapID;
        public int Level;
        public int X;
        public int Y;

        public PhanTilePosition(uint map_id, int level, int x, int y)
        {
            this.MapID = map_id;
            this.Level = level;
            this.X = x;
            this.Y = y;
        }

        public (int x, int y) Cell => (this.X, this.Y);

        public void Read(BinaryReader reader)
        {
            this.MapID = reader.ReadUInt32();
            this.Level = reader.ReadInt32();
            this.X = reader.ReadInt32();
            this.Y = reader.ReadInt32();
        }

        public void Write(BinaryWriter writer)
        {
            writer.Write(this.MapID);
            writer.Write(this.Level);
            writer.Write(this.X);
            writer.Write(this.Y);
        }

        public bool Equals(PhanTilePosition other)
            => (this.MapID == other.MapID && this.Level == other.Level && this.X == other.X && this.Y == other.Y);

        public override bool Equals(object other) => (other is PhanTilePosition position && this.Equals(position));

        public override int GetHashCode() => HashCode.Combine(this.MapID, this.Level, this.X, this.Y);

        public static PhanTilePosition operator +(PhanTilePosition position, (int x, int y) offset)
            => new(position.MapID, position.Level, position.X + offset.x, position.Y + offset.y);

        public static PhanTilePosition operator -(PhanTilePosition position, (int x, int y) offset)
            => new(position.MapID, position.Level, position.X - offset.x, position.Y - offset.y);

        public static (int x, int y) operator -(PhanTilePosition a, PhanTilePosition b) => (a.X - b.X, a.Y - b.Y);

        public static bool operator ==(PhanTilePosition a, PhanTilePosition b) => a.Equals(b);
        public static bool operator !=(PhanTilePosition a, PhanTilePosition b) => !a.Equals(b);
    }
}
