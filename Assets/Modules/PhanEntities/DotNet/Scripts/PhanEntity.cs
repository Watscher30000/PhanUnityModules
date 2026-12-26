using System.IO;

namespace Phan.PhanEntities.Net
{
    public abstract class PhanEntity<T> : PhanData where T : PhanTemplate
    {
        public PhanEntity() : base()
        {
            this.Template = null;
            this.TemplateID = PhanData.NULL_ID;
        }
        public PhanEntity(T template) : this()
        {
            this.SetTemplate(template);
        }

        public T Template { get; protected set; }
        public uint TemplateID { get; protected set; }

        public void SetTemplate(T template)
        {
            this.Template = template;
            this.TemplateID = (template == null ? PhanData.NULL_ID : template.ID);
        }

        public override bool TryGetText(string name, out string text, object context = null)
        {
            if (base.TryGetText(name, out text, context)) return true;

            return (this.Template != null && this.Template.TryGetText(name, out text, (context ?? this)));
        }

        public override void Read(BinaryReader reader)
        {
            base.Read(reader);

            this.Template = null;
            this.TemplateID = reader.ReadUInt32();
        }

        public override void Write(BinaryWriter writer)
        {
            base.Write(writer);

            writer.Write(this.TemplateID);
        }

        protected override void Copy<U>(U data)
        {
            base.Copy(data);

            if (data is PhanEntity<T> entity)
            {
                entity.Template = this.Template;
                entity.TemplateID = this.TemplateID;
            }
        }
    }
}
