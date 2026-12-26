using System.Collections.Generic;

namespace Phan.PhanEntities.Net
{
    public sealed class PhanTemplateDatabase<T> : PhanDatabase<T> where T : PhanTemplate, new()
    {
        public PhanTemplateDatabase(string name, string content_id = null) : base($"{name}.template", content_id) { }

        public T Template => this.Get(PhanData.FIRST_ID);
    }
}
