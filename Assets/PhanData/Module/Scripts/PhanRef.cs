using Newtonsoft.Json;
using System;
using System.IO;
using Unity.VisualScripting;

namespace Phan.PhanData
{
    public struct PhanRef<T> : IPhanBinaryEntity
        where T : class, IPhanEntity
    {
        public static PhanRef<T> Empty => new(IPhanEntity.DEFAUL_ID, IPhanEntity.DEFAUL_ID);

        public PhanRef(int eid, byte cid)
        {
            this.ID = eid;
            this.Data = null;
        }
        public PhanRef(T data)
        {
            this.ID = data.ID;
            this.Data = data;
        }

        public int ID { get; set; }
        [JsonIgnore]
        public T Data { get; set; }

        [JsonIgnore]
        public bool Fetched => (this.Data != null);

        public void Ref(int id)
        {
            this.ID = id;
            this.Data = null;
        }

        public void Set(T data)
        {
            this.ID = data.ID;
            this.Data = data;
        }

        public void Reset()
        {
            this.ID = IPhanEntity.DEFAUL_ID;
            this.Data = null;
        }

        public void ReadBinary(BinaryReader reader)
        {
            this.ID = reader.ReadInt32();
        }

        public void WriteBinary(BinaryWriter writer)
        {
            writer.Write(this.ID);
        }
    }
}
