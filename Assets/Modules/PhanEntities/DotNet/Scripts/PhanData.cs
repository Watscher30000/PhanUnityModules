using Phan.PhanLocalization.Net;
using System.IO;

namespace Phan.PhanEntities.Net
{
    public abstract class PhanData
    {
        public const uint NULL_ID = 0;
        public const uint FIRST_ID = 1;

        public PhanData()
        {
            this.ID = NULL_ID;
            this.Database = null;
        }

        public uint ID { get; protected set; }
        public PhanDatabase Database { get; protected set; }
        public string LocKey => (this.Database?.LocKey + this.ID);

        public void SetID(uint id)
        {
            this.ID = id;
        }

        public void SetDatabase(PhanDatabase database)
        {
            this.Database = database;
        }

        public string GetText(string name)
        {
            if (this.TryGetText(name, out string text)) return text;

            return PhanLocalizationHub.Get($"{this.LocKey}.{name}", this);
        }

        public virtual bool TryGetText(string name, out string text, object context = null)
            => PhanLocalizationHub.TryGet($"{this.LocKey}.{name}", out text, (context ?? this));

        public virtual void Read(BinaryReader reader)
        {
            this.ID = reader.ReadUInt32();
        }

        public virtual void Write(BinaryWriter writer) => writer.Write(this.ID);

        protected virtual void Copy<T>(T data) where T : PhanData { }

        public static T Duplicate<T>(T data) where T : PhanData, new()
        {
            T copy = new T();

            data.Copy(copy);

            return copy;
        }
    }
}
