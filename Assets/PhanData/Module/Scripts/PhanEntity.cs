using System.IO;

namespace Phan.PhanData
{
    public interface IPhanEntity
    {
        public const int DEFAUL_ID = default;

        public int ID { get; set; }
    }

    public abstract class PhanEntity : IPhanEntity
    {
        public PhanEntity()
        {
            this.ID = IPhanEntity.DEFAUL_ID;
        }

        public int ID { get; set; }

        public void SetID(int id)
        {
            this.ID = id;
        }
    }

    public interface IPhanBinaryEntity : IPhanEntity
    {
        public void ReadBinary(BinaryReader reader);
        public void WriteBinary(BinaryWriter writer);
    }

    public abstract class PhanBinaryEntity : PhanEntity, IPhanBinaryEntity
    {
        public PhanBinaryEntity() : base() { }

        public virtual void ReadBinary(BinaryReader reader)
        {
            this.ID = reader.ReadInt32();
        }

        public virtual void WriteBinary(BinaryWriter writer)
        {
            writer.Write(this.ID);
        }
    }
}