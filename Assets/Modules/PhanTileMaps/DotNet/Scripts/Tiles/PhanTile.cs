using Phan.PhanEntities.Net;
using System.IO;

namespace Phan.PhanTileMaps.Net
{
    public class PhanTile : PhanTemplate
    {
        public PhanTile() : base()
        {
            this.Height = 0;
            this.StepCost = 1;
            this.Flags = PhanTileFlags.NONE;
        }

        public byte Height { get; set; }
        public float StepCost { get; set; }
        public PhanTileFlags Flags { get; set; }

        public bool Has(PhanTileFlags flags) => ((this.Flags & flags) == flags);

        public override void Read(BinaryReader reader)
        {
            base.Read(reader);

            this.Height = reader.ReadByte();
            this.StepCost = reader.ReadSingle();
            this.Flags = (PhanTileFlags)reader.ReadByte();
        }

        public override void Write(BinaryWriter writer)
        {
            base.Write(writer);

            writer.Write(this.Height);
            writer.Write(this.StepCost);
            writer.Write((byte)this.Flags);
        }

        protected override void Copy<T>(T data)
        {
            base.Copy(data);

            if (data is PhanTile tile)
            {
                tile.Height = this.Height;
                tile.StepCost = this.StepCost;
                tile.Flags = this.Flags;
            }
        }
    }
}
