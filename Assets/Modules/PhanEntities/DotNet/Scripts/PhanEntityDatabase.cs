using Phan.PhanCore.Net;

namespace Phan.PhanEntities.Net
{
    public class PhanEntityDatabase<T, U> : PhanDatabase<T>
        where T : PhanEntity<U>, new()
        where U : PhanTemplate, new()
    {
        public const string TEMPLATE_ERROR_LOG = "Entry({0}{1}) needs missing Template({2}): Entry skipped";
        public const string TEMPLATE_WARNING_LOG = "Entry({0}) needs missing Template({1}): Using the default Template";

        public PhanEntityDatabase(PhanTemplateDatabase<U> template_database, string name, string content_id = null) : base(name, content_id)
        {
            this.TemplateDatabase = template_database;
        }

        public PhanTemplateDatabase<U> TemplateDatabase { get; protected set; }

        #region Data

        public override bool Set(T entry)
        {
            if(!base.Set(entry)) return false;

            if (entry.Template == null)
            {
                if (!this.TemplateDatabase.TryGet(entry.TemplateID, out var template))
                {
                    PhanLogHub.Warning(TEMPLATE_WARNING_LOG, typeof(PhanDatabase), entry.LocKey, entry.TemplateID);

                    template = this.TemplateDatabase.Template;
                }

                entry.SetTemplate(template);
            }

            return true;
        }

        #endregion
    }
}
