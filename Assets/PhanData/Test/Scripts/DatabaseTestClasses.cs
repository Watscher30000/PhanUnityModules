using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Phan.PhanData.Test
{
    public class DatabaseTestEntity : PhanBinaryEntity
    {
        public DatabaseTestEntity() : base()
        {
            this.Name = null;
            this.Num = default;
            this.Array = new char[default];
        }

        public string Name { get; set; }
        public float Num { get; set; }
        public char[] Array { get; set; }

        public override void ReadBinary(BinaryReader reader)
        {
            base.ReadBinary(reader);

            this.Name = reader.ReadString();
            this.Num = reader.ReadSingle();

            this.Array = new char[reader.ReadInt32()];

            for (int i = default; i < this.Array.Length; i++) this.Array[i] = reader.ReadChar();
        }

        public override void WriteBinary(BinaryWriter writer)
        {
            base.WriteBinary(writer);

            writer.Write(this.Name);
            writer.Write(this.Num);

            writer.Write(this.Array.Length);

            foreach (var item in this.Array) writer.Write(item);
        }
    }

    public class DatabaseTestDatabase : PhanBinaryDatabase<DatabaseTestEntity>
    {
        public DatabaseTestDatabase() : base()
        {

        }
    }
}
