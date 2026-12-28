using Phan.PhanCore.Net;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Phan.PhanTileMaps.Net
{
    public class PhanTileGrid
    {
        public const string READ_ERROR_LOG = "Tile grid could not be read completely";
        public const string WRITE_ERROR_LOG = "Tile grid could not be written";

        public PhanTileGrid(PhanTileShape shape = PhanTileShape.SQUARE)
        {
            this.Shape = shape;
            this.Levels = new();
            this.Before = null;
            this.Tiles = null;
        }

        public PhanTileShape Shape { get; protected set; }
        public List<PhanTileLevel> Levels { get; protected set; }
        public PhanTileGrid Before { get; protected set; }
        public Func<uint, PhanTile> Tiles { get; protected set; }

        #region Data

        public PhanTileLevel AddLevel(int size_x, int size_y, int tile_layer_count, int data_layer_count = 0)
        {
            PhanTileLevel level = new(this, size_x, size_y, tile_layer_count, data_layer_count);

            this.Levels.Add(level);

            return level;
        }

        public void SetShape(PhanTileShape shape)
        {
            this.Shape = shape;
        }

        public void SetTiles(Func<uint, PhanTile> tiles)
        {
            this.Tiles = tiles;
        }

        public void SetBefore(PhanTileGrid before)
        {
            this.Before = before;
            this.Shape = before.Shape;
            this.Tiles = before.Tiles;
            this.Levels.Clear();

            foreach (var level in before.Levels) this.Levels.Add(new(this, level));
        }

        public void Clear()
        {
            foreach (var level in this.Levels) level.Clear();
        }

        #endregion

        #region Read

        public bool Read(Stream stream)
        {
            try
            {
                using BinaryReader reader = new(stream, Encoding.UTF8, true);

                int count = reader.ReadInt32();

                if (this.Before == null) this.ReadLayout(reader, count);

                for (int i = 0; i < count; i++) this.Levels[i].Read(reader);
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, READ_ERROR_LOG, typeof(PhanTileGrid));

                return false;
            }

            return true;
        }

        private void ReadLayout(BinaryReader reader, int count)
        {
            this.Shape = (PhanTileShape)reader.ReadByte();
            this.Levels.Clear();

            for (int i = 0; i < count; i++)
                this.AddLevel(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        }

        #endregion

        #region Write

        public bool Write(Stream stream)
        {
            try
            {
                using BinaryWriter writer = new(stream, Encoding.UTF8, true);

                writer.Write(this.Levels.Count);

                if (this.Before == null) this.WriteLayout(writer);

                foreach (var level in this.Levels) level.Write(writer);
            }
            catch (Exception exception)
            {
                PhanLogHub.Error(exception, WRITE_ERROR_LOG, typeof(PhanTileGrid));

                return false;
            }

            return true;
        }

        private void WriteLayout(BinaryWriter writer)
        {
            writer.Write((byte)this.Shape);

            foreach (var level in this.Levels)
            {
                writer.Write(level.SizeX);
                writer.Write(level.SizeY);
                writer.Write(level.Tiles.Length);
                writer.Write(level.Data.Length);
            }
        }

        #endregion
    }
}
