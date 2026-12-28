using System;
using System.IO;

namespace Phan.PhanTileMaps.Net
{
    public class PhanTileLayer<T> where T : struct, IEquatable<T>
    {
        private const int CHANGED_FLAG = 0x8000;
        private const int LENGTH_MASK = 0x7FFF;

        public PhanTileLayer(int chunk_count, PhanTileLayer<T> before = null)
        {
            this.Chunks = new T[chunk_count][];
            this.Before = before;
        }

        public T[][] Chunks { get; protected set; }
        public PhanTileLayer<T> Before { get; protected set; }

        #region Data

        public T Get(int chunk, int cell)
        {
            T[] values = this.GetValues(chunk);

            return (values == null ? default : values[cell]);
        }

        public T[] GetValues(int chunk) => (this.Chunks[chunk] ?? this.Before?.GetValues(chunk));

        public bool Set(int chunk, int cell, T value)
        {
            if (this.Get(chunk, cell).Equals(value)) return false;

            this.Chunks[chunk] ??= this.CopyValues(chunk);
            this.Chunks[chunk][cell] = value;

            return true;
        }

        public void Clear() => Array.Clear(this.Chunks, 0, this.Chunks.Length);

        #endregion

        #region Read

        public void Read(BinaryReader reader, Func<BinaryReader, T> read_value)
        {
            int count = reader.ReadInt32();

            for (int i = 0; i < count; i++)
            {
                int chunk = reader.ReadInt32();
                T[] values = this.CopyValues(chunk);

                for (int cell = 0; cell < values.Length;)
                {
                    int run = reader.ReadUInt16();
                    int length = (run & LENGTH_MASK);

                    if ((run & CHANGED_FLAG) != 0) Array.Fill(values, read_value(reader), cell, length);

                    cell += length;
                }

                this.Chunks[chunk] = values;
            }
        }

        #endregion

        #region Write

        public void Write(BinaryWriter writer, Action<BinaryWriter, T> write_value)
        {
            int count = 0;

            foreach (T[] values in this.Chunks) if (values != null) count++;

            writer.Write(count);

            for (int chunk = 0; chunk < this.Chunks.Length; chunk++)
            {
                if (this.Chunks[chunk] == null) continue;

                writer.Write(chunk);

                this.WriteRuns(writer, write_value, this.Chunks[chunk], this.Before?.GetValues(chunk));
            }
        }

        private void WriteRuns(BinaryWriter writer, Action<BinaryWriter, T> write_value, T[] values, T[] before)
        {
            for (int cell = 0; cell < values.Length;)
            {
                int start = cell;
                bool changed = IsChanged(values, before, start);

                do cell++;
                while (cell < values.Length
                    && IsChanged(values, before, cell) == changed
                    && (!changed || values[cell].Equals(values[start])));

                int length = (cell - start);

                writer.Write((ushort)(changed ? (length | CHANGED_FLAG) : length));

                if (changed) write_value(writer, values[start]);
            }
        }

        #endregion

        #region Helper

        private T[] CopyValues(int chunk)
        {
            T[] values = this.Before?.GetValues(chunk);

            return (values == null ? new T[PhanTileLevel.CHUNK_CELL_COUNT] : (T[])values.Clone());
        }

        private static bool IsChanged(T[] values, T[] before, int cell)
            => !values[cell].Equals(before == null ? default : before[cell]);

        #endregion
    }
}
