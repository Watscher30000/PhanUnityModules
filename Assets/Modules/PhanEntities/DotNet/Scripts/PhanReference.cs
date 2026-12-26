using System.IO;

namespace Phan.PhanEntities.Net
{
    public interface IPhanReference<T>
    {
        uint ID { get; }
        T Data { get; }

        bool IsNull { get; }

        void Set(uint id);
        void Set(T data);

        void Reset();

        void Read(BinaryReader reader);
        void Write(BinaryWriter writer);
    }

    public struct PhanValueReference<T> : IPhanReference<T> where T : PhanData
    {
        public PhanValueReference(uint id)
        {
            this.ID = id;
            this.Data = null;
        }
        public PhanValueReference(T data) : this(PhanData.NULL_ID)
        {
            this.Set(data);
        }

        public uint ID { get; private set; }
        public T Data { get; private set; }

        public bool IsNull => (this.Data == null);

        public void Set(uint id)
        {
            this.ID = id;
            this.Data = null;
        }
        public void Set(T data)
        {
            this.ID = (data?.ID ?? PhanData.NULL_ID);
            this.Data = data;
        }

        public void Reset()
        {
            this.Data = null;
        }

        public void Read(BinaryReader reader) => this.Set(reader.ReadUInt32());

        public void Write(BinaryWriter writer) => writer.Write(this.ID);

        public PhanValueReference<T> Copy() => (this.Data == null ? new(this.ID) : new(this.Data));
    }

    public class PhanObjectReference<T> : IPhanReference<T> where T : PhanData
    {
        public PhanObjectReference(uint id)
        {
            this.ID = id;
            this.Data = null;
        }
        public PhanObjectReference(T data) : this(PhanData.NULL_ID)
        {
            this.Set(data);
        }

        public uint ID { get; protected set; }
        public T Data { get; protected set; }

        public bool IsNull => (this.Data == null);

        public void Set(uint id)
        {
            this.ID = id;
            this.Data = null;
        }
        public void Set(T data)
        {
            this.ID = (data?.ID ?? PhanData.NULL_ID);
            this.Data = data;
        }

        public void Reset()
        {
            this.Data = null;
        }

        public void Read(BinaryReader reader) => this.Set(reader.ReadUInt32());

        public void Write(BinaryWriter writer) => writer.Write(this.ID);

        public PhanValueReference<T> Copy() => (this.Data == null ? new(this.ID) : new(this.Data));
    }
}
