using Phan.PhanEntities.Net;
using System;
using System.IO;

namespace Phan.PhanTileMaps.Net
{
    public class PhanTileLevel
    {
        public const int CHUNK_SIZE = 32;
        public const int CHUNK_CELL_COUNT = CHUNK_SIZE * CHUNK_SIZE;

        public PhanTileLevel(PhanTileGrid grid, int size_x, int size_y, int tile_layer_count, int data_layer_count, PhanTileLevel before = null)
        {
            this.Grid = grid;
            this.Before = before;
            this.SizeX = size_x;
            this.SizeY = size_y;
            this.ChunkCountX = (size_x + CHUNK_SIZE - 1) / CHUNK_SIZE;
            this.ChunkCountY = (size_y + CHUNK_SIZE - 1) / CHUNK_SIZE;

            int chunk_count = this.ChunkCountX * this.ChunkCountY;

            this.Ground = new(chunk_count, before?.Ground);
            this.Liquid = new(chunk_count, before?.Liquid);
            this.Surface = new(chunk_count, before?.Surface);
            this.Tiles = new PhanTileLayer<ushort>[tile_layer_count];
            this.Data = new PhanTileLayer<byte>[data_layer_count];

            for (int i = 0; i < tile_layer_count; i++) this.Tiles[i] = new(chunk_count, before?.Tiles[i]);
            for (int i = 0; i < data_layer_count; i++) this.Data[i] = new(chunk_count, before?.Data[i]);

            this.MeshVersions = new uint[chunk_count];
            this.DataVersions = new uint[chunk_count];
        }

        public PhanTileLevel(PhanTileGrid grid, PhanTileLevel before)
            : this(grid, before.SizeX, before.SizeY, before.Tiles.Length, before.Data.Length, before) { }

        public PhanTileGrid Grid { get; protected set; }
        public PhanTileLevel Before { get; protected set; }

        public int SizeX { get; protected set; }
        public int SizeY { get; protected set; }
        public int ChunkCountX { get; protected set; }
        public int ChunkCountY { get; protected set; }

        public PhanTileLayer<byte> Ground { get; protected set; }
        public PhanTileLayer<ushort> Liquid { get; protected set; }
        public PhanTileLayer<byte> Surface { get; protected set; }
        public PhanTileLayer<ushort>[] Tiles { get; protected set; }
        public PhanTileLayer<byte>[] Data { get; protected set; }

        protected uint[] MeshVersions { get; set; }
        protected uint[] DataVersions { get; set; }

        #region Cells

        public bool Contains(int x, int y) => (x >= 0 && y >= 0 && x < this.SizeX && y < this.SizeY);

        public uint GetTile(int layer, int x, int y) => this.Tiles[layer].Get(this.GetChunk(x, y), GetCell(x, y));

        public void SetTile(int layer, int x, int y, uint tile_id)
        {
            if (this.Tiles[layer].Set(this.GetChunk(x, y), GetCell(x, y), (ushort)tile_id)) this.MarkMesh(x, y);
        }

        public byte GetGround(int x, int y) => this.Ground.Get(this.GetChunk(x, y), GetCell(x, y));

        public void SetGround(int x, int y, byte height)
        {
            if (this.Ground.Set(this.GetChunk(x, y), GetCell(x, y), height)) this.MarkMesh(x, y);
        }

        public uint GetLiquid(int x, int y) => this.Liquid.Get(this.GetChunk(x, y), GetCell(x, y));

        public byte GetSurface(int x, int y) => this.Surface.Get(this.GetChunk(x, y), GetCell(x, y));

        public void SetLiquid(int x, int y, uint tile_id, byte surface)
        {
            int chunk = this.GetChunk(x, y);
            int cell = GetCell(x, y);

            if (this.Liquid.Set(chunk, cell, (ushort)tile_id) | this.Surface.Set(chunk, cell, surface)) this.MarkMesh(x, y);
        }

        public byte GetData(int layer, int x, int y) => this.Data[layer].Get(this.GetChunk(x, y), GetCell(x, y));

        public void SetData(int layer, int x, int y, byte value)
        {
            int chunk = this.GetChunk(x, y);

            if (this.Data[layer].Set(chunk, GetCell(x, y), value)) this.DataVersions[chunk]++;
        }

        #endregion

        #region Height

        public int GetDepth(int x, int y)
        {
            if (this.GetLiquid(x, y) == PhanData.NULL_ID) return 0;

            return Math.Max(0, this.GetSurface(x, y) - this.GetGround(x, y));
        }

        public int GetHeight(int x, int y) => this.GetHeight(x, y, true);

        private int GetHeight(int x, int y, bool on_liquid)
        {
            int height = this.GetGround(x, y);

            for (int i = 0; i < this.Tiles.Length; i++)
            {
                PhanTile tile = this.FindTile(this.GetTile(i, x, y));

                if (tile == null) continue;

                if (tile.Has(PhanTileFlags.ON_LIQUID))
                {
                    if (!on_liquid) continue;

                    height = Math.Max(height, this.GetSurface(x, y));
                }

                height += tile.Height;
            }

            return height;
        }

        #endregion

        #region Rules

        public bool BlocksSight(int x, int y)
        {
            for (int i = 0; i < this.Tiles.Length; i++)
            {
                PhanTile tile = this.FindTile(this.GetTile(i, x, y));

                if (tile != null && tile.Has(PhanTileFlags.BLOCKS_SIGHT)) return true;
            }

            return false;
        }

        public float GetStepCost(int x, int y)
        {
            float cost = -1;
            bool on_liquid = false;

            for (int i = 0; i < this.Tiles.Length; i++)
            {
                PhanTile tile = this.FindTile(this.GetTile(i, x, y));

                if (tile == null) continue;

                cost = tile.StepCost;
                on_liquid |= tile.Has(PhanTileFlags.ON_LIQUID);

                if (cost < 0) return cost;
            }

            if (on_liquid || this.GetDepth(x, y) == 0) return cost;

            return this.FindTile(this.GetLiquid(x, y)).StepCost;
        }

        #endregion

        #region Liquid

        public void Fill(int x, int y, uint tile_id, byte surface)
        {
            byte new_surface = (tile_id == PhanData.NULL_ID ? (byte)0 : surface);

            foreach (var cell in PhanTileSearch.GetConnected(this, (x, y), (cell_x, cell_y) => (this.GetHeight(cell_x, cell_y, false) >= surface), false))
                this.SetLiquid(cell.x, cell.y, tile_id, new_surface);
        }

        #endregion

        #region Chunks

        public int GetChunk(int x, int y) => ((y / CHUNK_SIZE) * this.ChunkCountX + (x / CHUNK_SIZE));

        public static int GetCell(int x, int y) => ((y % CHUNK_SIZE) * CHUNK_SIZE + (x % CHUNK_SIZE));

        public uint GetMeshVersion(int chunk) => (this.MeshVersions[chunk] + (this.Before?.GetMeshVersion(chunk) ?? 0));

        public uint GetDataVersion(int chunk) => (this.DataVersions[chunk] + (this.Before?.GetDataVersion(chunk) ?? 0));

        private PhanTile FindTile(uint tile_id) => (tile_id == PhanData.NULL_ID ? null : this.Grid.Tiles(tile_id));

        private void MarkMesh(int x, int y)
        {
            int end_x = Math.Min(x + 1, this.SizeX - 1) / CHUNK_SIZE;
            int end_y = Math.Min(y + 1, this.SizeY - 1) / CHUNK_SIZE;

            for (int chunk_y = Math.Max(y - 1, 0) / CHUNK_SIZE; chunk_y <= end_y; chunk_y++)
                for (int chunk_x = Math.Max(x - 1, 0) / CHUNK_SIZE; chunk_x <= end_x; chunk_x++)
                    this.MeshVersions[chunk_y * this.ChunkCountX + chunk_x]++;
        }

        private void MarkAll()
        {
            for (int i = 0; i < this.MeshVersions.Length; i++)
            {
                this.MeshVersions[i]++;
                this.DataVersions[i]++;
            }
        }

        #endregion

        #region Read & Write

        public void Clear()
        {
            this.Ground.Clear();
            this.Liquid.Clear();
            this.Surface.Clear();

            foreach (var layer in this.Tiles) layer.Clear();
            foreach (var layer in this.Data) layer.Clear();

            this.MarkAll();
        }

        public void Read(BinaryReader reader)
        {
            this.Clear();

            this.Ground.Read(reader, ReadByte);
            this.Liquid.Read(reader, ReadUShort);
            this.Surface.Read(reader, ReadByte);

            int count = reader.ReadInt32();

            for (int i = 0; i < count; i++) this.Tiles[i].Read(reader, ReadUShort);

            count = reader.ReadInt32();

            for (int i = 0; i < count; i++) this.Data[i].Read(reader, ReadByte);
        }

        public void Write(BinaryWriter writer)
        {
            this.Ground.Write(writer, WriteByte);
            this.Liquid.Write(writer, WriteUShort);
            this.Surface.Write(writer, WriteByte);

            writer.Write(this.Tiles.Length);

            foreach (var layer in this.Tiles) layer.Write(writer, WriteUShort);

            writer.Write(this.Data.Length);

            foreach (var layer in this.Data) layer.Write(writer, WriteByte);
        }

        private static byte ReadByte(BinaryReader reader) => reader.ReadByte();
        private static ushort ReadUShort(BinaryReader reader) => reader.ReadUInt16();
        private static void WriteByte(BinaryWriter writer, byte value) => writer.Write(value);
        private static void WriteUShort(BinaryWriter writer, ushort value) => writer.Write(value);

        #endregion
    }
}
