using Phan.PhanCore.Net;
using Phan.PhanEntities.Net;
using System.Collections.Generic;

namespace Phan.PhanTileMaps.Net
{
    public class PhanTileMapDatabase<T, U> : PhanDatabase<T>
        where T : PhanTileMap, new()
        where U : PhanTileMapTemplate, new()
    {
        public const string TEMPLATE_ERROR_LOG = "Map({0}) needs missing Templates({1}): It has no Template";
        public const string TEMPLATE_WARNING_LOG = "Map({0}) needs missing Template({1}{2}): Using the default Template";

        public PhanTileMapDatabase(string name, string content_id = null) : base(name, content_id)
        {
            this.TemplateDict = new();
        }

        public Dictionary<string, PhanTemplateDatabase<U>> TemplateDict { get; protected set; }

        #region Data

        public void AddTemplates(PhanTemplateDatabase<U> templates)
        {
            this.TemplateDict[templates.LocKey] = templates;
        }

        public override bool Set(T entry)
        {
            if (!base.Set(entry)) return false;

            if (entry.Template == null) this.LinkTemplate(entry);

            return true;
        }

        private void LinkTemplate(T entry)
        {
            if (!this.TemplateDict.TryGetValue(entry.TemplateKey, out var templates))
            {
                PhanLogHub.Error(TEMPLATE_ERROR_LOG, typeof(PhanDatabase), entry.LocKey, entry.TemplateKey);

                return;
            }

            if (!templates.TryGet(entry.TemplateID, out var template))
            {
                PhanLogHub.Warning(TEMPLATE_WARNING_LOG, typeof(PhanDatabase), entry.LocKey, entry.TemplateKey, entry.TemplateID);

                template = templates.Template;
            }

            entry.SetTemplate(template);
        }

        #endregion
    }
}
